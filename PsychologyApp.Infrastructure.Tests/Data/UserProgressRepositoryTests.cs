using Dapper;
using Microsoft.Data.Sqlite;
using PsychologyApp.Application.Models;
using PsychologyApp.Infrastructure.Data.Context;
using PsychologyApp.Infrastructure.Data.Repositories.UserProgress;
using PsychologyApp.Testing.Data;
using Xunit;

namespace PsychologyApp.Infrastructure.Tests.Data;

public sealed class UserProgressRepositoryTests : IAsyncLifetime
{
    private readonly SharedMemoryConnectionFactory _connectionFactory = new();
    private readonly UserProgressRepository _repository;

    public UserProgressRepositoryTests()
    {
        _repository = new UserProgressRepository(_connectionFactory, RepositoryTestContext.Settings);
    }

    [Fact]
    public async Task EmptyLegacyListDraftsAreNotOfferedForResume()
    {
        await _repository.SaveSessionDraftAsync("Paper", """{"Items":[]}""");
        await _repository.SaveSessionDraftAsync("Copied", """{"items":[]}""");
        await _repository.SaveSessionDraftAsync("Polarity", """{"Items":[{"Positive":"Example","Negative":"Example"}]}""");
        await _repository.SaveSessionDraftAsync("Spin", """{"Fields":{"0":"Example"}}""");

        Assert.Null(await _repository.GetSessionDraftAsync("Paper"));
        Assert.Null(await _repository.GetSessionDraftAsync("Copied"));
        IReadOnlySet<string> keys = await _repository.GetSessionDraftKeysAsync(["Paper", "Copied", "Polarity", "Spin"]);
        Assert.True(keys.SetEquals(["Polarity", "Spin"]));
    }

    [Fact]
    public async Task SaveTestResultAsync_GetLatestTestResultAsync_ReturnsMostRecent()
    {
        await _repository.SaveTestResultAsync(new TestResultDTO
        {
            TestId = "beck",
            Score = 5,
            Summary = "low",
            CompletedAt = DateTime.UtcNow.AddDays(-1)
        });

        await _repository.SaveTestResultAsync(new TestResultDTO
        {
            TestId = "beck",
            Score = 12,
            Summary = "high",
            CompletedAt = DateTime.UtcNow
        });

        TestResultDTO? latest = await _repository.GetLatestTestResultAsync("beck");

        Assert.NotNull(latest);
        Assert.Equal(12, latest!.Score);
        Assert.Equal("high", latest.Summary);
    }

    [Fact]
    public async Task LatestScoredResult_FindsCourseBaselineOutsideRecentHistory()
    {
        DateTime started = DateTime.UtcNow.AddDays(-2);
        await _repository.SaveTestResultAsync(new TestResultDTO { TestId = "gad7", Score = 18, Summary = "before", CompletedAt = started });
        for (int index = 0; index < 51; index++)
        {
            await _repository.SaveTestResultAsync(new TestResultDTO { TestId = "gad7", Score = 9, Summary = "after", CompletedAt = started.AddMinutes(index + 1) });
        }

        await _repository.SaveTestResultAsync(new TestResultDTO { TestId = "gad7", Summary = "skipped", CompletedAt = started.AddDays(1) });
        await _repository.SaveTestResultAsync(new TestResultDTO { TestId = "phq9", Score = 5, Summary = "other", CompletedAt = started });

        Assert.Equal(18, (await _repository.GetLatestScoredTestResultAsync("gad7", started))?.Score);
        Assert.Equal(9, (await _repository.GetLatestScoredTestResultAsync("gad7"))?.Score);
    }

    [Fact]
    public async Task GetTestResultHistoryAsync_ReturnsNewestFirst()
    {
        await _repository.SaveTestResultAsync(new TestResultDTO { TestId = "beck", Score = 1, Summary = "a", CompletedAt = DateTime.UtcNow.AddHours(-2) });
        await _repository.SaveTestResultAsync(new TestResultDTO { TestId = "beck", Score = 2, Summary = "b", CompletedAt = DateTime.UtcNow.AddHours(-1) });
        await _repository.SaveTestResultAsync(new TestResultDTO { TestId = "beck", Score = 3, Summary = "c", CompletedAt = DateTime.UtcNow });

        IReadOnlyList<TestResultDTO> history = await _repository.GetTestResultHistoryAsync("beck", 2);

        Assert.Equal(2, history.Count);
        Assert.Equal(3, history[0].Score);
        Assert.Equal(2, history[1].Score);
    }

    [Fact]
    public async Task GetTestResultHistoryAsync_ReturnsOnlyRequestedWindow_For50KRows()
    {
        await using System.Data.Common.DbConnection connection = await _connectionFactory.CreateOpenConnectionAsync();
        await using System.Data.Common.DbTransaction transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(
            """
            WITH RECURSIVE sequence(value) AS (
                SELECT 1
                UNION ALL
                SELECT value + 1 FROM sequence WHERE value < 50000
            )
            INSERT INTO TestResults (TestId, Score, Summary, CompletedAt)
            SELECT 'scale-test', value, 'summary', '2026-11-03T00:00:00.0000000Z'
            FROM sequence;
            """,
            transaction: transaction);
        await transaction.CommitAsync();

        IReadOnlyList<TestResultDTO> page = await _repository.GetTestResultHistoryAsync("scale-test", 50);

        Assert.Equal(50, page.Count);
        Assert.Equal(50000, page[0].Score);
        Assert.Equal(49951, page[^1].Score);
    }

    [Fact]
    public async Task SaveTestResultAsync_PreservesPreviousData_WhenDatabaseRunsOutOfPages()
    {
        await _repository.SaveTestResultAsync(new TestResultDTO
        {
            TestId = "disk-full",
            Score = 7,
            Summary = "last valid result",
            CompletedAt = DateTime.UtcNow
        });

        await using System.Data.Common.DbConnection connection = await _connectionFactory.CreateOpenConnectionAsync();
        long currentPageCount = await connection.ExecuteScalarAsync<long>("PRAGMA page_count;");
        long maxPageCount = currentPageCount + 1;
        long configuredPageLimit = await connection.ExecuteScalarAsync<long>($"PRAGMA max_page_count = {maxPageCount};");
        Assert.Equal(maxPageCount, configuredPageLimit);

        await Assert.ThrowsAsync<SqliteException>(() => _repository.SaveTestResultAsync(new TestResultDTO
        {
            TestId = "disk-full",
            Score = 99,
            Summary = new string('x', 2_000_000),
            CompletedAt = DateTime.UtcNow
        }));

        TestResultDTO? latest = await _repository.GetLatestTestResultAsync("disk-full");
        Assert.NotNull(latest);
        Assert.Equal(7, latest!.Score);
        Assert.Equal("last valid result", latest.Summary);
    }

    [Fact]
    public async Task CountTestResultsAsync_CountsAllRows()
    {
        await _repository.SaveTestResultAsync(new TestResultDTO { TestId = "a", Score = 1, Summary = "s", CompletedAt = DateTime.UtcNow });
        await _repository.SaveTestResultAsync(new TestResultDTO { TestId = "b", Score = 2, Summary = "s", CompletedAt = DateTime.UtcNow });

        long count = await _repository.CountTestResultsAsync();

        Assert.Equal(2, count);
    }

    [Fact]
    public async Task RecordCompletionAsync_CountTechniqueCompletionsAsync_TracksTechniques()
    {
        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "Spin",
            ModuleName = "Practice",
            PageName = "Spin",
            CompletedAt = DateTime.UtcNow,
            DurationSeconds = 30
        });

        long count = await _repository.CountTechniqueCompletionsAsync();

        Assert.Equal(1, count);
    }

    [Fact]
    public async Task GetLastTechniqueCompletionDateAsync_ReturnsLatestTechniqueCompletion()
    {
        DateTime older = DateTime.UtcNow.AddDays(-2);
        DateTime newer = DateTime.UtcNow.AddDays(-1);

        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "mood",
            ItemKey = "mood",
            ModuleName = "Practice",
            PageName = "Mood",
            CompletedAt = older,
            DurationSeconds = 0
        });

        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "Paper",
            ModuleName = "Practice",
            PageName = "Paper",
            CompletedAt = newer,
            DurationSeconds = 10
        });

        DateTime? last = await _repository.GetLastTechniqueCompletionDateAsync();

        Assert.NotNull(last);
        Assert.True(Math.Abs((newer - last!.Value).TotalSeconds) < 1);
    }

    [Fact]
    public async Task GetCompletionDatesAsync_ReturnsDistinctDaysDescending()
    {
        // Local noon of two consecutive days, stored as UTC: whatever the machine's time zone, they are two different local days.
        DateTime day1 = DateTime.Today.AddDays(-2).AddHours(12).ToUniversalTime();
        DateTime day2 = day1.AddDays(-1);

        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "a",
            ModuleName = "Practice",
            PageName = "A",
            CompletedAt = day1,
            DurationSeconds = 0
        });

        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "b",
            ModuleName = "Practice",
            PageName = "B",
            CompletedAt = day1.AddHours(1),
            DurationSeconds = 0
        });

        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "c",
            ModuleName = "Practice",
            PageName = "C",
            CompletedAt = day2,
            DurationSeconds = 0
        });

        IReadOnlyList<DateOnly> dates = await _repository.GetCompletionDatesAsync();

        Assert.Equal(2, dates.Count);
        Assert.Equal(DateOnly.FromDateTime(day1.ToLocalTime()), dates[0]);
        Assert.Equal(DateOnly.FromDateTime(day2.ToLocalTime()), dates[1]);
    }

    [Fact]
    public async Task GetLastCompletionForItemAsync_ReturnsLatestForItemKey()
    {
        DateTime older = DateTime.UtcNow.AddDays(-3);
        DateTime newer = DateTime.UtcNow.AddDays(-1);

        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "Spin",
            ModuleName = "Practice",
            PageName = "Spin",
            CompletedAt = older,
            DurationSeconds = 0
        });

        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "Spin",
            ModuleName = "Practice",
            PageName = "Spin",
            CompletedAt = newer,
            DurationSeconds = 0
        });

        DateTime? last = await _repository.GetLastCompletionForItemAsync("Spin");

        Assert.NotNull(last);
        Assert.True(Math.Abs((newer - last!.Value).TotalSeconds) < 1);
    }

    [Fact]
    public async Task GetLastPracticeDatesAsync_ReturnsLatestDatePerItemKey()
    {
        DateTime spinOlder = DateTime.UtcNow.AddDays(-5);
        DateTime spinNewer = DateTime.UtcNow.AddDays(-2);
        DateTime paperDate = DateTime.UtcNow.AddDays(-1);

        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "Spin",
            ModuleName = "Practice",
            PageName = "Spin",
            CompletedAt = spinOlder,
            DurationSeconds = 0
        });

        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "Spin",
            ModuleName = "Practice",
            PageName = "Spin",
            CompletedAt = spinNewer,
            DurationSeconds = 0
        });

        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "Paper",
            ModuleName = "Practice",
            PageName = "Paper",
            CompletedAt = paperDate,
            DurationSeconds = 0
        });

        IReadOnlyDictionary<string, DateTime> dates = await _repository.GetLastPracticeDatesAsync(["Spin", "Paper", "Missing"]);

        Assert.Equal(2, dates.Count);
        Assert.True(Math.Abs((spinNewer - dates["Spin"]).TotalSeconds) < 1);
        Assert.True(Math.Abs((paperDate - dates["Paper"]).TotalSeconds) < 1);
        Assert.False(dates.ContainsKey("Missing"));
    }

    [Fact]
    public async Task GetSessionDraftKeysAsync_ReturnsKeysWithDrafts()
    {
        await _repository.SaveSessionDraftAsync("Paper", "draft-paper");
        await _repository.SaveSessionDraftAsync("Spin", "draft-spin");

        IReadOnlySet<string> keys = await _repository.GetSessionDraftKeysAsync(["Paper", "Spin", "Check"]);

        Assert.Equal(2, keys.Count);
        Assert.Contains("Paper", keys);
        Assert.Contains("Spin", keys);
        Assert.DoesNotContain("Check", keys);
    }

    [Fact]
    public async Task SessionDraft_SaveGetDelete_Works()
    {
        const string key = "Paper";
        const string payload = """{"fields":{"0":"draft"}}""";

        await _repository.SaveSessionDraftAsync(key, payload);
        string? loaded = await _repository.GetSessionDraftAsync(key);

        Assert.Equal(payload, loaded);

        await _repository.DeleteSessionDraftAsync(key);
        string? afterDelete = await _repository.GetSessionDraftAsync(key);

        Assert.Null(afterDelete);
    }

    [Fact]
    public async Task SaveSessionDraftAsync_UpsertsExistingDraft()
    {
        const string key = "Check";

        await _repository.SaveSessionDraftAsync(key, "v1");
        await _repository.SaveSessionDraftAsync(key, "v2");

        string? loaded = await _repository.GetSessionDraftAsync(key);

        Assert.Equal("v2", loaded);
    }

    [Fact]
    public async Task RecordMoodAsync_PersistsMoodAndCompletion()
    {
        DateTime recordedAt = DateTime.UtcNow;
        await _repository.RecordMoodAsync(new MoodEntryDTO
        {
            MoodLevel = 4,
            Note = "ok",
            RecordedAt = recordedAt
        });

        IReadOnlyList<MoodEntryDTO> moods = await _repository.GetRecentMoodsAsync(1);
        IReadOnlyList<DateOnly> completionDates = await _repository.GetCompletionDatesAsync();

        Assert.Single(moods);
        Assert.Equal(4, moods[0].MoodLevel);
        Assert.Equal("ok", moods[0].Note);
        // A streak "day" is the user's own calendar day, not the UTC date the timestamp is stored under.
        Assert.Contains(DateOnly.FromDateTime(recordedAt.ToLocalTime()), completionDates);
    }

    [Fact]
    public async Task RecordMoodAsync_ReturnsTheIdThatCorrectsTheSameEntry()
    {
        long id = await _repository.RecordMoodAsync(new MoodEntryDTO { MoodLevel = 3, RecordedAt = DateTime.UtcNow });
        await _repository.UpdateMoodEntryAsync(id, 4, "after the practice");

        MoodEntryDTO mood = Assert.Single(await _repository.GetRecentMoodsAsync(5));
        Assert.Equal(id, mood.MoodEntryId);
        Assert.Equal(4, mood.MoodLevel);
        Assert.Equal("after the practice", mood.Note);
    }

    [Fact]
    public async Task GetRecentMoodsAsync_ReturnsNewestFirst()
    {
        await _repository.RecordMoodAsync(new MoodEntryDTO { MoodLevel = 1, RecordedAt = DateTime.UtcNow.AddHours(-2) });
        await _repository.RecordMoodAsync(new MoodEntryDTO { MoodLevel = 5, RecordedAt = DateTime.UtcNow });

        IReadOnlyList<MoodEntryDTO> moods = await _repository.GetRecentMoodsAsync(1);

        Assert.Single(moods);
        Assert.Equal(5, moods[0].MoodLevel);
    }

    [Fact]
    public async Task GetMoodsAsync_FiltersByRange()
    {
        DateTime inside = DateTime.UtcNow.AddDays(-1);
        DateTime outside = DateTime.UtcNow.AddDays(-10);
        await _repository.RecordMoodAsync(new MoodEntryDTO { MoodLevel = 2, Note = "old", RecordedAt = outside });
        await _repository.RecordMoodAsync(new MoodEntryDTO { MoodLevel = 4, Note = "recent", RecordedAt = inside });

        IReadOnlyList<MoodEntryDTO> moods = await _repository.GetMoodsAsync(
            DateTime.UtcNow.Date.AddDays(-3),
            DateTime.UtcNow.Date.AddDays(1),
            20);

        Assert.Single(moods);
        Assert.Equal(4, moods[0].MoodLevel);
        Assert.Equal("recent", moods[0].Note);
    }

    [Fact]
    public async Task ConcurrentWidgetCheckInsAndAnEditorSaveShareOneSlotAndKeepTheNote()
    {
        DateOnly day = new(2025, 5, 10);
        DateTime morning = day.ToDateTime(new TimeOnly(9, 0)).ToUniversalTime();
        DateTime evening = day.ToDateTime(new TimeOnly(21, 0)).ToUniversalTime();
        long eveningId = await _repository.RecordMoodAsync(new MoodEntryDTO { MoodLevel = 2, RecordedAt = evening });
        TaskCompletionSource start = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<long>[] saves = Enumerable.Range(0, 6).Select(index => Task.Run(async () =>
        {
            await start.Task;
            return await _repository.SaveJournalSlotAsync(new MoodEntryDTO
            {
                RecordedAt = morning.AddMinutes(index),
                MoodLevel = 4,
                Note = index == 0 ? "Journal draft" : null
            }, day, morning: true, preserveNote: index != 0);
        })).ToArray();

        start.SetResult();
        long id = Assert.Single((await Task.WhenAll(saves)).Distinct());
        await _repository.SaveJournalSlotAsync(new MoodEntryDTO { RecordedAt = morning, MoodLevel = 5 },
            day, morning: true, preserveNote: true);

        IReadOnlyList<MoodEntryDTO> entries = await _repository.GetRecentMoodsAsync(10);
        Assert.Collection(entries,
            entry => Assert.Equal(eveningId, entry.MoodEntryId),
            entry =>
            {
                Assert.Equal(id, entry.MoodEntryId);
                Assert.Equal(5, entry.MoodLevel);
                Assert.Equal("Journal draft", entry.Note);
            });
    }

    [Fact]
    public async Task ADelayedNoteSaveKeepsTheRatingWrittenByTheWidget()
    {
        DateOnly day = new(2025, 5, 10);
        DateTime morning = day.ToDateTime(new TimeOnly(9, 0)).ToUniversalTime();
        long id = await _repository.RecordMoodAsync(new MoodEntryDTO { MoodLevel = 2, RecordedAt = morning });
        await _repository.SaveJournalSlotAsync(new MoodEntryDTO { MoodLevel = 5, RecordedAt = morning },
            day, morning: true, preserveNote: true);

        await _repository.UpdateMoodNoteAsync(id, "New note");

        MoodEntryDTO entry = Assert.Single(await _repository.GetRecentMoodsAsync(10));
        Assert.Equal(5, entry.MoodLevel);
        Assert.Equal("New note", entry.Note);
    }

    [Fact]
    public async Task UpdateMoodEntryAsync_UpdatesLevelAndNote()
    {
        await _repository.RecordMoodAsync(new MoodEntryDTO
        {
            MoodLevel = 2,
            Note = "before",
            RecordedAt = DateTime.UtcNow
        });

        IReadOnlyList<MoodEntryDTO> created = await _repository.GetRecentMoodsAsync(1);
        long id = created[0].MoodEntryId;

        await _repository.UpdateMoodEntryAsync(id, 5, "after");

        IReadOnlyList<MoodEntryDTO> updated = await _repository.GetRecentMoodsAsync(1);
        Assert.Equal(5, updated[0].MoodLevel);
        Assert.Equal("after", updated[0].Note);
        Assert.Equal(id, updated[0].MoodEntryId);
    }

    [Fact]
    public async Task DeleteMoodEntryAsync_RemovesEntry()
    {
        await _repository.RecordMoodAsync(new MoodEntryDTO
        {
            MoodLevel = 3,
            Note = "gone",
            RecordedAt = DateTime.UtcNow
        });

        IReadOnlyList<MoodEntryDTO> created = await _repository.GetRecentMoodsAsync(1);
        long id = created[0].MoodEntryId;

        await _repository.DeleteMoodEntryAsync(id);

        IReadOnlyList<MoodEntryDTO> remaining = await _repository.GetRecentMoodsAsync(5);
        Assert.Empty(remaining);
    }

    [Fact]
    public async Task DropAllTablesAsync_RemovesV5Data()
    {
        await _repository.SaveTestResultAsync(new TestResultDTO
        {
            TestId = "beck",
            Score = 1,
            Summary = "s",
            CompletedAt = DateTime.UtcNow
        });

        await using Microsoft.Data.Sqlite.SqliteConnection connection =
            (Microsoft.Data.Sqlite.SqliteConnection)await _connectionFactory.CreateOpenConnectionAsync();
        await SqliteSchema.DropAllTablesAsync(connection);

        IEnumerable<string> tableNames = await connection.QueryAsync<string>(
            "SELECT name FROM sqlite_master WHERE type = 'table';");

        Assert.DoesNotContain("TestResults", tableNames);
        Assert.DoesNotContain("SessionDrafts", tableNames);
        Assert.DoesNotContain("Completions", tableNames);
        Assert.DoesNotContain("MoodEntries", tableNames);
    }

    [Fact]
    public async Task GetLatestTestResultsAsync_ReturnsLatestPerTestId()
    {
        await _repository.SaveTestResultAsync(new TestResultDTO
        {
            TestId = "beck",
            Score = 1,
            Summary = "old",
            CompletedAt = DateTime.UtcNow.AddDays(-1)
        });
        await _repository.SaveTestResultAsync(new TestResultDTO
        {
            TestId = "beck",
            Score = 5,
            Summary = "new",
            CompletedAt = DateTime.UtcNow
        });
        await _repository.SaveTestResultAsync(new TestResultDTO
        {
            TestId = "gad7",
            Score = 8,
            Summary = "gad",
            CompletedAt = DateTime.UtcNow
        });

        IReadOnlyList<TestResultDTO> latest = await _repository.GetLatestTestResultsAsync(["beck", "gad7", "missing"]);

        Assert.Equal(2, latest.Count);
        Assert.Contains(latest, row => row.TestId == "beck" && row.Score == 5);
        Assert.Contains(latest, row => row.TestId == "gad7" && row.Score == 8);
    }

    [Fact]
    public async Task GetTestResultCountsAsync_ReturnsCountsPerTestId()
    {
        await _repository.SaveTestResultAsync(new TestResultDTO { TestId = "beck", Score = 1, Summary = "a", CompletedAt = DateTime.UtcNow });
        await _repository.SaveTestResultAsync(new TestResultDTO { TestId = "beck", Score = 2, Summary = "b", CompletedAt = DateTime.UtcNow });
        await _repository.SaveTestResultAsync(new TestResultDTO { TestId = "gad7", Score = 3, Summary = "c", CompletedAt = DateTime.UtcNow });

        IReadOnlyList<(string TestId, int Count)> counts = await _repository.GetTestResultCountsAsync(["beck", "gad7"]);

        Assert.Equal(2, counts.Count);
        Assert.Contains(counts, row => row.TestId == "beck" && row.Count == 2);
        Assert.Contains(counts, row => row.TestId == "gad7" && row.Count == 1);
    }

    [Fact]
    public async Task RecordSessionOutcomeAsync_PersistsCompletionAndSessionResult_AndDeletesDraft()
    {
        const string key = "Paper";
        await _repository.SaveSessionDraftAsync(key, """{"draft":true}""");

        long sessionResultId = await _repository.RecordSessionOutcomeAsync(new SessionOutcomeRequest
        {
            ItemKey = key,
            ModuleName = "module",
            PageName = "page",
            DurationSeconds = 90,
            PayloadJson = """{"done":true}""",
            PreIntensity = 3,
            PostIntensity = 0,
            DeleteDraft = true
        });

        Assert.True(sessionResultId > 0);
        SessionResultDTO? session = await _repository.GetSessionResultAsync(sessionResultId);
        Assert.NotNull(session);
        Assert.Equal(key, session!.ItemKey);
        Assert.Equal(90, session.DurationSeconds);
        Assert.Equal(3, session.PreIntensity);
        Assert.Equal(0, session.PostIntensity);
        Assert.Equal("""{"done":true}""", session.PayloadJson);

        IReadOnlyList<CompletionDTO> completions = await _repository.GetRecentTechniqueCompletionsAsync(5);
        Assert.Contains(completions, row => row.ItemKey == key && row.DurationSeconds == 90);
        Assert.Null(await _repository.GetSessionDraftAsync(key));
    }

    [Fact]
    public async Task JournalThoughtRecords_KeepOnlyExplicitlySavedThoughtRecordsWithoutDuplicatingTheSession()
    {
        const string payload = """{"Fields":{"0":"Conversation","3":"Ask what they meant"}}""";
        long savedId = await RecordAsync("ThoughtRecord");
        long unsavedId = await RecordAsync("ThoughtRecord");
        long anotherPracticeId = await RecordAsync("Paper");

        Assert.Empty(await _repository.GetJournalThoughtRecordsAsync(10, 0));
        Assert.True(await _repository.SaveThoughtRecordToJournalAsync(savedId));
        Assert.True(await _repository.SaveThoughtRecordToJournalAsync(savedId));
        Assert.False(await _repository.SaveThoughtRecordToJournalAsync(anotherPracticeId));

        SessionResultDTO saved = Assert.Single(await _repository.GetJournalThoughtRecordsAsync(10, 0));
        Assert.Equal(savedId, saved.SessionResultId);
        Assert.Equal(payload, saved.PayloadJson);
        Assert.True((await _repository.GetSessionResultAsync(savedId))!.SavedToJournal);
        Assert.False((await _repository.GetSessionResultAsync(unsavedId))!.SavedToJournal);
        Assert.Empty(await _repository.GetJournalThoughtRecordsAsync(10, 1));

        DateTime updateTime = DateTime.UtcNow;
        Assert.False(await _repository.SaveThoughtRecordFollowUpAsync(unsavedId, "A reply", null, updateTime));
        Assert.True(await _repository.SaveThoughtRecordFollowUpAsync(savedId, "A reply", "My view changed", updateTime));
        saved = Assert.Single(await _repository.GetJournalThoughtRecordsAsync(10, 0));
        Assert.Equal(payload, saved.PayloadJson);
        Assert.Equal("A reply", saved.FollowUpEvent);
        Assert.Equal("My view changed", saved.FollowUpConclusion);
        Assert.Equal(updateTime, saved.FollowUpUpdatedAt);

        Task<long> RecordAsync(string key) => _repository.RecordSessionOutcomeAsync(new SessionOutcomeRequest
        {
            ItemKey = key,
            ModuleName = "practice",
            PageName = key,
            PayloadJson = payload
        });
    }

    [Fact]
    public async Task GetRecentTechniqueCompletionsAsync_ReturnsNewestFirstWithLimit()
    {
        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "old",
            ModuleName = "m",
            PageName = "p",
            CompletedAt = DateTime.UtcNow.AddHours(-2),
            DurationSeconds = 10
        });
        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "mid",
            ModuleName = "m",
            PageName = "p",
            CompletedAt = DateTime.UtcNow.AddHours(-1),
            DurationSeconds = 20
        });
        await _repository.RecordCompletionAsync(new CompletionDTO
        {
            CompletionKind = "technique",
            ItemKey = "new",
            ModuleName = "m",
            PageName = "p",
            CompletedAt = DateTime.UtcNow,
            DurationSeconds = 30
        });

        IReadOnlyList<CompletionDTO> recent = await _repository.GetRecentTechniqueCompletionsAsync(2);

        Assert.Equal(2, recent.Count);
        Assert.Equal("new", recent[0].ItemKey);
        Assert.Equal("mid", recent[1].ItemKey);
    }

    [Fact]
    public async Task GetMostRecentTestResultAsync_RespectsTimeWindow()
    {
        await _repository.SaveTestResultAsync(new TestResultDTO
        {
            TestId = "beck",
            Score = 1,
            Summary = "old",
            CompletedAt = DateTime.UtcNow.AddDays(-10)
        });
        await _repository.SaveTestResultAsync(new TestResultDTO
        {
            TestId = "gad7",
            Score = 9,
            Summary = "recent",
            CompletedAt = DateTime.UtcNow.AddHours(-1)
        });

        TestResultDTO? withinWeek = await _repository.GetMostRecentTestResultAsync(TimeSpan.FromDays(7));
        TestResultDTO? withinHour = await _repository.GetMostRecentTestResultAsync(TimeSpan.FromMinutes(30));

        Assert.NotNull(withinWeek);
        Assert.Equal("gad7", withinWeek!.TestId);
        Assert.Equal(9, withinWeek.Score);
        Assert.Null(withinHour);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _connectionFactory.DisposeAsync();
}
