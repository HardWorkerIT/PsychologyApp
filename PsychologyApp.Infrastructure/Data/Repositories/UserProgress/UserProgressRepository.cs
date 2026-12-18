using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Configuration;
using PsychologyApp.Application.Models;
using PsychologyApp.Domain.Practice;
using PsychologyApp.Domain.UserProgress;
using PsychologyApp.Infrastructure.Data;
using PsychologyApp.Infrastructure.Data.Repositories.Base;
using PsychologyApp.Infrastructure.Data.Sql;

namespace PsychologyApp.Infrastructure.Data.Repositories.UserProgress;

public sealed class UserProgressRepository : SqliteRepositoryBase, IUserProgressRepository
{
    private static string CurrentUtcUpperBound => SqliteTime.ToIso(DateTime.UtcNow.AddTicks(1));

    public UserProgressRepository(IDbConnectionFactory connectionFactory, IOptions<AppSettings> settings)
        : base(connectionFactory, settings)
    {
    }

    public async Task SaveTestResultAsync(TestResultDTO result, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            UserProgressSql.InsertTestResult,
            new
            {
                result.TestId,
                result.Score,
                result.Summary,
                result.DetailJson,
                CompletedAt = SqliteTime.ToIso(result.CompletedAt)
            },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<TestResultDTO?> GetLatestTestResultAsync(string testId, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<TestResultDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectLatestTestResult,
            new { testId, beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<TestResultDTO?> GetLatestScoredTestResultAsync(string testId, DateTime? atOrBeforeUtc = null, CancellationToken cancellationToken = default)
    {
        DateTime nowUtc = DateTime.UtcNow;
        DateTime upperBound = atOrBeforeUtc is { } cutoff && cutoff < nowUtc ? cutoff : nowUtc;
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<TestResultDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectLatestScoredTestResult,
            new { testId, atOrBeforeUtc = SqliteTime.ToIso(upperBound) },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<TestResultDTO?> GetMostRecentTestResultAsync(TimeSpan within, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<TestResultDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectMostRecentTestResultSince,
            new
            {
                sinceUtc = SqliteTime.ToIso(DateTime.UtcNow.Subtract(within)),
                beforeUtc = CurrentUtcUpperBound
            },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<TestResultDTO>> GetTestResultHistoryAsync(string testId, int limit, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<TestResultDTO> rows = await connection.QueryAsync<TestResultDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectTestResultHistory,
            new { testId, limit, beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.AsList();
    }

    public async Task<IReadOnlyList<TestResultDTO>> GetTestResultsBetweenAsync(
        DateTime sinceUtc,
        DateTime beforeUtc,
        int limit,
        CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<TestResultDTO> rows = await connection.QueryAsync<TestResultDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectTestResultsInRange,
            new
            {
                sinceUtc = SqliteTime.ToIso(sinceUtc),
                beforeUtc = SqliteTime.ToIso(beforeUtc),
                limit
            },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.AsList();
    }

    public async Task<IReadOnlyList<TestResultDTO>> GetAllTestResultsAsync(int limit, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<TestResultDTO> rows = await connection.QueryAsync<TestResultDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectAllTestResults,
            new { limit },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.AsList();
    }

    public async Task<IReadOnlyList<TestResultDTO>> GetLatestTestResultsAsync(
        IReadOnlyList<string> testIds,
        CancellationToken cancellationToken = default)
    {
        if (testIds.Count == 0)
        {
            return [];
        }

        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<TestResultDTO> rows = await connection.QueryAsync<TestResultDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectLatestTestResults,
            new { testIds, beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.AsList();
    }

    public async Task<IReadOnlyList<(string TestId, int Count)>> GetTestResultCountsAsync(
        IReadOnlyList<string> testIds,
        CancellationToken cancellationToken = default)
    {
        if (testIds.Count == 0)
        {
            return [];
        }

        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<(string TestId, int Count)> rows =
            await connection.QueryAsync<(string TestId, int Count)>(DapperCommandFactory.Create(
                UserProgressSql.SelectTestResultCounts,
                new { testIds, beforeUtc = CurrentUtcUpperBound },
                commandTimeout: CommandTimeoutSeconds,
                cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.AsList();
    }

    public async Task<DateTime?> GetLastTechniqueCompletionDateAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        string? value = await connection.QuerySingleOrDefaultAsync<string>(DapperCommandFactory.Create(
            UserProgressSql.SelectLastTechniqueCompletionDate,
            new { beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return ParseOptionalUtcDateTime(value);
    }

    public async Task<long> CountTestResultsAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<long>(DapperCommandFactory.Create(
            UserProgressSql.CountTestResults,
            new { beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task RecordCompletionAsync(CompletionDTO completion, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            UserProgressSql.InsertCompletion,
            new
            {
                completion.CompletionKind,
                completion.ItemKey,
                completion.ModuleName,
                completion.PageName,
                CompletedAt = SqliteTime.ToIso(completion.CompletedAt),
                completion.DurationSeconds
            },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<long> RecordSessionOutcomeAsync(SessionOutcomeRequest request, CancellationToken cancellationToken = default)
    {
        DateTime completedAt = DateTime.UtcNow;
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await using SqliteTransaction transaction =
            (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await connection.ExecuteAsync(DapperCommandFactory.Create(
                UserProgressSql.InsertCompletion,
                new
                {
                    CompletionKind = "technique",
                    request.ItemKey,
                    request.ModuleName,
                    request.PageName,
                    CompletedAt = SqliteTime.ToIso(completedAt),
                    request.DurationSeconds
                },
                transaction,
                CommandTimeoutSeconds,
                cancellationToken)).ConfigureAwait(false);

            await connection.ExecuteAsync(DapperCommandFactory.Create(
                UserProgressSql.InsertSessionResult,
                new
                {
                    request.ItemKey,
                    CompletedAt = SqliteTime.ToIso(completedAt),
                    request.DurationSeconds,
                    request.PayloadJson,
                    request.PreIntensity,
                    request.PostIntensity,
                    request.ProgramType,
                    request.ProgramWeek
                },
                transaction,
                CommandTimeoutSeconds,
                cancellationToken)).ConfigureAwait(false);

            long sessionResultId = await connection.ExecuteScalarAsync<long>(DapperCommandFactory.Create(
                UserProgressSql.SelectLastInsertRowId,
                transaction: transaction,
                commandTimeout: CommandTimeoutSeconds,
                cancellationToken: cancellationToken)).ConfigureAwait(false);

            if (request.DeleteDraft)
            {
                await connection.ExecuteAsync(DapperCommandFactory.Create(
                    UserProgressSql.DeleteSessionDraft,
                    new { techniqueKey = request.ItemKey },
                    transaction,
                    CommandTimeoutSeconds,
                    cancellationToken)).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return sessionResultId;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<long> CountTechniqueCompletionsAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<long>(DapperCommandFactory.Create(
            UserProgressSql.CountTechniqueCompletions,
            new { beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<CompletionDTO>> GetRecentTechniqueCompletionsAsync(int limit, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<CompletionDTO> rows = await connection.QueryAsync<CompletionDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectRecentTechniqueCompletions,
            new { limit, beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.AsList();
    }

    public async Task<int> CountTechniqueCompletionsBetweenAsync(
        DateTime sinceUtc,
        DateTime beforeUtc,
        CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(DapperCommandFactory.Create(
            UserProgressSql.CountTechniqueCompletionsBetween,
            new
            {
                sinceUtc = SqliteTime.ToIso(sinceUtc),
                beforeUtc = SqliteTime.ToIso(beforeUtc)
            },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<DateOnly>> GetCompletionDatesAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<string> rows = await connection.QueryAsync<string>(DapperCommandFactory.Create(
            UserProgressSql.SelectCompletionDates,
            new { beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        // Timestamps are stored in UTC, but a "day" for a streak is the user's own calendar day.
        return SqliteTime.ToLocalDays(rows, TimeZoneInfo.Local);
    }

    public async Task<DateTime?> GetLastCompletionForItemAsync(string itemKey, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        string? value = await connection.QuerySingleOrDefaultAsync<string>(DapperCommandFactory.Create(
            UserProgressSql.SelectLastCompletionForItem,
            new { itemKey, beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return ParseOptionalUtcDateTime(value);
    }

    public async Task<IReadOnlyDictionary<string, DateTime>> GetLastPracticeDatesAsync(
        IReadOnlyList<string> itemKeys,
        CancellationToken cancellationToken = default)
    {
        if (itemKeys.Count == 0)
        {
            return new Dictionary<string, DateTime>(StringComparer.Ordinal);
        }

        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<(string ItemKey, string CompletedAt)> rows = await connection.QueryAsync<(string ItemKey, string CompletedAt)>(
            DapperCommandFactory.Create(
                UserProgressSql.SelectLastPracticeDates,
                new { itemKeys, beforeUtc = CurrentUtcUpperBound },
                commandTimeout: CommandTimeoutSeconds,
                cancellationToken: cancellationToken)).ConfigureAwait(false);

        Dictionary<string, DateTime> result = new(StringComparer.Ordinal);
        foreach ((string itemKey, string completedAt) in rows)
        {
            result[itemKey] = SqliteTime.FromIso(completedAt);
        }

        return result;
    }

    public async Task SaveSessionDraftAsync(string techniqueKey, string payloadJson, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            UserProgressSql.UpsertSessionDraft,
            new
            {
                techniqueKey,
                payloadJson,
                updatedAt = SqliteTime.ToIso(DateTime.UtcNow)
            },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<string?> GetSessionDraftAsync(string techniqueKey, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<string>(DapperCommandFactory.Create(
            UserProgressSql.SelectSessionDraft,
            new { techniqueKey },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IReadOnlySet<string>> GetSessionDraftKeysAsync(
        IReadOnlyList<string> techniqueKeys,
        CancellationToken cancellationToken = default)
    {
        if (techniqueKeys.Count == 0)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<string> rows = await connection.QueryAsync<string>(DapperCommandFactory.Create(
            UserProgressSql.SelectSessionDraftKeys,
            new { techniqueKeys },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.ToHashSet(StringComparer.Ordinal);
    }

    public async Task DeleteSessionDraftAsync(string techniqueKey, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            UserProgressSql.DeleteSessionDraft,
            new { techniqueKey },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<SavedNextStep>> GetSavedNextStepsAsync(CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        string? value = await connection.QuerySingleOrDefaultAsync<string>(DapperCommandFactory.Create(
            UserProgressSql.SelectSavedNextStep,
            new { key = UserProgressSql.SavedNextStepMetadataKey },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return SavedNextStepCollection.Parse(value);
    }

    public async Task SetSavedNextStepsAsync(IReadOnlyList<SavedNextStep> nextSteps, CancellationToken cancellationToken = default)
    {
        string? value = SavedNextStepCollection.Serialize(nextSteps);
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        if (value is not null)
        {
            await connection.ExecuteAsync(DapperCommandFactory.Create(
                UserProgressSql.UpsertSavedNextStep,
                new { key = UserProgressSql.SavedNextStepMetadataKey, value },
                commandTimeout: CommandTimeoutSeconds,
                cancellationToken: cancellationToken)).ConfigureAwait(false);
            return;
        }

        await connection.ExecuteAsync(DapperCommandFactory.Create(
            UserProgressSql.DeleteSavedNextStep,
            new { key = UserProgressSql.SavedNextStepMetadataKey },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<long> RecordMoodAsync(MoodEntryDTO entry, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await using SqliteTransaction transaction =
            (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            long id = await InsertMoodAsync(connection, transaction, entry, CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return id;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<long> SaveJournalSlotAsync(
        MoodEntryDTO entry, DateOnly day, bool morning, bool preserveNote, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        // Reserve the writer before looking up the slot so concurrent saves cannot both find it empty.
        await using SqliteTransaction transaction = connection.BeginTransaction(deferred: false);
        long? existingId = await connection.ExecuteScalarAsync<long?>(DapperCommandFactory.Create(
            UserProgressSql.SelectJournalSlot,
            new
            {
                fromUtc = SqliteTime.ToIso(day.ToDateTime(TimeOnly.MinValue).ToUniversalTime()),
                toUtc = SqliteTime.ToIso(day.AddDays(1).ToDateTime(TimeOnly.MinValue).ToUniversalTime()),
                cutoffUtc = SqliteTime.ToIso(day.ToDateTime(new TimeOnly(MoodCheckInSlotPolicy.MorningHourCutoff, 0)).ToUniversalTime()),
                morning
            },
            transaction, CommandTimeoutSeconds, cancellationToken)).ConfigureAwait(false);

        long id;
        if (existingId is long moodEntryId)
        {
            await UpdateMoodEntryAsync(connection, transaction, moodEntryId, entry.MoodLevel, entry.Note, preserveNote, cancellationToken)
                .ConfigureAwait(false);
            id = moodEntryId;
        }
        else
        {
            id = await InsertMoodAsync(connection, transaction, entry, CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return id;
    }

    internal static async Task<long> InsertMoodAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        MoodEntryDTO entry,
        int commandTimeoutSeconds,
        CancellationToken cancellationToken)
    {
        string recordedAt = SqliteTime.ToIso(entry.RecordedAt);
        long id = await connection.ExecuteScalarAsync<long>(DapperCommandFactory.Create(
            UserProgressSql.InsertMoodEntry,
            new { entry.MoodLevel, entry.Note, RecordedAt = recordedAt, BackupKey = Guid.NewGuid().ToString("N") },
            transaction, commandTimeoutSeconds, cancellationToken)).ConfigureAwait(false);

        await connection.ExecuteAsync(DapperCommandFactory.Create(
            UserProgressSql.InsertMoodCompletion,
            new { moduleName = "Practice", pageName = "Mood", completedAt = recordedAt },
            transaction, commandTimeoutSeconds, cancellationToken)).ConfigureAwait(false);
        return id;
    }

    public async Task<IReadOnlyList<MoodEntryDTO>> GetRecentMoodsAsync(int limit, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<MoodEntryDTO> rows = await connection.QueryAsync<MoodEntryDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectRecentMoods,
            new { limit, beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.AsList();
    }

    public async Task<IReadOnlyList<MoodEntryDTO>> GetMoodsAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        int limit,
        CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<MoodEntryDTO> rows = await connection.QueryAsync<MoodEntryDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectMoodsInRange,
            new
            {
                fromUtc = SqliteTime.ToIso(fromUtc),
                toUtc = SqliteTime.ToIso(toUtc),
                limit
            },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.AsList();
    }

    public async Task UpdateMoodEntryAsync(
        long moodEntryId,
        int moodLevel,
        string? note,
        CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await UpdateMoodEntryAsync(connection, null, moodEntryId, moodLevel, note, preserveNote: false, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task UpdateMoodNoteAsync(long moodEntryId, string? note, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await UpdateMoodEntryAsync(connection, null, moodEntryId, null, note, preserveNote: false, cancellationToken)
            .ConfigureAwait(false);
    }

    private Task UpdateMoodEntryAsync(
        SqliteConnection connection, SqliteTransaction? transaction, long moodEntryId, int? moodLevel, string? note,
        bool preserveNote, CancellationToken cancellationToken) =>
        connection.ExecuteAsync(DapperCommandFactory.Create(
            UserProgressSql.UpdateMoodEntry,
            new
            {
                MoodEntryId = moodEntryId,
                MoodLevel = moodLevel,
                Note = note,
                preserveNote
            },
            transaction, CommandTimeoutSeconds, cancellationToken));

    public async Task DeleteMoodEntryAsync(long moodEntryId, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            UserProgressSql.DeleteMoodEntry,
            new { MoodEntryId = moodEntryId },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task UpdateSessionResultPostIntensityAsync(
        long sessionResultId,
        int? postIntensity,
        CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            UserProgressSql.UpdateSessionResultPostIntensity,
            new { sessionResultId, postIntensity },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task UpdateSessionResultNoteAsync(
        long sessionResultId,
        string note,
        CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            UserProgressSql.UpdateSessionResultNote,
            new { sessionResultId, note },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<string?> GetLastSessionNoteAsync(string itemKey, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<string?>(DapperCommandFactory.Create(
            UserProgressSql.SelectLastSessionNoteForItem,
            new { itemKey, beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<SessionResultDTO?> GetSessionResultAsync(long sessionResultId, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<SessionResultDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectSessionResultById,
            new { sessionResultId },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<bool> SaveThoughtRecordToJournalAsync(long sessionResultId, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteAsync(DapperCommandFactory.Create(
            UserProgressSql.SaveThoughtRecordToJournal,
            new { sessionResultId, itemKey = nameof(TechniqueId.ThoughtRecord) },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false) == 1;
    }

    public async Task<IReadOnlyList<SessionResultDTO>> GetJournalThoughtRecordsAsync(int limit, int offset, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<SessionResultDTO> rows = await connection.QueryAsync<SessionResultDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectJournalThoughtRecords,
            new { itemKey = nameof(TechniqueId.ThoughtRecord), limit, offset },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<bool> SaveThoughtRecordFollowUpAsync(long sessionResultId, string? eventNote, string? conclusion,
        DateTime updatedAt, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteAsync(DapperCommandFactory.Create(
            UserProgressSql.SaveThoughtRecordFollowUp,
            new { sessionResultId, itemKey = nameof(TechniqueId.ThoughtRecord), eventNote, conclusion, updatedAt = SqliteTime.ToIso(updatedAt) },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false) == 1;
    }

    public async Task<IReadOnlyList<SessionResultDTO>> GetRecentSessionResultsAsync(int limit, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<SessionResultDTO> rows = await connection.QueryAsync<SessionResultDTO>(DapperCommandFactory.Create(
            UserProgressSql.SelectRecentSessionResults,
            new { limit, beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows.AsList();
    }

    public async Task<IReadOnlyList<PracticeIntensitySample>> GetRecentPracticeIntensityAsync(int limit, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        IEnumerable<PracticeIntensitySample> rows = await connection.QueryAsync<PracticeIntensitySample>(DapperCommandFactory.Create(
            UserProgressSql.SelectRecentPracticeIntensity,
            new { limit, beforeUtc = CurrentUtcUpperBound },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<int> CountDistinctTechniqueCompletionsForItemsBetweenAsync(
        IReadOnlyList<string> itemKeys,
        DateTime sinceUtc,
        DateTime beforeUtc,
        CancellationToken cancellationToken = default)
    {
        if (itemKeys.Count == 0)
        {
            return 0;
        }

        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(DapperCommandFactory.Create(
            UserProgressSql.CountDistinctTechniqueCompletionsForItemsBetween,
            new
            {
                itemKeys,
                sinceUtc = SqliteTime.ToIso(sinceUtc),
                beforeUtc = SqliteTime.ToIso(beforeUtc)
            },
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    private static DateTime? ParseOptionalUtcDateTime(string? value) =>
        value is null
            ? null
            : SqliteTime.FromIso(value);
}
