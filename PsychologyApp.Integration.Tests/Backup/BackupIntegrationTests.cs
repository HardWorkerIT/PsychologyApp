using Microsoft.Extensions.DependencyInjection;
using PsychologyApp.Application.Abstractions.Integration;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Articles;
using PsychologyApp.Application.Chat;
using PsychologyApp.Application.DataBackup;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Quot;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Domain.Exposure;
using PsychologyApp.Testing.Data;
using System.Text.Json;
using System.Data.Common;
using Xunit;

namespace PsychologyApp.Integration.Tests.Backup;

public sealed class BackupIntegrationTests : IAsyncLifetime
{
    private static readonly DateTime LongAgo = new(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    private readonly SharedMemoryConnectionFactory _sourceFactory = new();
    private readonly SharedMemoryConnectionFactory _targetFactory = new();
    private ServiceProvider _source = null!;
    private ServiceProvider _target = null!;

    private sealed class TestChatLanguage : IChatLanguageProvider
    {
        public bool IsEnglish => true;
    }

    private sealed class EmptyQuoteCatalog : IQuotContentProvider
    {
        public Task<IReadOnlyList<QuotSeed>> LoadAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<QuotSeed>>([]);
    }

    public Task InitializeAsync()
    {
        _source = IntegrationTestServiceCollection.BuildCoreProvider(_sourceFactory, services =>
        {
            services.AddSingleton<IChatLanguageProvider>(new TestChatLanguage());
            services.AddSingleton<IQuotContentProvider>(new EmptyQuoteCatalog());
        });
        _target = IntegrationTestServiceCollection.BuildCoreProvider(_targetFactory, services =>
        {
            services.AddSingleton<IChatLanguageProvider>(new TestChatLanguage());
            services.AddSingleton<IQuotContentProvider>(new EmptyQuoteCatalog());
        });
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Import_RejectsMoodOutsideTheDiaryScaleWithoutChangingLocalData()
    {
        IBackupService backup = _target.GetRequiredService<IBackupService>();
        var payload = new AppBackupDTO
        {
            MoodEntries = [new MoodEntryDTO { MoodLevel = 99, RecordedAt = LongAgo }]
        };
        string json = JsonSerializer.Serialize(payload, BackupJsonContext.Default.AppBackupDTO);

        await Assert.ThrowsAsync<BackupFormatException>(() => backup.ImportAsync(json));

        Assert.Empty(await _target.GetRequiredService<IUserProgressService>().GetRecentMoodsAsync(10));
    }

    [Fact]
    public async Task Export_DamagedSavedDocumentFailsInsteadOfReturningAPartialBackup()
    {
        await using var connection = await _sourceFactory.CreateOpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO AppMetadata(Key, Value) VALUES ('BodyLog', '{');";
        await command.ExecuteNonQueryAsync();

        await Assert.ThrowsAsync<BackupExportDataException>(() =>
            _source.GetRequiredService<IBackupService>().ExportAsync());

        command.CommandText = "SELECT Value FROM AppMetadata WHERE Key = 'BodyLog';";
        Assert.Equal("{", await command.ExecuteScalarAsync());
    }

    [Fact]
    public async Task ExportExcludesAPracticeSavedAfterTheSnapshotWasRequested()
    {
        var gated = new GatedExportConnectionFactory(_sourceFactory);
        await using ServiceProvider services = IntegrationTestServiceCollection.BuildCoreProvider(
            _sourceFactory, registrations => IntegrationTestServiceCollection.ReplaceSingleton<IDbConnectionFactory>(registrations, gated));
        IBackupService backup = services.GetRequiredService<IBackupService>();
        IUserProgressService progress = services.GetRequiredService<IUserProgressService>();

        Task<string> export = backup.ExportAsync();
        Task<long> save;
        try
        {
            await gated.ExportOpened.Task.WaitAsync(TimeSpan.FromSeconds(5));
            save = progress.RecordSessionOutcomeAsync(new SessionOutcomeRequest
            {
                ItemKey = "Breathing",
                ModuleName = "Practice",
                PageName = "Breathing",
                PreIntensity = 8,
                PostIntensity = 4
            });
        }
        finally
        {
            gated.ContinueExport.TrySetResult();
        }

        AppBackupDTO first = JsonSerializer.Deserialize(await export, BackupJsonContext.Default.AppBackupDTO)!;
        Assert.Empty(first.Completions);
        Assert.Empty(first.SessionResults);
        await save;

        AppBackupDTO second = JsonSerializer.Deserialize(await backup.ExportAsync(), BackupJsonContext.Default.AppBackupDTO)!;
        Assert.Equal("Breathing", Assert.Single(second.Completions).ItemKey);
        Assert.Equal("Breathing", Assert.Single(second.SessionResults).ItemKey);
        PracticeIntensitySample sample = Assert.Single(await progress.GetRecentPracticeIntensityAsync(300));
        Assert.Equal("Breathing", sample.ItemKey);
        Assert.Equal(8, sample.PreIntensity);
        Assert.Equal(4, sample.PostIntensity);
    }

    private sealed class GatedExportConnectionFactory(SharedMemoryConnectionFactory inner) : IDbConnectionFactory
    {
        private int _opened;
        public TaskCompletionSource ExportOpened { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource ContinueExport { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public string DatabasePath => inner.DatabasePath;

        public async Task<DbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _opened) == 1)
            {
                ExportOpened.TrySetResult();
                await ContinueExport.Task.WaitAsync(cancellationToken);
            }

            return await inner.CreateOpenConnectionAsync(cancellationToken);
        }
    }

    [Fact]
    public async Task RoundTrip_KeepsOriginalTimestampsAndChats()
    {
        await _source.GetRequiredService<IUserProgressService>().RecordMoodAsync(4, "calm", LongAgo);
        IChatRepository sourceChat = _source.GetRequiredService<IChatRepository>();
        long sessionId = await sourceChat.CreateSessionAsync("first", LongAgo);
        await sourceChat.AddMessageAsync(new ChatMessageDTO { SessionId = sessionId, Role = ChatRole.User, Text = "hi", CreatedAt = LongAgo });
        await sourceChat.SetMemoryAsync("name", "Sam");

        string json = await _source.GetRequiredService<IBackupService>().ExportAsync();
        BackupImportResult result = await _target.GetRequiredService<IBackupService>().ImportAsync(json);

        Assert.Equal(1, result.MoodEntries);
        Assert.Equal(1, result.ChatSessions);
        IReadOnlyList<MoodEntryDTO> moods = await _target.GetRequiredService<IUserProgressService>().GetMoodsAsync();
        Assert.Equal(LongAgo, Assert.Single(moods).RecordedAt);
        IChatRepository targetChat = _target.GetRequiredService<IChatRepository>();
        ChatSessionDTO session = Assert.Single(await targetChat.GetSessionsAsync());
        Assert.Equal("hi", Assert.Single(await targetChat.GetMessagesAsync(session.Id)).Text);
        Assert.Equal("Sam", (await targetChat.GetMemoryAsync())["name"]);
    }

    [Fact]
    public async Task ImportNormalizesAliasesOfTheSamePracticeCounter()
    {
        string canonical = ChatMemoryKeys.Tried(PsychologyApp.Domain.Practice.TechniqueId.Breathing);
        string legacy = ChatMemoryKeys.TriedPrefix + PsychologyApp.Domain.Practice.TechniqueId.Breathing.ToString("D");
        IChatRepository sourceChat = _source.GetRequiredService<IChatRepository>();
        await sourceChat.SetMemoryAsync(canonical, "2");
        await sourceChat.SetMemoryAsync(legacy, "3");
        await sourceChat.SetMemoryAsync(ChatMemoryKeys.Name, "Sam");
        string json = await _source.GetRequiredService<IBackupService>().ExportAsync();

        await _target.GetRequiredService<IBackupService>().ImportAsync(json);

        IReadOnlyDictionary<string, string> memory = await _target.GetRequiredService<IChatRepository>().GetMemoryAsync();
        Assert.Equal("3", memory[canonical]);
        Assert.DoesNotContain(legacy, memory.Keys);
        Assert.Equal("Sam", memory[ChatMemoryKeys.Name]);
    }

    [Fact]
    public async Task EncryptedBackup_NeedsThePassphrase_AndRestoresTheSameData()
    {
        await _source.GetRequiredService<IUserProgressService>().RecordMoodAsync(4, "a private note", LongAgo);
        IBackupService source = _source.GetRequiredService<IBackupService>();
        IBackupService target = _target.GetRequiredService<IBackupService>();

        string file = await source.ExportEncryptedAsync("correct horse battery");

        Assert.True(target.IsEncrypted(file));
        Assert.DoesNotContain("a private note", file);
        await Assert.ThrowsAsync<BackupPassphraseException>(() => target.ImportAsync(file));
        await Assert.ThrowsAsync<BackupPassphraseException>(() => target.ImportEncryptedAsync(file, "wrong passphrase"));
        Assert.Empty(await _target.GetRequiredService<IUserProgressService>().GetMoodsAsync());

        BackupImportResult result = await target.ImportEncryptedAsync(file, "correct horse battery");

        Assert.Equal(1, result.MoodEntries);
        Assert.Equal("a private note", Assert.Single(await _target.GetRequiredService<IUserProgressService>().GetMoodsAsync()).Note);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Import_ClearedSafetyPlanSurvivesOlderBackupsAndTravelsToAnotherDevice(bool clockMovedBack)
    {
        IClinicalCareRepository source = _source.GetRequiredService<IClinicalCareRepository>();
        IClinicalCareRepository target = _target.GetRequiredService<IClinicalCareRepository>();
        IBackupService exporter = _source.GetRequiredService<IBackupService>();
        IBackupService importer = _target.GetRequiredService<IBackupService>();
        await source.SaveSafetyPlanAsync(new SafetyPlanDTO
        {
            Contacts = [new SafetyPlanContactDTO { Name = "old contact", Phone = "123" }],
            UpdatedAt = LongAgo
        });
        string old = await exporter.ExportAsync();
        await importer.ImportAsync(old);
        Assert.Single((await target.GetSafetyPlanAsync())!.Contacts);

        await source.SaveSafetyPlanAsync(new SafetyPlanDTO { UpdatedAt = LongAgo.AddDays(clockMovedBack ? -1 : 1) });
        string cleared = await exporter.ExportAsync();
        await _source.GetRequiredService<IBackupService>().ImportAsync(old);
        Assert.True((await source.GetSafetyPlanAsync())!.IsEmpty);
        await importer.ImportAsync(cleared);
        await importer.ImportAsync(old);

        SafetyPlanDTO restored = Assert.IsType<SafetyPlanDTO>(await target.GetSafetyPlanAsync());
        Assert.True(restored.IsEmpty);
        Assert.True(restored.UpdatedAt > LongAgo);
    }

    [Fact]
    public async Task Import_OldMoodSnapshotDoesNotRestoreThePreviousVersionAsAnotherEntry()
    {
        IUserProgressService source = _source.GetRequiredService<IUserProgressService>();
        IBackupService exporter = _source.GetRequiredService<IBackupService>();
        IBackupService importer = _target.GetRequiredService<IBackupService>();
        long id = await source.RecordMoodAsync(2, "original note", LongAgo);
        string old = await exporter.ExportAsync();
        await source.UpdateMoodEntryAsync(id, 4, "edited note");
        await importer.ImportAsync(await exporter.ExportAsync());
        await importer.ImportAsync(old);
        string legacy = JsonSerializer.Serialize(new AppBackupDTO
        {
            MoodEntries = [new MoodEntryDTO { MoodEntryId = id, MoodLevel = 2, Note = "original note", RecordedAt = LongAgo }]
        }, BackupJsonContext.Default.AppBackupDTO);
        await importer.ImportAsync(legacy);

        MoodEntryDTO entry = Assert.Single(await _target.GetRequiredService<IUserProgressService>().GetMoodsAsync());
        Assert.Equal(4, entry.MoodLevel);
        Assert.Equal("edited note", entry.Note);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Import_DifferentMoodEntriesAtTheSameTimeRemainSeparate(bool migratedLocalEntry)
    {
        IUserProgressService source = _source.GetRequiredService<IUserProgressService>();
        IUserProgressService target = _target.GetRequiredService<IUserProgressService>();
        await source.RecordMoodAsync(2, "same text", LongAgo);
        await target.RecordMoodAsync(2, "same text", LongAgo);
        if (migratedLocalEntry)
        {
            await using var connection = await _targetFactory.CreateOpenConnectionAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE MoodEntries SET BackupKey = 'legacy:' || MoodEntryId || ':' || RecordedAt;";
            await command.ExecuteNonQueryAsync();
        }
        string copy = await _source.GetRequiredService<IBackupService>().ExportAsync();

        await _target.GetRequiredService<IBackupService>().ImportAsync(copy);
        await _target.GetRequiredService<IBackupService>().ImportAsync(copy);

        Assert.Equal(2, (await target.GetMoodsAsync()).Count);
    }

    [Fact]
    public async Task Import_SameFileTwice_AddsNothingTheSecondTime()
    {
        await _source.GetRequiredService<IUserProgressService>().RecordMoodAsync(2, null, LongAgo);
        await _source.GetRequiredService<IUserProgressService>().SaveTestResultAsync("gad7", 5, "mild");
        IBackupService target = _target.GetRequiredService<IBackupService>();
        string json = await _source.GetRequiredService<IBackupService>().ExportAsync();

        await target.ImportAsync(json);
        BackupImportResult second = await target.ImportAsync(json);

        Assert.Equal(0, second.MoodEntries);
        Assert.Equal(0, second.TestResults);
        Assert.True(second.SkippedDuplicates >= 2);
        Assert.Equal(1, await _target.GetRequiredService<IUserProgressService>().CountTestResultsAsync());
        Assert.Single(await _target.GetRequiredService<IUserProgressService>().GetMoodsAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Import_RestoresQuickActionsOnlyWhenThereIsNoLocalSelection(bool hasLocalSelection)
    {
        IUserProgressService source = _source.GetRequiredService<IUserProgressService>();
        IUserProgressService target = _target.GetRequiredService<IUserProgressService>();
        SavedNextStep[] sourceActions = [SavedNextStep.MuscleRelax, SavedNextStep.ThoughtRecord];
        SavedNextStep[] localActions = [SavedNextStep.Breathing, SavedNextStep.Grounding];
        await source.SetSavedNextStepsAsync(sourceActions);
        if (hasLocalSelection)
        {
            await target.SetSavedNextStepsAsync(localActions);
        }

        string json = await _source.GetRequiredService<IBackupService>().ExportAsync();
        await _target.GetRequiredService<IBackupService>().ImportAsync(json);

        Assert.Equal(hasLocalSelection ? localActions : sourceActions, await target.GetSavedNextStepsAsync());
    }

    [Fact]
    public async Task Import_PreservesDifferentResultsAtTheSameTimestampWithoutDuplicatingThem()
    {
        AppBackupDTO backup = new()
        {
            TestResults =
            [
                new TestResultDTO { TestId = "gad7", CompletedAt = LongAgo, Score = 5, Summary = "mild" },
                new TestResultDTO { TestId = "gad7", CompletedAt = LongAgo, Score = 12, Summary = "moderate" }
            ],
            SessionResults =
            [
                new SessionResultDTO { ItemKey = "breathing", CompletedAt = LongAgo, Note = "first" },
                new SessionResultDTO { ItemKey = "breathing", CompletedAt = LongAgo, Note = "second" }
            ]
        };
        string json = JsonSerializer.Serialize(backup, BackupJsonContext.Default.AppBackupDTO);
        IBackupService service = _target.GetRequiredService<IBackupService>();
        IUserProgressService progress = _target.GetRequiredService<IUserProgressService>();

        await service.ImportAsync(json);
        BackupImportResult repeat = await service.ImportAsync(json);

        Assert.Equal(0, repeat.TestResults);
        Assert.Equal(0, repeat.SessionResults);
        Assert.Equal(new int?[] { 5, 12 }, (await progress.GetAllTestResultsAsync()).Select(result => result.Score).Order());
        Assert.Equal(new[] { "first", "second" }, (await progress.GetRecentSessionResultsAsync()).Select(result => result.Note).Order());
    }

    [Fact]
    public async Task Import_SessionResults_KeepTheirDateAndDoNotCreateCompletionsNow()
    {
        AppBackupDTO backup = new()
        {
            SessionResults = [new SessionResultDTO { ItemKey = "breathing", CompletedAt = LongAgo, DurationSeconds = 60, PreIntensity = 7, PostIntensity = 3, Note = "better" }]
        };
        IUserProgressService progress = _target.GetRequiredService<IUserProgressService>();

        await _target.GetRequiredService<IBackupService>().ImportAsync(JsonSerializer.Serialize(backup, BackupJsonContext.Default.AppBackupDTO));

        SessionResultDTO restored = Assert.Single(await progress.GetRecentSessionResultsAsync());
        Assert.Equal(LongAgo, restored.CompletedAt);
        Assert.Equal(3, restored.PostIntensity);
        Assert.Equal("better", restored.Note);
        Assert.Equal(0, await progress.CountTechniqueCompletionsAsync());
        Assert.Null(await progress.GetLastTechniqueCompletionDateAsync());
        Assert.Equal(0, await progress.GetStreakDaysAsync());
    }

    [Fact]
    public async Task Import_UpdatesJournalBookmarkWithoutDuplicatingOrReplacingTheLocalPractice()
    {
        IBackupService service = _target.GetRequiredService<IBackupService>();
        IUserProgressService progress = _target.GetRequiredService<IUserProgressService>();
        SessionResultDTO result = new()
        {
            ItemKey = "ThoughtRecord",
            CompletedAt = LongAgo,
            PayloadJson = """{"Fields":{"0":"Conversation","3":"Ask what they meant"}}"""
        };
        AppBackupDTO backup = new() { SessionResults = [result] };
        string beforeSaving = JsonSerializer.Serialize(backup, BackupJsonContext.Default.AppBackupDTO);
        await service.ImportAsync(beforeSaving);
        SessionResultDTO local = Assert.Single(await progress.GetRecentSessionResultsAsync());
        await progress.UpdateSessionResultNoteAsync(local.SessionResultId, "A later reflection");

        result.SavedToJournal = true;
        result.FollowUpEvent = "They replied";
        result.FollowUpConclusion = "The reason was different";
        result.FollowUpUpdatedAt = DateTime.UtcNow.AddMinutes(-1);
        string withFollowUp = JsonSerializer.Serialize(backup, BackupJsonContext.Default.AppBackupDTO);
        BackupImportResult updated = await service.ImportAsync(withFollowUp);
        Assert.Equal(0, updated.SessionResults);
        Assert.Equal(1, updated.UpdatedThoughtRecords);
        Assert.Equal(0, updated.SkippedDuplicates);
        BackupImportResult duplicate = await service.ImportAsync(withFollowUp);
        Assert.Equal(0, duplicate.UpdatedThoughtRecords);
        Assert.Equal(1, duplicate.SkippedDuplicates);
        await service.ImportAsync(beforeSaving);

        SessionResultDTO saved = Assert.Single(await progress.GetJournalThoughtRecordsAsync(10, 0));
        Assert.Equal(local.SessionResultId, saved.SessionResultId);
        Assert.Equal(result.PayloadJson, saved.PayloadJson);
        Assert.Equal("They replied", saved.FollowUpEvent);
        Assert.Equal("The reason was different", saved.FollowUpConclusion);
        Assert.Equal("A later reflection", (await progress.GetSessionResultAsync(local.SessionResultId))!.Note);
        Assert.Single(await progress.GetRecentSessionResultsAsync());

        Assert.True(await progress.SaveThoughtRecordFollowUpAsync(local.SessionResultId, "A new update", null));
        await service.ImportAsync(withFollowUp);
        AppBackupDTO exported = JsonSerializer.Deserialize(await service.ExportAsync(), BackupJsonContext.Default.AppBackupDTO)!;
        SessionResultDTO exportedRecord = Assert.Single(exported.SessionResults);
        Assert.Equal("A new update", exportedRecord.FollowUpEvent);
        Assert.Null(exportedRecord.FollowUpConclusion);
    }

    [Fact]
    public async Task Import_PreservesJournalFollowUpWhenSeveralLocalPracticesCouldMatch()
    {
        IBackupService service = _target.GetRequiredService<IBackupService>();
        IUserProgressService progress = _target.GetRequiredService<IUserProgressService>();
        SessionResultDTO MakeResult(string note) => new()
        {
            ItemKey = "ThoughtRecord",
            CompletedAt = LongAgo,
            PayloadJson = """{"Fields":{"0":"Conversation","3":"Ask what they meant"}}""",
            Note = note
        };
        string Serialize(params SessionResultDTO[] results) =>
            JsonSerializer.Serialize(new AppBackupDTO { SessionResults = [.. results] }, BackupJsonContext.Default.AppBackupDTO);

        await service.ImportAsync(Serialize(MakeResult("First local edit"), MakeResult("Second local edit")));
        SessionResultDTO fromBackup = MakeResult("Earlier note");
        fromBackup.SavedToJournal = true;
        fromBackup.FollowUpEvent = "They replied";
        fromBackup.FollowUpUpdatedAt = LongAgo.AddDays(1);
        string snapshot = Serialize(fromBackup);

        await service.ImportAsync(snapshot);
        SessionResultDTO firstImport = Assert.Single(await progress.GetJournalThoughtRecordsAsync(10, 0));
        await progress.UpdateSessionResultPostIntensityAsync(firstImport.SessionResultId, 7);
        await service.ImportAsync(snapshot);

        SessionResultDTO saved = Assert.Single(await progress.GetJournalThoughtRecordsAsync(10, 0));
        Assert.Equal(firstImport.SessionResultId, saved.SessionResultId);
        Assert.Equal(7, (await progress.GetSessionResultAsync(saved.SessionResultId))!.PostIntensity);
        Assert.Equal("They replied", saved.FollowUpEvent);
        Assert.Equal(new[] { "Earlier note", "First local edit", "Second local edit" },
            (await progress.GetRecentSessionResultsAsync()).Select(result => result.Note).Order());

        IBackupService otherDevice = _source.GetRequiredService<IBackupService>();
        await otherDevice.ImportAsync(await service.ExportAsync());
        await otherDevice.ImportAsync(snapshot);

        IUserProgressService importedProgress = _source.GetRequiredService<IUserProgressService>();
        SessionResultDTO transferred = Assert.Single(await importedProgress.GetJournalThoughtRecordsAsync(10, 0));
        Assert.Equal(7, (await importedProgress.GetSessionResultAsync(transferred.SessionResultId))!.PostIntensity);
        Assert.Equal("They replied", transferred.FollowUpEvent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Import_TransfersJournalRecordsSavedOnDeviceOrUpgradedFromVersion22(bool upgrade)
    {
        IBackupService source = _source.GetRequiredService<IBackupService>();
        IUserProgressService progress = _source.GetRequiredService<IUserProgressService>();
        IBackupService target = _target.GetRequiredService<IBackupService>();
        SessionResultDTO MakeRecord(int rating) => new()
        {
            ItemKey = "ThoughtRecord",
            CompletedAt = LongAgo,
            PayloadJson = """{"Fields":{"0":"Conversation","3":"Ask what they meant"}}""",
            PostIntensity = rating
        };

        AppBackupDTO legacy = new() { SessionResults = [MakeRecord(1), MakeRecord(2)] };
        await source.ImportAsync(JsonSerializer.Serialize(legacy, BackupJsonContext.Default.AppBackupDTO));
        foreach (SessionResultDTO row in await progress.GetRecentSessionResultsAsync())
        {
            Assert.True(await progress.SaveThoughtRecordToJournalAsync(row.SessionResultId));
            Assert.True(await progress.SaveThoughtRecordFollowUpAsync(row.SessionResultId, $"Follow-up {row.PostIntensity}", null));
            await progress.UpdateSessionResultPostIntensityAsync(row.SessionResultId, 5);
        }

        if (upgrade)
        {
            await using (var connection = await _sourceFactory.CreateOpenConnectionAsync())
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = """
                    UPDATE SessionResults SET RestoreKey = NULL WHERE SavedToJournal = 1;
                    DELETE FROM SchemaVersion WHERE Version > 22;
                    """;
                await command.ExecuteNonQueryAsync();
            }

            await _source.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        }

        string snapshot = await source.ExportAsync();
        var rows = JsonSerializer.Deserialize(snapshot, BackupJsonContext.Default.AppBackupDTO)!.SessionResults;
        Assert.All(rows, row => Assert.Matches("^[0-9A-F]{64}$", row.RestoreKey ?? string.Empty));
        Assert.Equal(2, rows.Select(row => row.RestoreKey).Distinct().Count());
        Assert.Equal(2, (await target.ImportAsync(snapshot)).SessionResults);
        Assert.Equal(0, (await target.ImportAsync(snapshot)).SessionResults);

        var restored = await _target.GetRequiredService<IUserProgressService>().GetJournalThoughtRecordsAsync(10, 0);
        Assert.Equal(new[] { "Follow-up 1", "Follow-up 2" }, restored.Select(row => row.FollowUpEvent).Order());
    }

    [Fact]
    public async Task Import_DoesNotDuplicateTheSameLegacyJournalRecordAfterBothDevicesUpgrade()
    {
        foreach ((IServiceProvider provider, IDbConnectionFactory factory) in new[]
        {
            ((IServiceProvider)_source, (IDbConnectionFactory)_sourceFactory),
            ((IServiceProvider)_target, (IDbConnectionFactory)_targetFactory)
        })
        {
            await using (var connection = await factory.CreateOpenConnectionAsync())
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = """
                    INSERT INTO SessionResults (ItemKey, CompletedAt, DurationSeconds, SavedToJournal)
                    VALUES ('ThoughtRecord', '2020-01-02T03:04:05.0000000Z', 0, 1);
                    DELETE FROM SchemaVersion WHERE Version > 22;
                    """;
                await command.ExecuteNonQueryAsync();
            }

            await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        }

        string snapshot = await _source.GetRequiredService<IBackupService>().ExportAsync();
        BackupImportResult result = await _target.GetRequiredService<IBackupService>().ImportAsync(snapshot);

        Assert.Equal(0, result.SessionResults);
        Assert.Single(await _target.GetRequiredService<IUserProgressService>().GetJournalThoughtRecordsAsync(10, 0));
    }

    [Fact]
    public async Task Import_RollsBackTheWholeBackupIfAThoughtRecordKeyConflictsWithLocalData()
    {
        IBackupService target = _target.GetRequiredService<IBackupService>();
        var progress = _target.GetRequiredService<IUserProgressService>();
        string key = new('A', 64);
        SessionResultDTO MakeRecord(DateTime completedAt) => new()
        {
            ItemKey = "ThoughtRecord", CompletedAt = completedAt, SavedToJournal = true, RestoreKey = key
        };
        AppBackupDTO previous = new() { SessionResults = [MakeRecord(LongAgo)] };
        await target.ImportAsync(JsonSerializer.Serialize(previous, BackupJsonContext.Default.AppBackupDTO));

        AppBackupDTO conflict = new()
        {
            MoodEntries = [new MoodEntryDTO { MoodLevel = 3, RecordedAt = LongAgo }],
            SessionResults = [MakeRecord(LongAgo.AddDays(1))]
        };

        await Assert.ThrowsAsync<BackupFormatException>(() =>
            target.ImportAsync(JsonSerializer.Serialize(conflict, BackupJsonContext.Default.AppBackupDTO)));

        Assert.Empty(await progress.GetRecentMoodsAsync(10));
        Assert.Equal(LongAgo, Assert.Single(await progress.GetJournalThoughtRecordsAsync(10, 0)).CompletedAt);
    }

    [Fact]
    public async Task Import_RejectsConflictingThoughtRecordKeysBeforeWriting()
    {
        IBackupService target = _target.GetRequiredService<IBackupService>();
        AppBackupDTO backup = new()
        {
            MoodEntries = [new MoodEntryDTO { MoodLevel = 3, RecordedAt = LongAgo }],
            SessionResults =
            [
                new SessionResultDTO { ItemKey = "ThoughtRecord", CompletedAt = LongAgo, SavedToJournal = true, RestoreKey = new string('A', 64) },
                new SessionResultDTO { ItemKey = "ThoughtRecord", CompletedAt = LongAgo.AddDays(1), SavedToJournal = true, RestoreKey = new string('a', 64) }
            ]
        };
        string snapshot = JsonSerializer.Serialize(backup, BackupJsonContext.Default.AppBackupDTO);

        await Assert.ThrowsAsync<BackupFormatException>(() => target.ImportAsync(snapshot));

        var progress = _target.GetRequiredService<IUserProgressService>();
        Assert.Empty(await progress.GetRecentSessionResultsAsync());
        Assert.Empty(await progress.GetRecentMoodsAsync(10));
    }

    [Fact]
    public async Task Import_PreservesDistinctThoughtRecordsAfterTheirRatingsBecomeEqual()
    {
        IBackupService source = _source.GetRequiredService<IBackupService>();
        IUserProgressService sourceProgress = _source.GetRequiredService<IUserProgressService>();
        IBackupService target = _target.GetRequiredService<IBackupService>();
        IUserProgressService targetProgress = _target.GetRequiredService<IUserProgressService>();

        SessionResultDTO MakeRecord(char key, int rating, string followUp) => new()
        {
            ItemKey = "ThoughtRecord",
            CompletedAt = LongAgo,
            PayloadJson = """{"Fields":{"0":"Conversation","3":"Ask what they meant"}}""",
            PostIntensity = rating,
            SavedToJournal = true,
            FollowUpEvent = followUp,
            FollowUpUpdatedAt = LongAgo.AddDays(rating),
            RestoreKey = new string(key, 64)
        };

        AppBackupDTO initial = new()
        {
            SessionResults = [MakeRecord('A', 1, "First follow-up"), MakeRecord('B', 2, "Second follow-up")]
        };
        await source.ImportAsync(JsonSerializer.Serialize(initial, BackupJsonContext.Default.AppBackupDTO));
        foreach (SessionResultDTO row in await sourceProgress.GetJournalThoughtRecordsAsync(10, 0))
        {
            await sourceProgress.UpdateSessionResultPostIntensityAsync(row.SessionResultId, 5);
        }

        string snapshot = await source.ExportAsync();
        Assert.Equal(2, (await target.ImportAsync(snapshot)).SessionResults);
        Assert.Equal(0, (await target.ImportAsync(snapshot)).SessionResults);

        var restored = await targetProgress.GetJournalThoughtRecordsAsync(10, 0);
        Assert.Equal(new[] { "First follow-up", "Second follow-up" }, restored.Select(row => row.FollowUpEvent).Order());
        Assert.All(await targetProgress.GetRecentSessionResultsAsync(), row => Assert.Equal(5, row.PostIntensity));
    }

    [Fact]
    public async Task Import_AnOlderPracticeCopy_PreservesLocalEditsWithoutHidingAnotherResult()
    {
        AppBackupDTO backup = new()
        {
            SessionResults = [new SessionResultDTO { ItemKey = "breathing", CompletedAt = LongAgo, DurationSeconds = 60 }]
        };
        IBackupService service = _target.GetRequiredService<IBackupService>();
        IUserProgressService progress = _target.GetRequiredService<IUserProgressService>();
        string older = JsonSerializer.Serialize(backup, BackupJsonContext.Default.AppBackupDTO);
        await service.ImportAsync(older);
        SessionResultDTO saved = Assert.Single(await progress.GetRecentSessionResultsAsync());
        await progress.UpdateSessionResultNoteAsync(saved.SessionResultId, "local note");
        await progress.UpdateSessionResultPostIntensityAsync(saved.SessionResultId, 4);

        await service.ImportAsync(older);

        SessionResultDTO edited = Assert.Single(await progress.GetRecentSessionResultsAsync());
        Assert.Equal("local note", edited.Note);
        Assert.Equal(4, edited.PostIntensity);

        AppBackupDTO twoResults = new()
        {
            SessionResults =
            [
                backup.SessionResults[0],
                new SessionResultDTO { ItemKey = "breathing", CompletedAt = LongAgo, DurationSeconds = 60, Note = "another result" }
            ]
        };
        string twoResultsJson = JsonSerializer.Serialize(twoResults, BackupJsonContext.Default.AppBackupDTO);
        await service.ImportAsync(twoResultsJson);
        await service.ImportAsync(twoResultsJson);

        Assert.Equal(new[] { "another result", "local note" },
            (await progress.GetRecentSessionResultsAsync()).Select(result => result.Note).Order());
    }

    [Fact]
    public async Task Import_MatchesTheExistingPracticeBeforeAddingAnotherAtTheSameTimestamp()
    {
        SessionResultDTO existing = new() { ItemKey = "breathing", CompletedAt = LongAgo, Note = "existing" };
        SessionResultDTO other = new() { ItemKey = "breathing", CompletedAt = LongAgo, Note = "different" };
        IBackupService service = _target.GetRequiredService<IBackupService>();
        await service.ImportAsync(JsonSerializer.Serialize(new AppBackupDTO { SessionResults = [existing] },
            BackupJsonContext.Default.AppBackupDTO));

        await service.ImportAsync(JsonSerializer.Serialize(new AppBackupDTO { SessionResults = [other, existing] },
            BackupJsonContext.Default.AppBackupDTO));

        IUserProgressService progress = _target.GetRequiredService<IUserProgressService>();
        Assert.Equal(new[] { "different", "existing" },
            (await progress.GetRecentSessionResultsAsync()).Select(result => result.Note).Order());
    }

    [Fact]
    public async Task Import_WhenARowFails_RollsEverythingBack()
    {
        string json = """
            {
              "FormatVersion": 2,
              "MoodEntries": [ { "MoodLevel": 3, "RecordedAt": "2020-01-02T03:04:05Z" } ],
              "ChatSessions": [ {
                "Session": { "Title": "t", "CreatedAt": "2020-01-02T03:04:05Z", "UpdatedAt": "2020-01-02T03:04:05Z" },
                "Messages": [ { "Role": 0, "Text": null, "CreatedAt": "2020-01-02T03:04:05Z" } ]
              } ]
            }
            """;

        await Assert.ThrowsAnyAsync<Exception>(() => _target.GetRequiredService<IBackupService>().ImportAsync(json));

        Assert.Empty(await _target.GetRequiredService<IUserProgressService>().GetMoodsAsync());
        Assert.Empty(await _target.GetRequiredService<IChatRepository>().GetSessionsAsync());
    }

    [Fact]
    public async Task Import_WhenDocumentWriteFails_RollsBackRows()
    {
        await using var connection = await _targetFactory.CreateOpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "CREATE TRIGGER FailSafetyPlan BEFORE INSERT ON AppMetadata WHEN NEW.Key = 'SafetyPlan' BEGIN SELECT RAISE(ABORT, 'injected failure'); END;";
        await command.ExecuteNonQueryAsync();
        AppBackupDTO backup = new()
        {
            MoodEntries = [new MoodEntryDTO { MoodLevel = 3, RecordedAt = LongAgo }],
            SafetyPlan = new SafetyPlanDTO { WarningSigns = ["warning"] }
        };
        await Assert.ThrowsAnyAsync<Exception>(() => _target.GetRequiredService<IBackupService>().ImportAsync(
            JsonSerializer.Serialize(backup, BackupJsonContext.Default.AppBackupDTO)));
        Assert.Empty(await _target.GetRequiredService<IUserProgressService>().GetMoodsAsync());
    }

    [Fact]
    public async Task Import_ContinuedChat_MergesMessagesAndKeepsNewestState()
    {
        IBackupService target = _target.GetRequiredService<IBackupService>();
        string Snapshot(int count) => JsonSerializer.Serialize(new AppBackupDTO
        {
            ChatSessions = [new BackupChatSessionDTO
            {
                Session = new BackupChatSessionInfoDTO { Title = "chat", CreatedAt = LongAgo, UpdatedAt = LongAgo.AddMinutes(count), StateJson = count.ToString() },
                Messages = Enumerable.Range(1, count).Select(i => new ChatMessageDTO
                { Id = i, Role = ChatRole.User, Text = "repeated message", CreatedAt = LongAgo }).ToList()
            }]
        }, BackupJsonContext.Default.AppBackupDTO);
        await target.ImportAsync(Snapshot(1));
        await target.ImportAsync(Snapshot(2));
        await target.ImportAsync(Snapshot(2));
        await target.ImportAsync(Snapshot(1));
        IChatRepository chat = _target.GetRequiredService<IChatRepository>();
        ChatSessionDTO session = Assert.Single(await chat.GetSessionsAsync());
        Assert.Equal("2", session.StateJson);
        Assert.Equal(2, (await chat.GetMessagesAsync(session.Id)).Count);
    }

    [Fact]
    public async Task Import_DivergedChat_KeepsHistoryPreviewAndPagingInChronologicalOrder()
    {
        IChatRepository source = _source.GetRequiredService<IChatRepository>();
        IChatRepository target = _target.GetRequiredService<IChatRepository>();
        IBackupService exporter = _source.GetRequiredService<IBackupService>();
        IBackupService importer = _target.GetRequiredService<IBackupService>();
        long sourceId = await source.CreateSessionAsync("chat", LongAgo);
        await source.AddMessageAsync(new ChatMessageDTO { SessionId = sourceId, Role = ChatRole.User, Text = "shared", CreatedAt = LongAgo });
        await importer.ImportAsync(await exporter.ExportAsync());
        long targetId = Assert.Single(await target.GetSessionsAsync()).Id;
        await target.AddMessageAsync(new ChatMessageDTO { SessionId = targetId, Role = ChatRole.User, Text = "latest turn", CreatedAt = LongAgo.AddMinutes(2) });
        await target.AddMessageAsync(new ChatMessageDTO { SessionId = targetId, Role = ChatRole.Companion, Text = "latest reply", CreatedAt = LongAgo.AddMinutes(2) });
        await source.AddMessageAsync(new ChatMessageDTO { SessionId = sourceId, Role = ChatRole.User, Text = "imported earlier", CreatedAt = LongAgo.AddMinutes(1) });

        await importer.ImportAsync(await exporter.ExportAsync());

        Assert.Equal("latest reply", Assert.Single(await target.GetSessionsAsync()).Preview);
        Assert.Equal(["shared", "imported earlier", "latest turn", "latest reply"], (await target.GetMessagesAsync(targetId)).Select(message => message.Text));
        ChatMessagePage newest = await target.GetMessagesPageAsync(targetId, null, 1);
        ChatMessageDTO last = Assert.Single(newest.Messages);
        Assert.Equal("latest reply", last.Text);
        Assert.True(newest.HasOlderMessages);
        ChatMessagePage older = await target.GetMessagesPageAsync(targetId, last.Id, 3);
        Assert.Equal(["shared", "imported earlier", "latest turn"], older.Messages.Select(message => message.Text));
        Assert.False(older.HasOlderMessages);
    }

    [Fact]
    public async Task Export_PracticeRecordedBeforeClockCorrection_IncludesCompletionAndResult()
    {
        DateTime future = DateTime.UtcNow.AddDays(1);
        IBackupService service = _target.GetRequiredService<IBackupService>();
        await service.ImportAsync(JsonSerializer.Serialize(new AppBackupDTO
        {
            Completions = [new CompletionDTO { CompletionKind = "technique", ItemKey = "breathing", CompletedAt = future }],
            SessionResults = [new SessionResultDTO { ItemKey = "breathing", CompletedAt = future }]
        }, BackupJsonContext.Default.AppBackupDTO));

        AppBackupDTO copy = JsonSerializer.Deserialize(await service.ExportAsync(), BackupJsonContext.Default.AppBackupDTO)!;
        Assert.Equal(future, Assert.Single(copy.Completions).CompletedAt);
        Assert.Equal(future, Assert.Single(copy.SessionResults).CompletedAt);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Import_DivergedChat_MergesManualTitleAndLatestDialogueIndependently(bool manualTitleFirst)
    {
        IBackupService service = _target.GetRequiredService<IBackupService>();
        string Copy(string title, int minutes, bool manual, int turns) => JsonSerializer.Serialize(new AppBackupDTO
        {
            ChatSessions = [new BackupChatSessionDTO
            {
                Session = new BackupChatSessionInfoDTO
                {
                    Title = title,
                    CreatedAt = LongAgo,
                    UpdatedAt = LongAgo.AddMinutes(minutes),
                    BackupKey = "same-chat",
                    StateJson = new CompanionState { HasManualTitle = manual, Turns = turns }.Serialize()
                }
            }]
        }, BackupJsonContext.Default.AppBackupDTO);
        string named = Copy("Personal name", 1, true, 1);
        string continued = Copy("Automatic title", 3, false, 3);
        await service.ImportAsync(manualTitleFirst ? named : continued);
        await service.ImportAsync(manualTitleFirst ? continued : named);
        await service.ImportAsync(Copy("Edited personal name", 2, true, 2));
        await service.ImportAsync(named);

        ChatSessionDTO session = Assert.Single(await _target.GetRequiredService<IChatRepository>().GetSessionsAsync());
        CompanionState state = CompanionState.Deserialize(session.StateJson);
        Assert.Equal("Edited personal name", session.Title);
        Assert.True(state.HasManualTitle);
        Assert.Equal(3, state.Turns);
    }

    [Fact]
    public async Task Import_LateRenameAndDamagedTitleDate_DoNotReplaceNewerDialogue()
    {
        IBackupService service = _target.GetRequiredService<IBackupService>();
        string Copy(string title, int minutes, string state) => JsonSerializer.Serialize(new AppBackupDTO
        {
            ChatSessions = [new BackupChatSessionDTO
            {
                Session = new BackupChatSessionInfoDTO
                {
                    Title = title, BackupKey = "shared-chat", CreatedAt = LongAgo,
                    UpdatedAt = LongAgo.AddMinutes(minutes), StateJson = state
                }
            }]
        }, BackupJsonContext.Default.AppBackupDTO);
        await service.ImportAsync(Copy("automatic title", 10, """{"turns":12}"""));
        await service.ImportAsync(Copy("manual title", 11,
            $$"""{"turns":2,"manualTitle":true,"manualTitleChangedAt":{},"dialogueChangedAt":"{{LongAgo:O}}"}"""));
        await service.ImportAsync(Copy("corrected title", 12,
            $$"""{"turns":2,"manualTitle":true,"manualTitleChangedAt":"{{LongAgo.AddMinutes(12):O}}","dialogueChangedAt":"{{LongAgo:O}}"}"""));

        ChatSessionDTO chat = Assert.Single(await _target.GetRequiredService<IChatRepository>().GetSessionsAsync());
        Assert.Equal("corrected title", chat.Title);
        Assert.Equal(12, CompanionState.Deserialize(chat.StateJson).Turns);
    }

    [Fact]
    public async Task Import_FutureMessageDoesNotDateNewTurnsInTheFutureOrDuplicateOnRestore()
    {
        DateTime future = DateTime.UtcNow.AddYears(10);
        string copy = JsonSerializer.Serialize(new AppBackupDTO
        {
            ChatSessions = [new BackupChatSessionDTO
            {
                Session = new BackupChatSessionInfoDTO
                {
                    Title = "chat", BackupKey = "clock-error", CreatedAt = LongAgo, UpdatedAt = future,
                    StateJson = """{"turns":1}"""
                },
                Messages = [new ChatMessageDTO { Id = 1, Text = "before clock correction", CreatedAt = future }]
            }]
        }, BackupJsonContext.Default.AppBackupDTO);
        IBackupService service = _target.GetRequiredService<IBackupService>();
        IChatService chat = _target.GetRequiredService<IChatService>();
        await service.ImportAsync(copy);
        long id = Assert.Single(await chat.GetChatsAsync()).Id;
        await chat.SendTextAsync(id, "Обычное сообщение");
        await service.ImportAsync(copy);

        IReadOnlyList<ChatMessageDTO> messages = await chat.GetMessagesAsync(id);
        Assert.Single(messages, message => message.Text == "before clock correction");
        Assert.All(messages, message => Assert.True(message.CreatedAt <= DateTime.UtcNow));
        Assert.NotEqual("before clock correction", messages[^1].Text);
    }

    [Fact]
    public async Task Import_ChronologicallyLastReplyFromAnotherBranchDoesNotOfferItsQuickReplies()
    {
        IChatService chat = _source.GetRequiredService<IChatService>();
        ChatTurnResult opening = await chat.StartTopicChatAsync("trauma");
        ChatMessageDTO prompt = opening.NewMessages[^1];
        IBackupService importer = _target.GetRequiredService<IBackupService>();
        IChatService restored = _target.GetRequiredService<IChatService>();
        await importer.ImportAsync(await _source.GetRequiredService<IBackupService>().ExportAsync());
        long id = Assert.Single(await restored.GetChatsAsync()).Id;
        CompanionState initial = CompanionState.Deserialize((await restored.GetChatAsync(id))?.StateJson);
        Assert.True(initial.CanUseQuickReplies((await restored.GetMessagesAsync(id))[^1]));

        string branch = JsonSerializer.Serialize(new AppBackupDTO
        {
            ChatSessions = [new BackupChatSessionDTO
            {
                Session = new BackupChatSessionInfoDTO
                {
                    Title = "Other branch", BackupKey = opening.Session.BackupKey,
                    CreatedAt = opening.Session.CreatedAt, UpdatedAt = opening.Session.UpdatedAt.AddMinutes(-1),
                    StateJson = """{"turns":1}"""
                },
                Messages = [new ChatMessageDTO
                {
                    Id = 1, Role = ChatRole.Companion, Text = "Rate your tension",
                    CreatedAt = prompt.CreatedAt.AddMinutes(1),
                    QuickReplies = [new ChatQuickReply(ChatQuickReplyKinds.Rating, "7", "7")]
                }]
            }]
        }, BackupJsonContext.Default.AppBackupDTO);
        await importer.ImportAsync(branch);

        ChatMessageDTO last = (await restored.GetMessagesAsync(id))[^1];
        Assert.Equal("Rate your tension", last.Text);
        Assert.False(CompanionState.Deserialize((await restored.GetChatAsync(id))?.StateJson).CanUseQuickReplies(last));
    }

    [Fact]
    public async Task Import_ChatRenameWithoutNewMessages_UpdatesTitleAndManualFlag()
    {
        IChatRepository source = _source.GetRequiredService<IChatRepository>();
        IBackupService exporter = _source.GetRequiredService<IBackupService>();
        IBackupService importer = _target.GetRequiredService<IBackupService>();
        long sourceId = await source.CreateSessionAsync("old title", LongAgo);
        string oldBackup = await exporter.ExportAsync();
        await importer.ImportAsync(oldBackup);

        await _source.GetRequiredService<IChatService>().RenameAsync(sourceId, "new title");
        await importer.ImportAsync(await exporter.ExportAsync());
        await importer.ImportAsync(oldBackup);

        ChatSessionDTO session = Assert.Single(await _target.GetRequiredService<IChatRepository>().GetSessionsAsync());
        Assert.Equal("new title", session.Title);
        Assert.True(CompanionState.Deserialize(session.StateJson).HasManualTitle);
    }

    [Fact]
    public async Task Import_ChatDiscardsUndefinedFeelingsAndOutOfRangeTension()
    {
        AppBackupDTO backup = new()
        {
            ChatSessions = [new BackupChatSessionDTO
            {
                Session = new BackupChatSessionInfoDTO
                {
                    Title = "chat",
                    CreatedAt = LongAgo,
                    UpdatedAt = LongAgo,
                    Emotion = "999",
                    Theme = "999",
                    FirstIntensity = 99,
                    LastIntensity = -1
                },
                Messages = [new ChatMessageDTO { Role = ChatRole.User, Text = "привет", CreatedAt = LongAgo }]
            }]
        };

        await _target.GetRequiredService<IBackupService>().ImportAsync(
            JsonSerializer.Serialize(backup, BackupJsonContext.Default.AppBackupDTO));

        ChatSessionDTO session = Assert.Single(await _target.GetRequiredService<IChatRepository>().GetSessionsAsync());
        Assert.Null(session.Emotion);
        Assert.Null(session.Theme);
        Assert.Null(session.FirstIntensity);
        Assert.Null(session.LastIntensity);
    }

    [Theory]
    [InlineData("\"MoodEntries\": null")]
    [InlineData("\"ChatSessions\": [null]")]
    [InlineData("\"ChatSessions\": [{\"Session\":null}]")]
    [InlineData("\"ChatSessions\": [{\"Session\":{\"Title\":null,\"CreatedAt\":\"2020-01-02T03:04:05Z\"}}]")]
    [InlineData("\"ChatSessions\": [{\"Session\":{\"Title\":\"chat\",\"CreatedAt\":\"2020-01-02T03:04:05Z\"},\"Messages\":[{\"Role\":0,\"Text\":null,\"CreatedAt\":\"2020-01-02T03:04:05Z\"}]}]")]
    [InlineData("\"TestResults\": [{\"TestId\":\"phq9\",\"Summary\":null,\"CompletedAt\":\"2020-01-02T03:04:05Z\"}]")]
    [InlineData("\"Completions\": [{\"CompletionKind\":\"technique\",\"ItemKey\":\"Breathing\",\"ModuleName\":null,\"PageName\":\"p\",\"CompletedAt\":\"2020-01-02T03:04:05Z\"}]")]
    [InlineData("\"Techniques\": [{\"Number\":\"1\",\"Date\":\"d\",\"Header\":\"h\",\"Description\":null,\"Subject\":\"s\",\"Author\":\"a\",\"Algorithm\":\"algo\"}]")]
    [InlineData("\"SafetyPlan\": {\"WarningSigns\":[\"warning\"],\"Contacts\":[null]}")]
    [InlineData("\"SafetyPlan\": {\"Contacts\":[{\"Name\":null,\"Phone\":null}]}")]
    public async Task Import_NullRequiredData_IsRejectedBeforeAnyWrites(string property)
    {
        await _target.GetRequiredService<IUserProgressService>().RecordMoodAsync(4, "existing", LongAgo);
        string json = "{\"FormatVersion\":2," + property + "}";

        await Assert.ThrowsAsync<BackupFormatException>(() => _target.GetRequiredService<IBackupService>().ImportAsync(json));

        Assert.Equal("existing", Assert.Single(await _target.GetRequiredService<IUserProgressService>().GetMoodsAsync()).Note);
        Assert.Null(await _target.GetRequiredService<IClinicalCareRepository>().GetSafetyPlanAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("{\"MoodEntries\":[{\"MoodLevel\":3,\"RecordedAt\":\"2020-01-02T03:04:05Z\"}]}")]
    [InlineData("{\"FormatVersion\": 99}")]
    [InlineData("{\"FormatVersion\": 0}")]
    public async Task Import_UnreadableOrUnsupportedFile_ThrowsBackupFormatException(string json)
    {
        await Assert.ThrowsAsync<BackupFormatException>(() => _target.GetRequiredService<IBackupService>().ImportAsync(json));
    }

    [Fact]
    public async Task Import_OlderRiskAssessment_NeverReplacesANewerOne()
    {
        IClinicalCareRepository clinical = _target.GetRequiredService<IClinicalCareRepository>();
        await clinical.SaveRiskAssessmentAsync(new RiskAssessmentDTO { AssessedAt = DateTime.UtcNow, Source = "manual", RiskLevel = PsychologyApp.Domain.ClinicalCare.RiskLevel.Green });
        AppBackupDTO backup = new()
        {
            LatestRiskAssessment = new RiskAssessmentDTO { AssessedAt = LongAgo, Source = "manual", RiskLevel = PsychologyApp.Domain.ClinicalCare.RiskLevel.Red }
        };

        await _target.GetRequiredService<IBackupService>().ImportAsync(JsonSerializer.Serialize(backup, BackupJsonContext.Default.AppBackupDTO));

        RiskAssessmentDTO? latest = await clinical.GetLatestRiskAssessmentAsync();
        Assert.Equal(PsychologyApp.Domain.ClinicalCare.RiskLevel.Green, latest?.RiskLevel);
    }

    [Fact]
    public async Task Import_FavoriteQuotesAppearImmediatelyAndKeepLocalQuoteDetails()
    {
        const string localText = "  Local quote\nwith a second line  ";
        const string archivedText = "Quote from a previous catalogue";
        IQuotService quotes = _target.GetRequiredService<IQuotService>();
        await quotes.AddSingleAsync(new QuotDTO
        {
            Text = localText,
            Title = "Local author",
            Theme = "wisdom",
            IsReaded = true
        });
        QuotDTO local = Assert.Single(await quotes.GetAllAsync(10));
        const string backup = """
            {"FormatVersion":2,"FavoriteQuoteTexts":["  Local quote\nwith a second line  ","Quote from a previous catalogue"]}
            """;

        IBackupService service = _target.GetRequiredService<IBackupService>();
        await service.ImportAsync(backup);
        await service.ImportAsync(backup);

        QuotDTO[] favorites = (await quotes.GetFavouritesAsync(10)).ToArray();
        Assert.Equal(2, favorites.Length);
        QuotDTO restoredLocal = Assert.Single(favorites, quote => quote.Text == localText);
        Assert.Equal(local.QuotId, restoredLocal.QuotId);
        Assert.Equal("Local author", restoredLocal.Title);
        Assert.Equal("wisdom", restoredLocal.Theme);
        Assert.True(restoredLocal.IsReaded);
        Assert.True(Assert.Single(favorites, quote => quote.Text == archivedText).IsReaded);
        Assert.Empty(await quotes.GetUnreadAsync(10));

        AppBackupDTO? exported = JsonSerializer.Deserialize(await service.ExportAsync(), BackupJsonContext.Default.AppBackupDTO);
        Assert.NotNull(exported);
        Assert.Equal(new[] { localText, archivedText }, exported.FavoriteQuoteTexts);
    }

    [Fact]
    public async Task Import_MergesReadingAndKeepsLocalAttemptsForConflictingCourses()
    {
        string[] articles = ArticleContent.All("en").Select(article => article.Id).Take(2).ToArray();
        string[] courses = ArticleContent.Courses("en").Take(2).Select(course => course.Id).ToArray();
        IReadingRepository reading = _target.GetRequiredService<IReadingRepository>();
        IExposureRepository exposure = _target.GetRequiredService<IExposureRepository>();
        await reading.SaveAsync(new ReadingState
        {
            LastArticleId = articles[0],
            Read = [articles[0]],
            Courses = [new CourseProgress(courses[0], LongAgo, [new CourseDayRecord(1, LongAgo, "Local reflection")])]
        });
        await exposure.SaveAsync(new ExposurePlan { Steps = [new ExposureStep("local", "Local step", 30)] });

        AppBackupDTO copy = new()
        {
            Reading = new ReadingState
            {
                Read = [articles[1]],
                Saved = [articles[1]],
                Courses =
                [
                    new CourseProgress(courses[0], LongAgo, [new CourseDayRecord(1, LongAgo, "Another attempt")]),
                    new CourseProgress(courses[1], LongAgo, [new CourseDayRecord(1, LongAgo, "Restored reflection")])
                ]
            },
            ExposurePlan = new ExposurePlan { Steps = [new ExposureStep("imported", "Imported step", 40)] }
        };
        string json = JsonSerializer.Serialize(copy, BackupJsonContext.Default.AppBackupDTO);
        BackupImportResult result = await _target.GetRequiredService<IBackupService>().ImportAsync(json);

        Assert.True(result.ExposurePlanKeptLocal);
        Assert.True(result.ReadingKeptLocal);
        Assert.Equal("local", Assert.Single(Assert.IsType<ExposurePlan>(await exposure.GetAsync()).Steps).Id);
        ReadingState restored = Assert.IsType<ReadingState>(await reading.GetAsync());
        Assert.Equal(articles, restored.Read);
        Assert.Equal(articles[1], Assert.Single(restored.Saved));
        Assert.Equal(articles[0], restored.LastArticleId);
        Assert.Equal("Local reflection", Assert.Single(restored.Course(courses[0])!.Days).Reflection);
        Assert.Equal("Restored reflection", Assert.Single(restored.Course(courses[1])!.Days).Reflection);
    }

    [Fact]
    public async Task Import_ExtendsTheSameCourseAttemptAndNeverRewindsIt()
    {
        string courseId = ArticleContent.Courses("en")[0].Id;
        IReadingRepository reading = _target.GetRequiredService<IReadingRepository>();
        IBackupService backup = _target.GetRequiredService<IBackupService>();
        CourseDayRecord first = new(1, LongAgo, "First reflection");
        CourseDayRecord second = new(2, LongAgo.AddDays(1), "Second reflection");
        CourseProgress earlier = new(courseId, LongAgo, [first]);
        CourseProgress later = new(courseId, LongAgo, [first, second]);
        await reading.SaveAsync(new ReadingState { Courses = [earlier] });

        Assert.False((await backup.ImportAsync(WithCourse(later))).ReadingKeptLocal);
        Assert.False((await backup.ImportAsync(WithCourse(earlier))).ReadingKeptLocal);

        ReadingState restored = Assert.IsType<ReadingState>(await reading.GetAsync());
        Assert.Equal(new[] { first, second }, restored.Course(courseId)!.Days);

        static string WithCourse(CourseProgress course) =>
            JsonSerializer.Serialize(new AppBackupDTO { Reading = new ReadingState { Courses = [course] } },
                BackupJsonContext.Default.AppBackupDTO);
    }

    public async Task DisposeAsync()
    {
        await _sourceFactory.DisposeAsync();
        await _targetFactory.DisposeAsync();
        await _source.DisposeAsync();
        await _target.DisposeAsync();
    }
}
