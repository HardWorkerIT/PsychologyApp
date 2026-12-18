using System.Text;
using System.Reflection;
using PsychologyApp.Application.Articles;
using System.Text.RegularExpressions;
using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Configuration;
using PsychologyApp.Application.DataBackup;
using PsychologyApp.Application.Models;
using PsychologyApp.Infrastructure.Data.Repositories.Base;
using PsychologyApp.Infrastructure.Data.Repositories.Chat;
using PsychologyApp.Infrastructure.Data.Repositories.Quots;
using PsychologyApp.Infrastructure.Data.Sql;
using PsychologyApp.Application.Body;
using PsychologyApp.Infrastructure.Data.Repositories.UserProgress;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace PsychologyApp.Infrastructure.Data.Repositories.Backup;

public sealed partial class BackupRepository(IDbConnectionFactory connectionFactory, IOptions<AppSettings> settings)
    : SqliteRepositoryBase(connectionFactory, settings), IBackupRepository
{
    private const int ImportCommandBatchSize = 100;
    private const int ChatMessageCountBatchSize = 50;

    public async Task<AppBackupDTO> ReadExportSnapshotAsync(
        int rowLimit, int escalationLimit, long payloadLimit, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenReadConnectionAsync(cancellationToken);
        await using SqliteTransaction transaction = connection.BeginTransaction(deferred: true);

        var metrics = await connection.QuerySingleAsync<BackupExportMetrics>(Command(BackupSql.SelectExportMetrics)).ConfigureAwait(false);
        var chatMetrics = await connection.QuerySingleAsync<ChatExportMetrics>(Command(ChatSql.SelectExportMetrics)).ConfigureAwait(false);
        if (metrics.MoodEntryCount > rowLimit
            || metrics.TestResultCount > rowLimit
            || metrics.CompletionCount > rowLimit
            || metrics.SessionResultCount > rowLimit
            || metrics.TechniqueCount > rowLimit
            || metrics.EscalationCount > escalationLimit
            || metrics.Utf8PayloadBytes > payloadLimit
            || chatMetrics.SessionCount > rowLimit
            || chatMetrics.MessageCount > rowLimit
            || chatMetrics.MemoryCount > rowLimit
            || chatMetrics.Utf8PayloadBytes > payloadLimit)
        {
            throw new BackupFormatException("The saved data is too large to export and restore on this device.");
        }

        DateTime exportedAt = DateTime.UtcNow;
        int limit = rowLimit + 1;
        var favourites = FavoriteQuoteTextsCodec.Decode(await ReadMetadataAsync(FavoriteQuoteTextsCodec.MetadataKey).ConfigureAwait(false));
        foreach (string text in await connection.QueryAsync<string>(Command("SELECT DISTINCT Text FROM Quots WHERE IsFavourite = 1;"))
                     .ConfigureAwait(false))
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                favourites.Add(text);
            }
        }
        if (favourites.Count > rowLimit)
        {
            throw new BackupFormatException("The saved data is too large to export and restore on this device.");
        }

        ChatExportSnapshot chat = await ChatRepository.ReadExportSnapshotAsync(
            connection, transaction, CommandTimeoutSeconds, limit, cancellationToken).ConfigureAwait(false);

        Dictionary<long, List<ChatMessageDTO>> messagesBySession = new();
        foreach (ChatMessageDTO message in chat.Messages)
        {
            if (!messagesBySession.TryGetValue(message.SessionId, out List<ChatMessageDTO>? sessionMessages))
            {
                sessionMessages = [];
                messagesBySession.Add(message.SessionId, sessionMessages);
            }

            sessionMessages.Add(message);
        }

        List<BackupChatSessionDTO> chatSessions = new(chat.Sessions.Count);
        foreach (ChatSessionDTO session in chat.Sessions)
        {
            messagesBySession.Remove(session.Id, out List<ChatMessageDTO>? messages);
            chatSessions.Add(new BackupChatSessionDTO
            {
                Session = new BackupChatSessionInfoDTO
                {
                    Id = session.Id,
                    Title = session.Title,
                    CreatedAt = session.CreatedAt,
                    UpdatedAt = session.UpdatedAt,
                    Emotion = session.Emotion,
                    Theme = session.Theme,
                    FirstIntensity = session.FirstIntensity,
                    LastIntensity = session.LastIntensity,
                    StateJson = session.StateJson,
                    BackupKey = session.BackupKey
                },
                Messages = messages is null ? Array.Empty<ChatMessageDTO>() : messages
            });
        }

        SafetyPlanDTO? safetyPlan = await ReadExportDocumentAsync(
            ClinicalCareRepository.SafetyPlanMetadataKey, ClinicalCareJsonContext.Default.SafetyPlanDTO).ConfigureAwait(false);
        AppBackupDTO snapshot = new()
        {
            ExportedAtUtc = exportedAt,
            MoodEntries = await ReadRowsAsync<MoodEntryDTO>(UserProgressSql.SelectMoodsInRange,
                new { fromUtc = (string?)null, toUtc = (string?)null, limit }).ConfigureAwait(false),
            TestResults = await ReadRowsAsync<TestResultDTO>(UserProgressSql.SelectAllTestResults, new { limit }).ConfigureAwait(false),
            Completions = await ReadRowsAsync<CompletionDTO>(BackupSql.SelectTechniqueCompletions, new { limit }).ConfigureAwait(false),
            SessionResults = await ReadRowsAsync<SessionResultDTO>(BackupSql.SelectSessionResults, new { limit }).ConfigureAwait(false),
            ChatSessions = chatSessions,
            SafetyPlan = safetyPlan is { IsEmpty: true, UpdatedAt: null } ? null : safetyPlan,
            ChatMemory = chat.Memory,
            FavoriteQuoteTexts = favourites.OrderBy(text => text, StringComparer.Ordinal).ToList(),
            Techniques = await ReadRowsAsync<BackupTechniqueDTO>(BackupSql.SelectTechniques, new { Limit = limit }).ConfigureAwait(false),
            LatestRiskAssessment = await ClinicalCareRepository.GetLatestRiskAssessmentAsync(
                connection, transaction, CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false),
            TherapyProgram = await ClinicalCareRepository.GetActiveProgramAsync(
                connection, transaction, CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false),
            Escalations = await ClinicalCareRepository.GetRecentEscalationsAsync(
                connection, transaction, CommandTimeoutSeconds, escalationLimit + 1, cancellationToken).ConfigureAwait(false),
            ExposurePlan = await ReadExportDocumentAsync(ExposureRepository.MetadataKey, ExposureJsonContext.Default.ExposurePlan).ConfigureAwait(false),
            Reading = await ReadExportDocumentAsync(ReadingRepository.MetadataKey, ReadingJsonContext.Default.ReadingState).ConfigureAwait(false),
            Body = await ReadExportDocumentAsync(BodyRepository.MetadataKey, BodyJsonContext.Default.BodyLog).ConfigureAwait(false),
            SavedNextStep = SavedNextStepCollection.Serialize(
                SavedNextStepCollection.Parse(await ReadMetadataAsync(UserProgressSql.SavedNextStepMetadataKey).ConfigureAwait(false)))
        };
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return snapshot;

        CommandDefinition Command(string sql, object? args = null) =>
            DapperCommandFactory.Create(sql, args, transaction, CommandTimeoutSeconds, cancellationToken);

        async Task<IReadOnlyList<T>> ReadRowsAsync<T>(string sql, object args) =>
            (await connection.QueryAsync<T>(Command(sql, args)).ConfigureAwait(false)).AsList();

        Task<string?> ReadMetadataAsync(string key) =>
            connection.ExecuteScalarAsync<string?>(Command("SELECT Value FROM AppMetadata WHERE Key = @key;", new { key }));

        async Task<T?> ReadExportDocumentAsync<T>(string key, JsonTypeInfo<T> type) where T : class
        {
            string? json = await ReadMetadataAsync(key).ConfigureAwait(false);
            if (json is null)
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize(json, type) ?? throw new JsonException("The saved document is null.");
            }
            catch (JsonException error)
            {
                throw new BackupExportDataException($"The saved document '{key}' could not be read for export.", error);
            }
        }
    }

    public async Task<BackupImportResult> ImportAsync(AppBackupDTO backup, CancellationToken cancellationToken = default)
    {
        await using SqliteConnection connection = await OpenConnectionAsync(cancellationToken);
        await using SqliteTransaction transaction =
            (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        // Any failure leaves the transaction uncommitted, so disposing it rolls everything back: no half-restored database.
        Dictionary<Type, Dictionary<string, PropertyInfo>> parameterProperties = new();

        async Task<int> RunBatchAsync(string sql, IReadOnlyList<object> batch)
        {
            StringBuilder batchSql = new(sql.Length * batch.Count);
            DynamicParameters batchParameters = new();
            for (int rowIndex = 0; rowIndex < batch.Count; rowIndex++)
            {
                object row = batch[rowIndex];
                Type rowType = row.GetType();
                if (!parameterProperties.TryGetValue(rowType, out Dictionary<string, PropertyInfo>? properties))
                {
                    properties = rowType.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                        .ToDictionary(property => property.Name, StringComparer.Ordinal);
                    parameterProperties.Add(rowType, properties);
                }

                foreach ((string name, PropertyInfo property) in properties)
                {
                    batchParameters.Add(name + "_" + rowIndex, property.GetValue(row));
                }

                // Single-pass token replacement prevents prefix collisions (e.g. @Note vs @Notes).
                string rowSql = ParameterPattern().Replace(sql, match =>
                {
                    string name = match.Groups[1].Value;
                    return properties.ContainsKey(name) ? "@" + name + "_" + rowIndex : match.Value;
                });
                batchSql.AppendLine(rowSql);
            }

            return await connection.ExecuteAsync(DapperCommandFactory.Create(
                batchSql.ToString(), batchParameters, transaction, CommandTimeoutSeconds, cancellationToken)).ConfigureAwait(false);
        }

        async Task<int> RunManyAsync(string sql, System.Collections.IEnumerable rows)
        {
            List<object> batch = new(ImportCommandBatchSize);
            int affected = 0;
            foreach (object? row in rows)
            {
                cancellationToken.ThrowIfCancellationRequested();
                batch.Add(row ?? throw new InvalidOperationException("A backup import row is missing."));
                if (batch.Count == ImportCommandBatchSize)
                {
                    affected += await RunBatchAsync(sql, batch).ConfigureAwait(false);
                    batch.Clear();
                }
            }

            if (batch.Count > 0)
            {
                affected += await RunBatchAsync(sql, batch).ConfigureAwait(false);
            }

            return affected;
        }

        Func<string, object, Task<int>> run = (sql, parameters) => parameters is System.Collections.IEnumerable rows && parameters is not string
            ? RunManyAsync(sql, rows)
            : connection.ExecuteAsync(DapperCommandFactory.Create(sql, parameters, transaction, CommandTimeoutSeconds, cancellationToken));

        Dictionary<string, int> moodsAt = backup.MoodEntries.GroupBy(mood => SqliteTime.ToIso(mood.RecordedAt))
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        int moods = await run(BackupSql.InsertMood, backup.MoodEntries.Select(mood =>
        {
            string recordedAt = SqliteTime.ToIso(mood.RecordedAt);
            string backupKey = !string.IsNullOrWhiteSpace(mood.BackupKey) ? mood.BackupKey
                : "legacy:" + (mood.MoodEntryId > 0
                    ? mood.MoodEntryId.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + recordedAt
                    : Guid.NewGuid().ToString("N"));
            return new
            {
                mood.MoodLevel,
                mood.Note,
                RecordedAt = recordedAt,
                BackupKey = backupKey,
                Legacy = string.IsNullOrWhiteSpace(mood.BackupKey),
                AllowTimeMatch = moodsAt[recordedAt] == 1
            };
        })).ConfigureAwait(false);
        // The journal streak counts mood check-ins as completions; RecordMoodAsync writes both, so a restore must too.
        await run(BackupSql.InsertMoodCompletion, backup.MoodEntries.Select(mood => new
        {
            RecordedAt = SqliteTime.ToIso(mood.RecordedAt)
        })).ConfigureAwait(false);

        int tests = await run(BackupSql.InsertTestResult, backup.TestResults.Select(result => new
        {
            result.TestId,
            result.Score,
            result.Summary,
            result.DetailJson,
            CompletedAt = SqliteTime.ToIso(result.CompletedAt)
        })).ConfigureAwait(false);

        int completions = await run(BackupSql.InsertCompletion, backup.Completions.Select(completion => new
        {
            completion.CompletionKind,
            completion.ItemKey,
            completion.ModuleName,
            completion.PageName,
            CompletedAt = SqliteTime.ToIso(completion.CompletedAt),
            completion.DurationSeconds
        })).ConfigureAwait(false);

        // A later note or rating must not turn a local result into a different session. Keep separate rows
        // when the same snapshot really contains more than one result with the same stable fields.
        List<object> importedResults = new(backup.SessionResults.Count);
        List<object> journalResults = [];
        int sessionResults = 0;
        int updatedThoughtRecords = 0;
        DateTime importTime = DateTime.UtcNow;
        foreach (var group in backup.SessionResults.GroupBy(result => new
        {
            result.ItemKey,
            CompletedAt = SqliteTime.ToIso(result.CompletedAt),
            result.DurationSeconds,
            result.PayloadJson,
            result.PreIntensity,
            result.ProgramType,
            result.ProgramWeek
        }))
        {
            var distinct = group
                .Select(result => (Session: result, Key: result.SavedToJournal && group.Key.ItemKey == "ThoughtRecord"
                    ? ReadThoughtRecordRestoreKey(result)
                    : null))
                .OrderByDescending(entry => entry.Session.SavedToJournal)
                .ThenByDescending(entry => entry.Session.FollowUpUpdatedAt)
                .DistinctBy(entry => (entry.Key, entry.Key is null ? entry.Session.PostIntensity : null,
                    entry.Key is null ? entry.Session.Note : null))
                .ToList();
            if (distinct.Count > 1)
            {
                // Match exact copies before using any remaining local rows for older revisions in the snapshot.
                IEnumerable<(int? PostIntensity, string? Note)> local = await connection.QueryAsync<(int?, string?)>(
                    DapperCommandFactory.Create(BackupSql.SelectSessionResultEdits, group.Key, transaction,
                        CommandTimeoutSeconds, cancellationToken)).ConfigureAwait(false);
                HashSet<(int?, string?)> localEdits = local.ToHashSet();
                distinct = distinct.OrderByDescending(entry => entry.Key is not null)
                    .ThenByDescending(entry => localEdits.Contains((entry.Session.PostIntensity, entry.Session.Note))).ToList();
            }

            for (int index = 0; index < distinct.Count; index++)
            {
                (SessionResultDTO result, string? portableKey) = distinct[index];
                DateTime? followUpUpdatedAt = result.SavedToJournal && group.Key.ItemKey == "ThoughtRecord"
                    && result.FollowUpUpdatedAt is { } updatedAt && updatedAt != default && updatedAt.ToUniversalTime() <= importTime
                    ? updatedAt
                    : null;
                var imported = new
                {
                    group.Key.ItemKey,
                    group.Key.CompletedAt,
                    group.Key.DurationSeconds,
                    group.Key.PayloadJson,
                    group.Key.PreIntensity,
                    group.Key.ProgramType,
                    group.Key.ProgramWeek,
                    result.PostIntensity,
                    result.Note,
                    result.SavedToJournal,
                    FollowUpEvent = followUpUpdatedAt.HasValue ? result.FollowUpEvent : null,
                    FollowUpConclusion = followUpUpdatedAt.HasValue ? result.FollowUpConclusion : null,
                    FollowUpUpdatedAt = followUpUpdatedAt.HasValue ? SqliteTime.ToIso(followUpUpdatedAt.Value) : null,
                    RestoreKey = result.SavedToJournal && group.Key.ItemKey == "ThoughtRecord"
                        ? portableKey ?? ThoughtRecordBackupIdentity.FromLegacySnapshot(result)
                        : null,
                    HasPortableRestoreKey = portableKey is not null,
                    MatchingResultIndex = index
                };
                if (portableKey is not null)
                {
                    bool conflicts = await connection.ExecuteScalarAsync<bool>(DapperCommandFactory.Create(
                        BackupSql.HasConflictingJournalThoughtRecordKey, imported, transaction,
                        CommandTimeoutSeconds, cancellationToken)).ConfigureAwait(false);
                    if (conflicts)
                    {
                        throw new BackupFormatException("A thought record key in the backup belongs to a different local session.");
                    }

                    // Bind a matching unkeyed row before another portable result can claim it.
                    sessionResults += await run(BackupSql.InsertPortableJournalThoughtRecord, imported).ConfigureAwait(false);
                    updatedThoughtRecords += await run(BackupSql.MergeJournalThoughtRecord, imported).ConfigureAwait(false);
                    await run(BackupSql.BindJournalThoughtRecordRestoreKey, imported).ConfigureAwait(false);
                    continue;
                }

                importedResults.Add(imported);
                if (imported.RestoreKey is not null)
                {
                    journalResults.Add(imported);
                }
            }
        }

        sessionResults += await run(BackupSql.InsertSessionResult, importedResults).ConfigureAwait(false);
        // Keep ambiguous reflections separately and retain the original snapshot key even after local edits.
        sessionResults += await run(BackupSql.InsertAmbiguousJournalThoughtRecord, journalResults).ConfigureAwait(false);
        updatedThoughtRecords += await run(BackupSql.MergeJournalThoughtRecord, journalResults).ConfigureAwait(false);
        await run(BackupSql.BindJournalThoughtRecordRestoreKey, journalResults).ConfigureAwait(false);

        DateTime SafeSessionTime(DateTime time) =>
            time.ToUniversalTime() <= importTime ? time : DateTime.UnixEpoch;
        DateTime Revision(BackupChatSessionInfoDTO session) =>
            session.UpdatedAt == default || session.UpdatedAt.ToUniversalTime() > importTime
                ? SafeSessionTime(session.CreatedAt)
                : session.UpdatedAt;
        List<(BackupChatSessionDTO Chat, string Key)> chatImports = backup.ChatSessions
            .Select(chat => (chat, GetBackupKey(chat.Session)))
            .ToList();
        int chats = await run(BackupSql.InsertChatSession, chatImports.Select(item => new
        {
            item.Chat.Session.Title,
            CreatedAt = SqliteTime.ToIso(SafeSessionTime(item.Chat.Session.CreatedAt)),
            UpdatedAt = SqliteTime.ToIso(Revision(item.Chat.Session)),
            item.Chat.Session.Emotion,
            item.Chat.Session.Theme,
            item.Chat.Session.FirstIntensity,
            item.Chat.Session.LastIntensity,
            item.Chat.Session.StateJson,
            BackupKey = item.Key
        })).ConfigureAwait(false);

        Dictionary<string, long> sessionIds = new(StringComparer.Ordinal);
        foreach (string[] keys in chatImports.Select(item => item.Key).Chunk(500))
        {
            IEnumerable<ChatSessionKeyRow> rows = await connection.QueryAsync<ChatSessionKeyRow>(DapperCommandFactory.Create(
                "SELECT BackupKey, SessionId FROM ChatSessions WHERE BackupKey IN @BackupKeys;",
                new { BackupKeys = keys },
                transaction,
                CommandTimeoutSeconds,
                cancellationToken)).ConfigureAwait(false);
            foreach (ChatSessionKeyRow row in rows)
            {
                sessionIds[row.BackupKey] = row.SessionId;
            }
        }

        await run(BackupSql.MergeChatSession, chatImports.Select(item => new
        {
            SessionId = sessionIds[item.Key],
            item.Chat.Session.Title,
            Manual = CompanionState.Deserialize(item.Chat.Session.StateJson).HasManualTitle,
            UpdatedAt = SqliteTime.ToIso(Revision(item.Chat.Session)),
            ImportTime = SqliteTime.ToIso(importTime),
            LastMessageAt = SqliteTime.ToIso(item.Chat.Messages.Select(message => message.CreatedAt.ToUniversalTime())
                .Where(created => created <= importTime).Max(created => (DateTime?)created)),
            item.Chat.Session.Emotion,
            item.Chat.Session.Theme,
            item.Chat.Session.FirstIntensity,
            item.Chat.Session.LastIntensity,
            item.Chat.Session.StateJson
        })).ConfigureAwait(false);

        await connection.ExecuteAsync(DapperCommandFactory.Create(
            "DROP TABLE IF EXISTS temp.BackupChatMessageImportKeys;",
            transaction: transaction,
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        await connection.ExecuteAsync(DapperCommandFactory.Create(
            BackupSql.CreateChatMessageImportKeys,
            transaction: transaction,
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        int chatMessages = 0;
        try
        {
            foreach (var chatBatchItems in chatImports.Chunk(ChatMessageCountBatchSize))
            {
                BackupChatSessionDTO[] chatBatch = chatBatchItems.Select(item => item.Chat).ToArray();
                string[] keyBatch = chatBatchItems.Select(item => item.Key).ToArray();
                ChatMessageDTO[][] orderedMessages = chatBatch
                    .Select(chat => chat.Messages.OrderBy(item => item.CreatedAt.ToUniversalTime()).ThenBy(item => item.Id).ToArray())
                    .ToArray();
                long[] batchSessionIds = keyBatch.Select(key => sessionIds[key]).Distinct().ToArray();
                Dictionary<(long SessionId, int Role, string Text, string CreatedAt), int> keyIds = new();

                IEnumerable<ChatMessageKeyImportParameters> GetMessageKeys()
                {
                    for (int index = 0; index < chatBatch.Length; index++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        BackupChatSessionDTO chat = chatBatch[index];
                        long sessionId = sessionIds[keyBatch[index]];
                        foreach (ChatMessageDTO message in orderedMessages[index])
                        {
                            (long SessionId, int Role, string Text, string CreatedAt) messageKey = (
                                sessionId,
                                (int)message.Role,
                                message.Text,
                                SqliteTime.ToIso(message.OriginalCreatedAt ?? message.CreatedAt));
                            if (keyIds.ContainsKey(messageKey))
                            {
                                continue;
                            }

                            int keyId = keyIds.Count + 1;
                            keyIds.Add(messageKey, keyId);
                            yield return new ChatMessageKeyImportParameters(
                                keyId,
                                messageKey.SessionId,
                                messageKey.Role,
                                messageKey.Text,
                                messageKey.CreatedAt);
                        }
                    }
                }

                await run(BackupSql.InsertChatMessageImportKey, GetMessageKeys()).ConfigureAwait(false);
                IEnumerable<ChatMessageCountRow> countRows = await connection.QueryAsync<ChatMessageCountRow>(DapperCommandFactory.Create(
                    BackupSql.SelectChatMessageCounts,
                    new { SessionIds = batchSessionIds },
                    transaction,
                    CommandTimeoutSeconds,
                    cancellationToken)).ConfigureAwait(false);
                Dictionary<int, long> existingMessageCounts = countRows.ToDictionary(row => row.KeyId, row => row.MessageCount);

                IEnumerable<ChatMessageImportParameters> GetMissingMessages()
                {
                    for (int index = 0; index < chatBatch.Length; index++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        BackupChatSessionDTO chat = chatBatch[index];
                        long sessionId = sessionIds[keyBatch[index]];
                        Dictionary<int, int> occurrences = new();
                        foreach (ChatMessageDTO message in orderedMessages[index])
                        {
                            (long SessionId, int Role, string Text, string CreatedAt) messageKey = (
                                sessionId,
                                (int)message.Role,
                                message.Text,
                                SqliteTime.ToIso(message.OriginalCreatedAt ?? message.CreatedAt));
                            int keyId = keyIds[messageKey];
                            occurrences.TryGetValue(keyId, out int occurrence);
                            occurrence++;
                            occurrences[keyId] = occurrence;

                            if (existingMessageCounts.TryGetValue(keyId, out long existingCount)
                                && occurrence <= existingCount)
                            {
                                continue;
                            }

                            bool futureDate = message.CreatedAt.ToUniversalTime() > importTime;
                            yield return new ChatMessageImportParameters(
                                sessionId,
                                messageKey.Role,
                                messageKey.Text,
                                SqliteTime.ToIso(futureDate ? importTime : message.CreatedAt),
                                message.OriginalCreatedAt is not null || futureDate ? messageKey.CreatedAt : null,
                                ChatQuickReplyJson.Serialize(message.QuickReplies));
                        }
                    }
                }

                chatMessages += await run(BackupSql.InsertChatMessage, GetMissingMessages()).ConfigureAwait(false);
                await connection.ExecuteAsync(DapperCommandFactory.Create(
                    BackupSql.ClearChatMessageImportKeys,
                    transaction: transaction,
                    commandTimeout: CommandTimeoutSeconds,
                    cancellationToken: cancellationToken)).ConfigureAwait(false);
            }
        }
        catch
        {
            try
            {
                await connection.ExecuteAsync(DapperCommandFactory.Create(
                    BackupSql.DropChatMessageImportKeys,
                    transaction: transaction,
                    commandTimeout: CommandTimeoutSeconds,
                    cancellationToken: CancellationToken.None)).ConfigureAwait(false);
            }
            catch
            {
                // The import transaction will roll back, removing its temporary staging table if cleanup also fails.
            }

            throw;
        }

        await connection.ExecuteAsync(DapperCommandFactory.Create(
            BackupSql.DropChatMessageImportKeys,
            transaction: transaction,
            commandTimeout: CommandTimeoutSeconds,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        // What the companion already learned on this device wins over the backup: only missing keys are filled.
        await run(BackupSql.InsertChatMemoryIfMissing, backup.ChatMemory.Select(pair => new { Key = pair.Key, Value = pair.Value }))
            .ConfigureAwait(false);

        string[] favoriteTexts = backup.FavoriteQuoteTexts.Where(text => !string.IsNullOrWhiteSpace(text))
            .Distinct(StringComparer.Ordinal).ToArray();
        // The backup only stores the text, so keep the author and theme already on this device.
        await run(BackupSql.RestoreFavoriteQuote, favoriteTexts.Select(text => new { Text = text })).ConfigureAwait(false);
        await MergeFavouriteTextsAsync(connection, transaction, favoriteTexts, cancellationToken).ConfigureAwait(false);

        int techniques = await run(BackupSql.InsertTechnique, backup.Techniques.Select(technique => new
        {
            technique.Number,
            technique.Date,
            technique.Header,
            technique.Description,
            technique.Subject,
            technique.Author,
            technique.Algorithm,
            technique.Image,
            technique.IsCompleted
        })).ConfigureAwait(false);

        // Assessment timestamps determine whether an imported record is newer than the local record.
        if (backup.LatestRiskAssessment is { } risk)
        {
            await run(BackupSql.InsertRiskAssessmentIfNewest, new
            {
                AssessedAt = SqliteTime.ToIso(risk.AssessedAt),
                risk.Source,
                risk.Notes,
                risk.HasSelfHarmThoughts,
                risk.HasSevereDisorientation,
                risk.HasSubstanceRisk,
                risk.HasSevereInsomnia,
                RiskLevel = risk.RiskLevel.ToString().ToLowerInvariant()
            }).ConfigureAwait(false);
        }

        if (backup.TherapyProgram is { } program)
        {
            await run(BackupSql.InsertProgramIfNoneActive, new
            {
                ProgramKey = program.ProgramType.ToString(),
                StartedAt = SqliteTime.ToIso(program.StartedAt),
                program.CurrentWeek,
                IsActive = program.IsActive ? 1 : 0
            }).ConfigureAwait(false);
        }

        await run(BackupSql.InsertEscalation, backup.Escalations.Select(escalation => new
        {
            CreatedAt = SqliteTime.ToIso(escalation.CreatedAt),
            RiskLevel = escalation.RiskLevel.ToString().ToLowerInvariant(),
            escalation.TriggerSource,
            escalation.Action,
            escalation.Notes
        })).ConfigureAwait(false);

        // Documents belong to the same restore transaction as the rows.
        async Task WriteDocument<T>(string key, T value, JsonTypeInfo<T> type) =>
            await run("INSERT INTO AppMetadata (Key, Value) VALUES (@key, @value) ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;",
                new { key, value = JsonSerializer.Serialize(value, type) }).ConfigureAwait(false);

        async Task<T?> ReadDocument<T>(string key, JsonTypeInfo<T> type) where T : class
        {
            string? json = await connection.ExecuteScalarAsync<string?>(DapperCommandFactory.Create(
                "SELECT Value FROM AppMetadata WHERE Key = @key;", new { key }, transaction,
                CommandTimeoutSeconds, cancellationToken)).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonSerializer.Deserialize(json, type); }
            catch (JsonException)
            {
                await run("INSERT INTO AppMetadata (Key, Value) VALUES (@key, @value) ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;",
                    new { key = key + ".unreadable", value = json }).ConfigureAwait(false);
                return null;
            }
        }

        bool safetyPlanImported = false;
        if (backup.SafetyPlan is { } plan && (!plan.IsEmpty || plan.UpdatedAt is not null))
        {
            var local = await ReadDocument("SafetyPlan", BackupJsonContext.Default.SafetyPlanDTO);
            if (local is not null)
            {
                local = ClinicalCareRepository.NormalizeSafetyPlan(local);
            }

            bool localIsNewer = local is not null && (!local.IsEmpty || local.UpdatedAt is not null)
                && (plan.UpdatedAt is null || (local.UpdatedAt is { } localAt && localAt >= plan.UpdatedAt));
            if (!localIsNewer)
            {
                await WriteDocument("SafetyPlan", plan, BackupJsonContext.Default.SafetyPlanDTO);
                safetyPlanImported = true;
            }
        }
        bool exposurePlanKeptLocal = false;
        if (backup.ExposurePlan is { } exposure)
        {
            exposurePlanKeptLocal = await ReadDocument(ExposureRepository.MetadataKey, ExposureJsonContext.Default.ExposurePlan) is not null;
            if (!exposurePlanKeptLocal)
            {
                await WriteDocument(ExposureRepository.MetadataKey, exposure, ExposureJsonContext.Default.ExposurePlan);
            }
        }

        bool readingKeptLocal = false;
        if (backup.Reading is { IsEmpty: false } reading)
        {
            ReadingState? local = await ReadDocument(ReadingRepository.MetadataKey, ReadingJsonContext.Default.ReadingState);
            if (local is { IsEmpty: false })
            {
                var courses = local.Courses.ToList();
                foreach (CourseProgress incoming in reading.Courses)
                {
                    int index = courses.FindIndex(course => course.CourseId == incoming.CourseId);
                    if (index < 0)
                    {
                        courses.Add(incoming);
                        continue;
                    }

                    CourseProgress existing = courses[index];
                    if (IsSameCoursePrefix(existing, incoming))
                    {
                        if (incoming.Days.Count > existing.Days.Count
                            || (incoming.FinishedUtc.HasValue && !existing.FinishedUtc.HasValue))
                        {
                            courses[index] = incoming;
                        }
                    }
                    else if (!IsSameCoursePrefix(incoming, existing))
                    {
                        readingKeptLocal = true;
                    }
                }
                ReadingState lastOpened = local.LastArticleId is null
                    || (reading.LastArticleId is not null && reading.LastOpenedUtc > (local.LastOpenedUtc ?? DateTime.MinValue))
                    ? reading : local;
                reading = reading with
                {
                    Read = local.Read.Union(reading.Read, StringComparer.Ordinal).ToArray(),
                    Saved = local.Saved.Union(reading.Saved, StringComparer.Ordinal).ToArray(),
                    LastArticleId = lastOpened.LastArticleId,
                    LastOpenedUtc = lastOpened.LastOpenedUtc,
                    Courses = courses
                };
            }

            await WriteDocument(ReadingRepository.MetadataKey, reading, ReadingJsonContext.Default.ReadingState);
        }
        if (backup.Body is { Entries.Count: > 0 } body)
        {
            var local = await ReadDocument(BodyRepository.MetadataKey, BodyJsonContext.Default.BodyLog);
            await WriteDocument(BodyRepository.MetadataKey, BodyService.Merge(local, body), BodyJsonContext.Default.BodyLog);
        }

        if (backup.SavedNextStep is { } savedNextStep)
        {
            const string key = UserProgressSql.SavedNextStepMetadataKey;
            string? local = await connection.QuerySingleOrDefaultAsync<string>(DapperCommandFactory.Create(
                UserProgressSql.SelectSavedNextStep, new { key }, transaction, CommandTimeoutSeconds, cancellationToken))
                .ConfigureAwait(false);
            if (SavedNextStepCollection.Parse(local).Count == 0)
            {
                await run(UserProgressSql.UpsertSavedNextStep, new { key, value = savedNextStep }).ConfigureAwait(false);
            }
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new BackupImportResult(
            moods,
            tests,
            completions,
            sessionResults,
            chats,
            safetyPlanImported,
            techniques,
            ChatMessages: chatMessages)
        {
            ExposurePlanKeptLocal = exposurePlanKeptLocal,
            ReadingKeptLocal = readingKeptLocal,
            UpdatedThoughtRecords = updatedThoughtRecords
        };
    }

    // A restart is a different attempt. Only replace progress when its already completed days are identical.
    private static bool IsSameCoursePrefix(CourseProgress prefix, CourseProgress full) =>
        prefix.StartedUtc == full.StartedUtc
        && prefix.Days.Count <= full.Days.Count
        && prefix.Days.SequenceEqual(full.Days.Take(prefix.Days.Count));

    private static string? ReadThoughtRecordRestoreKey(SessionResultDTO result) =>
        result.RestoreKey is { Length: 64 } key && key.All(char.IsAsciiHexDigit) ? key.ToUpperInvariant() : null;

    private static string GetBackupKey(BackupChatSessionInfoDTO session)
    {
        if (!string.IsNullOrWhiteSpace(session.BackupKey))
        {
            return session.BackupKey!;
        }

        // Older format-2 backups have no stable key. The source id and creation timestamp match the migration key and keep
        // same-named sessions distinct across repeat restores.
        return "legacy:" + session.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + SqliteTime.ToIso(session.CreatedAt);
    }

    private async Task MergeFavouriteTextsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        IReadOnlyList<string> imported,
        CancellationToken cancellationToken)
    {
        if (imported.Count == 0)
        {
            return;
        }

        string? existing = await connection.ExecuteScalarAsync<string?>(DapperCommandFactory.Create(
            "SELECT Value FROM AppMetadata WHERE Key = @key;",
            new { key = FavoriteQuoteTextsCodec.MetadataKey },
            transaction,
            CommandTimeoutSeconds,
            cancellationToken)).ConfigureAwait(false);

        HashSet<string> texts = FavoriteQuoteTextsCodec.Decode(existing);

        int before = texts.Count;
        texts.UnionWith(imported);

        if (texts.Count == before)
        {
            return;
        }

        await connection.ExecuteAsync(DapperCommandFactory.Create(
            """
            INSERT INTO AppMetadata (Key, Value) VALUES (@key, @value)
            ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;
            """,
            new { key = FavoriteQuoteTextsCodec.MetadataKey, value = FavoriteQuoteTextsCodec.Encode(texts) },
            transaction,
            CommandTimeoutSeconds,
            cancellationToken)).ConfigureAwait(false);
    }

    [GeneratedRegex("@([A-Za-z_][A-Za-z0-9_]*)")]
    private static partial Regex ParameterPattern();

    private sealed class ChatSessionKeyRow
    {
        public string BackupKey { get; set; } = string.Empty;
        public long SessionId { get; set; }
    }

    private sealed class ChatMessageCountRow
    {
        public int KeyId { get; set; }
        public long MessageCount { get; set; }
    }

    private sealed record ChatMessageKeyImportParameters(
        int KeyId,
        long SessionId,
        int Role,
        string Text,
        string CreatedAt);

    private sealed record ChatMessageImportParameters(
        long SessionId,
        int Role,
        string Text,
        string CreatedAt,
        string? OriginalCreatedAt,
        string? QuickRepliesJson);
}
