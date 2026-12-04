using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Configuration;
using PsychologyApp.Application.Models;
using PsychologyApp.Domain.ClinicalCare;
using PsychologyApp.Infrastructure.Data;
using PsychologyApp.Infrastructure.Data.Repositories.Base;
using PsychologyApp.Infrastructure.Data.Sql;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PsychologyApp.Infrastructure.Data.Repositories.UserProgress;

[JsonSerializable(typeof(SafetyPlanDTO))]
internal sealed partial class ClinicalCareJsonContext : JsonSerializerContext;

public sealed class ClinicalCareRepository : SqliteRepositoryBase, IClinicalCareRepository
{
    private static string CurrentUtcUpperBound => SqliteTime.ToIso(DateTime.UtcNow.AddTicks(1));

    internal const string SafetyPlanMetadataKey = "SafetyPlan";

    public ClinicalCareRepository(IDbConnectionFactory connectionFactory, IOptions<AppSettings> settings)
        : base(connectionFactory, settings)
    {
    }

    public async Task<SafetyPlanDTO?> GetSafetyPlanAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await GetSafetyPlanAsync(connection, null, CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
    }

    internal static async Task<SafetyPlanDTO?> GetSafetyPlanAsync(SqliteConnection connection, SqliteTransaction? transaction, int commandTimeout, CancellationToken cancellationToken)
    {
        string? json = await connection.ExecuteScalarAsync<string?>(DapperCommandFactory.Create(
            "SELECT Value FROM AppMetadata WHERE Key = @key;",
            new { key = SafetyPlanMetadataKey },
            transaction: transaction,
            commandTimeout: commandTimeout,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            SafetyPlanDTO? plan = JsonSerializer.Deserialize(json, ClinicalCareJsonContext.Default.SafetyPlanDTO);
            return plan is null ? null : NormalizeSafetyPlan(plan);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static SafetyPlanDTO NormalizeSafetyPlan(SafetyPlanDTO plan) => new()
    {
        WarningSigns = (plan.WarningSigns ?? []).OfType<string>().ToArray(),
        CopingStrategies = (plan.CopingStrategies ?? []).OfType<string>().ToArray(),
        Reasons = (plan.Reasons ?? []).OfType<string>().ToArray(),
        Contacts = (plan.Contacts ?? [])
            .OfType<SafetyPlanContactDTO>()
            .Select(contact => new SafetyPlanContactDTO
            {
                Name = contact.Name ?? string.Empty,
                Phone = contact.Phone ?? string.Empty
            })
            .ToArray(),
        UpdatedAt = plan.UpdatedAt
    };

    public async Task SaveSafetyPlanAsync(SafetyPlanDTO plan, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await using SqliteTransaction transaction =
            (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        string? previousJson = await connection.ExecuteScalarAsync<string?>(DapperCommandFactory.Create(
            "SELECT Value FROM AppMetadata WHERE Key = @key;",
            new { key = SafetyPlanMetadataKey },
            transaction: transaction,
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        SafetyPlanDTO? previous = null;
        if (!string.IsNullOrWhiteSpace(previousJson))
        {
            try
            {
                previous = JsonSerializer.Deserialize(previousJson, ClinicalCareJsonContext.Default.SafetyPlanDTO);
            }
            catch (JsonException)
            {
                await connection.ExecuteAsync(DapperCommandFactory.Create(
                    """
                    INSERT INTO AppMetadata (Key, Value)
                    VALUES (@key, @value)
                    ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;
                    """,
                    new { key = SafetyPlanMetadataKey + ".unreadable", value = previousJson },
                    transaction: transaction,
                    commandTimeout: CommandTimeoutSeconds,
                    cancellationToken: cancellationToken)).ConfigureAwait(false);
            }
        }

        // The timestamp also orders backups. A clock correction must never make this edit older than its predecessor.
        if (previous?.UpdatedAt is { } last && plan.UpdatedAt is { } now && now <= last)
        {
            plan = new SafetyPlanDTO
            {
                WarningSigns = plan.WarningSigns,
                CopingStrategies = plan.CopingStrategies,
                Contacts = plan.Contacts,
                Reasons = plan.Reasons,
                UpdatedAt = last == DateTime.MaxValue ? last : last.AddTicks(1)
            };
        }

        string json = JsonSerializer.Serialize(plan, ClinicalCareJsonContext.Default.SafetyPlanDTO);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            """
            INSERT INTO AppMetadata (Key, Value)
            VALUES (@key, @value)
            ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;
            """,
            new { key = SafetyPlanMetadataKey, value = json },
            transaction: transaction,
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task SaveRiskAssessmentAsync(RiskAssessmentDTO assessment, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            ClinicalCareSql.InsertRiskAssessment,
            new
            {
                AssessedAt = SqliteTime.ToIso(assessment.AssessedAt),
                assessment.Source,
                assessment.Notes,
                assessment.HasSelfHarmThoughts,
                assessment.HasSevereDisorientation,
                assessment.HasSubstanceRisk,
                assessment.HasSevereInsomnia,
                RiskLevel = ToRiskKey(assessment.RiskLevel)
            },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<RiskAssessmentDTO?> GetLatestRiskAssessmentAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await GetLatestRiskAssessmentAsync(connection, null, CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
    }

    internal static async Task<RiskAssessmentDTO?> GetLatestRiskAssessmentAsync(SqliteConnection connection, SqliteTransaction? transaction, int commandTimeout, CancellationToken cancellationToken)
    {
        ClinicalRiskRow? row = await connection.QuerySingleOrDefaultAsync<ClinicalRiskRow>(DapperCommandFactory.Create(
            ClinicalCareSql.SelectLatestRiskAssessment,
            new { beforeUtc = CurrentUtcUpperBound },
            transaction: transaction,
            commandTimeout: commandTimeout,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return row is null
            ? null
            : new RiskAssessmentDTO
            {
                RiskAssessmentId = row.RiskAssessmentId,
                AssessedAt = SqliteTime.FromIso(row.AssessedAt),
                Source = row.Source,
                Notes = row.Notes,
                HasSelfHarmThoughts = row.HasSelfHarmThoughts,
                HasSevereDisorientation = row.HasSevereDisorientation,
                HasSubstanceRisk = row.HasSubstanceRisk,
                HasSevereInsomnia = row.HasSevereInsomnia,
                RiskLevel = ParseRiskLevel(row.RiskLevel)
            };
    }

    public async Task UpsertActiveProgramAsync(TherapyProgramStateDTO program, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        // Deactivate-then-upsert is one change: a failure between the two must not leave the person with no active program.
        await using SqliteTransaction transaction =
            (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        await connection.ExecuteAsync(DapperCommandFactory.Create(
            ClinicalCareSql.DeactivateAllPrograms,
            transaction: transaction,
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        await connection.ExecuteAsync(DapperCommandFactory.Create(
            ClinicalCareSql.UpsertActiveProgram,
            new
            {
                ProgramKey = program.ProgramType.ToString(),
                StartedAt = SqliteTime.ToIso(program.StartedAt),
                program.CurrentWeek,
                IsActive = program.IsActive ? 1 : 0
            },
            transaction,
            CommandTimeoutSeconds,
            cancellationToken)).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<TherapyProgramStateDTO?> GetActiveProgramAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await GetActiveProgramAsync(connection, null, CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
    }

    internal static async Task<TherapyProgramStateDTO?> GetActiveProgramAsync(SqliteConnection connection, SqliteTransaction? transaction, int commandTimeout, CancellationToken cancellationToken)
    {
        ProgramRow? row = await connection.QuerySingleOrDefaultAsync<ProgramRow>(DapperCommandFactory.Create(
            ClinicalCareSql.SelectActiveProgram,
            transaction: transaction,
            commandTimeout: commandTimeout,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        if (row is null)
        {
            return null;
        }

        if (!Enum.TryParse<TherapyProgramType>(row.ProgramKey, true, out TherapyProgramType programType))
        {
            programType = TherapyProgramType.Stress;
        }

        return new TherapyProgramStateDTO
        {
            ProgramType = programType,
            StartedAt = SqliteTime.FromIso(row.StartedAt),
            CurrentWeek = row.CurrentWeek <= 0 ? 1 : row.CurrentWeek,
            IsActive = row.IsActive
        };
    }

    public async Task SaveEscalationEventAsync(EscalationEventDTO escalation, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            ClinicalCareSql.InsertEscalation,
            new
            {
                CreatedAt = SqliteTime.ToIso(escalation.CreatedAt),
                RiskLevel = ToRiskKey(escalation.RiskLevel),
                escalation.TriggerSource,
                escalation.Action,
                escalation.Notes
            },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<EscalationEventDTO>> GetRecentEscalationsAsync(int limit, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await GetRecentEscalationsAsync(connection, null, CommandTimeoutSeconds, limit, cancellationToken).ConfigureAwait(false);
    }

    internal static async Task<IReadOnlyList<EscalationEventDTO>> GetRecentEscalationsAsync(SqliteConnection connection, SqliteTransaction? transaction, int commandTimeout, int limit, CancellationToken cancellationToken)
    {
        IEnumerable<EscalationRow> rows = await connection.QueryAsync<EscalationRow>(DapperCommandFactory.Create(
            ClinicalCareSql.SelectRecentEscalations,
            new { limit, beforeUtc = CurrentUtcUpperBound },
            transaction: transaction,
            commandTimeout: commandTimeout,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.Select(row => new EscalationEventDTO
        {
            EscalationEventId = row.EscalationEventId,
            CreatedAt = SqliteTime.FromIso(row.CreatedAt),
            RiskLevel = ParseRiskLevel(row.RiskLevel),
            TriggerSource = row.TriggerSource,
            Action = row.Action,
            Notes = row.Notes
        }).ToList();
    }

    private static string ToRiskKey(RiskLevel level) => level.ToString().ToLowerInvariant();

    private static RiskLevel ParseRiskLevel(string key) =>
        key.ToLowerInvariant() switch
        {
            "red" => RiskLevel.Red,
            "amber" => RiskLevel.Amber,
            _ => RiskLevel.Green
        };

    private sealed class ClinicalRiskRow
    {
        public long RiskAssessmentId { get; init; }
        public string AssessedAt { get; init; } = string.Empty;
        public string Source { get; init; } = string.Empty;
        public string Notes { get; init; } = string.Empty;
        public bool HasSelfHarmThoughts { get; init; }
        public bool HasSevereDisorientation { get; init; }
        public bool HasSubstanceRisk { get; init; }
        public bool HasSevereInsomnia { get; init; }
        public string RiskLevel { get; init; } = string.Empty;
    }

    private sealed class ProgramRow
    {
        public string ProgramKey { get; init; } = string.Empty;
        public string StartedAt { get; init; } = string.Empty;
        public int CurrentWeek { get; init; }
        public bool IsActive { get; init; }
    }

    private sealed class EscalationRow
    {
        public long EscalationEventId { get; init; }
        public string CreatedAt { get; init; } = string.Empty;
        public string RiskLevel { get; init; } = string.Empty;
        public string TriggerSource { get; init; } = string.Empty;
        public string Action { get; init; } = string.Empty;
        public string Notes { get; init; } = string.Empty;
    }
}
