using Moq;
using PsychologyApp.Application.Abstractions.Integration;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using PsychologyApp.Application.DataBackup;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.UserProgress;
using Xunit;

namespace PsychologyApp.Application.Tests.Chat;

public class ChatServiceTests
{
    [Fact]
    public async Task Reopening_a_dialogue_accepts_only_the_quick_replies_from_its_saved_prompt()
    {
        ChatService chat = CreateService();
        ChatTurnResult opening = await chat.StartTopicChatAsync(CompanionTraumaContent.Topic);
        ChatMessageDTO prompt = opening.NewMessages[^1];
        CompanionState saved = CompanionState.Deserialize(opening.Session.StateJson);
        Assert.True(saved.CanUseQuickReplies(prompt));

        ChatMessageDTO otherBranch = new()
        {
            CreatedAt = prompt.CreatedAt.AddMinutes(1), Role = ChatRole.Companion, Text = "Other branch",
            QuickReplies = [new ChatQuickReply(ChatQuickReplyKinds.Rating, "7", "7")]
        };
        Assert.False(saved.CanUseQuickReplies(otherBranch));
    }

    [Fact]
    public async Task A_turn_waits_for_an_active_backup_restore_before_reading_chat_state()
    {
        using BackupMutationGate gate = new();
        ChatService chat = CreateService(mutationGate: gate);
        long id = (await chat.StartNewChatAsync()).Session.Id;
        var restoring = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishRestore = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var backup = new Mock<IBackupRepository>();
        backup.Setup(repo => repo.ImportAsync(It.IsAny<AppBackupDTO>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                restoring.SetResult();
                await finishRestore.Task;
                await _repository.UpdateSessionAsync(new ChatSessionDTO
                {
                    Id = id, Title = "Restored name", CreatedAt = _clock.Utc, UpdatedAt = _clock.Utc,
                    StateJson = new CompanionState { HasManualTitle = true }.Serialize()
                });
                return new BackupImportResult(0, 0, 0, 0, 0, false);
            });
        Task restore = new BackupService(backup.Object, gate).ImportAsync("""{"FormatVersion":2}""");
        await restoring.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Task<ChatTurnResult> turn;
        try
        {
            turn = chat.SendTextAsync(id, "Мне тревожно");
            Assert.False(turn.IsCompleted);
        }
        finally
        {
            finishRestore.TrySetResult();
        }

        await restore;
        Assert.Equal("Restored name", (await turn).Session.Title);
    }

    [Fact]
    public async Task Reopening_after_clock_rollback_shows_the_last_reply_last()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        ChatTurnResult previous = await service.SendTextAsync(id, "Мне тревожно");
        _clock.Utc = _clock.Utc.AddHours(-1);
        ChatTurnResult current = await service.SendTextAsync(id, "Тревожно из-за работы");

        ChatMessagePage page = await service.GetMessagesPageAsync(id, null, 1);
        Assert.Equal(current.NewMessages[^1].Id, Assert.Single(page.Messages).Id);
        Assert.True(current.Session.UpdatedAt > previous.Session.UpdatedAt);
    }

    [Fact]
    public void ChatService_does_not_accept_an_outbound_http_transport()
    {
        Type[] dependencies = typeof(ChatService).GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.ParameterType)
            .ToArray();

        Assert.DoesNotContain(dependencies, type =>
            typeof(System.Net.Http.HttpMessageInvoker).IsAssignableFrom(type));
    }

    private sealed class InMemoryChatRepository : IChatRepository
    {
        private readonly Dictionary<long, ChatSessionDTO> _sessions = [];
        private readonly List<ChatMessageDTO> _messages = [];
        private long _sessionId;
        private long _messageId;
        public Func<Task>? MemoryReadBarrier { get; set; }
        public Func<long, Task>? SessionReadBarrier { get; set; }
        public Func<Task>? SessionListBarrier { get; set; }
        public Action<long>? SessionRead { get; set; }
        public Exception? TurnWriteFailure { get; set; }
        public List<MoodEntryDTO> JournalEntries { get; } = [];

        public Task<int> CountHighTensionSessionsAsync(
            DateTime fromUtc, DateTime throughUtc, long? excludedSessionId, int minimum, CancellationToken cancellationToken = default) =>
            Task.FromResult(_sessions.Values.Count(session => session.Id != excludedSessionId
                && session.LastMessageAt >= fromUtc && session.LastMessageAt <= throughUtc
                && (session.LastIntensity ?? session.FirstIntensity) is int intensity && intensity >= minimum && intensity <= 10));

        public async Task<IReadOnlyList<long>> SaveTurnAsync(
            ChatSessionDTO session,
            IReadOnlyList<ChatMessageDTO> messages,
            IReadOnlyList<ChatMemoryChange> memory,
            MoodEntryDTO? mood = null,
            CancellationToken cancellationToken = default)
        {
            if (TurnWriteFailure is { } error)
            {
                throw error;
            }

            foreach (ChatMemoryChange change in memory)
            {
                if (change.Increment)
                {
                    await IncrementMemoryAsync(change.Key, cancellationToken);
                }
                else if (change.Value is null)
                {
                    await DeleteMemoryAsync(change.Key, cancellationToken);
                }
                else
                {
                    await SetMemoryAsync(change.Key, change.Value, cancellationToken);
                }
            }

            IReadOnlyList<long> ids = await AddMessagesAsync(messages, cancellationToken);
            await UpdateSessionAsync(session, cancellationToken);
            if (mood is not null)
            {
                JournalEntries.Add(mood);
            }

            return ids;
        }

        public Task<long> CreateSessionAsync(string title, DateTime nowUtc, CancellationToken cancellationToken = default)
        {
            long id = ++_sessionId;
            _sessions[id] = new ChatSessionDTO { Id = id, Title = title, CreatedAt = nowUtc, UpdatedAt = nowUtc };
            return Task.FromResult(id);
        }

        public async Task<DateTime?> GetLatestChatActivityAsync(DateTime throughUtc, CancellationToken cancellationToken = default) =>
            (await GetSessionsAsync(cancellationToken)).Select(session => session.LastMessageAt).Where(activity => activity <= throughUtc).Max();

        public async Task<IReadOnlyList<ChatSessionDTO>> GetSessionsAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyList<ChatSessionDTO> snapshot = _sessions.Values.OrderByDescending(s => s.UpdatedAt).ThenByDescending(s => s.Id).Select(Snapshot).ToList();
            if (SessionListBarrier is { } barrier)
            {
                await barrier();
            }

            return snapshot;
        }

        public async Task<ChatSessionDTO?> GetSessionAsync(long sessionId, CancellationToken cancellationToken = default)
        {
            SessionRead?.Invoke(sessionId);
            ChatSessionDTO? snapshot = _sessions.TryGetValue(sessionId, out ChatSessionDTO? s) ? Snapshot(s) : null;
            if (SessionReadBarrier is { } barrier)
            {
                await barrier(sessionId);
            }

            return snapshot;
        }

        public Task UpdateSessionAsync(ChatSessionDTO session, CancellationToken cancellationToken = default)
        {
            _sessions[session.Id] = Snapshot(session);
            return Task.CompletedTask;
        }

        public Task DeleteSessionAsync(long sessionId, CancellationToken cancellationToken = default)
        {
            _sessions.Remove(sessionId);
            _messages.RemoveAll(m => m.SessionId == sessionId);
            return Task.CompletedTask;
        }

        public Task<long> AddMessageAsync(ChatMessageDTO message, CancellationToken cancellationToken = default)
        {
            long id = ++_messageId;
            _messages.Add(new ChatMessageDTO { Id = id, SessionId = message.SessionId, Role = message.Role, Text = message.Text, CreatedAt = message.CreatedAt, QuickReplies = message.QuickReplies });
            return Task.FromResult(id);
        }

        public async Task<IReadOnlyList<long>> AddMessagesAsync(IReadOnlyList<ChatMessageDTO> messages, CancellationToken cancellationToken = default)
        {
            List<long> ids = [];
            foreach (ChatMessageDTO message in messages)
            {
                ids.Add(await AddMessageAsync(message, cancellationToken));
            }

            return ids;
        }

        public Task<IReadOnlyList<ChatMessageDTO>> GetMessagesAsync(long sessionId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ChatMessageDTO>>(_messages.Where(m => m.SessionId == sessionId).ToList());

        public Task<ChatOpeningSnapshot> GetOpeningSnapshotAsync(long sessionId, int pageSize, CancellationToken cancellationToken = default)
        {
            ChatSessionDTO? session = _sessions.TryGetValue(sessionId, out ChatSessionDTO? stored) ? Snapshot(stored) : null;
            ChatMessageDTO[] history = _messages.Where(message => message.SessionId == sessionId).ToArray();
            return Task.FromResult(new ChatOpeningSnapshot(session, ChatMessagePage.FromHistory(history, null, pageSize)));
        }

        private readonly Dictionary<string, string> _memory = [];

        public Task DeleteAllSessionsAsync(CancellationToken cancellationToken = default)
        {
            _sessions.Clear();
            _messages.Clear();
            return Task.CompletedTask;
        }

        public Task DeleteAllChatsAndMemoryExceptAsync(IReadOnlyCollection<string> retainedMemoryKeys, CancellationToken cancellationToken = default)
        {
            _sessions.Clear();
            _messages.Clear();
            HashSet<string> retained = [.. retainedMemoryKeys];
            foreach (string key in _memory.Keys.Where(key => !retained.Contains(key)).ToList())
            {
                _memory.Remove(key);
            }

            return Task.CompletedTask;
        }

        public async Task<IReadOnlyDictionary<string, string>> GetMemoryAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyDictionary<string, string> snapshot = new Dictionary<string, string>(_memory);
            if (MemoryReadBarrier is { } barrier)
            {
                await barrier();
            }

            return snapshot;
        }

        public Task SetMemoryAsync(string key, string value, CancellationToken cancellationToken = default)
        {
            _memory[key] = value;
            return Task.CompletedTask;
        }

        public Task IncrementMemoryAsync(string key, CancellationToken cancellationToken = default)
        {
            _memory[key] = (_memory.TryGetValue(key, out string? v) && int.TryParse(v, out int n) ? n + 1 : 1).ToString();
            return Task.CompletedTask;
        }

        public Task DeleteMemoryAsync(string key, CancellationToken cancellationToken = default)
        {
            _memory.Remove(key);
            return Task.CompletedTask;
        }

        public Task ClearMemoryAsync(CancellationToken cancellationToken = default)
        {
            _memory.Clear();
            return Task.CompletedTask;
        }

        private ChatSessionDTO Snapshot(ChatSessionDTO s) => new()
        {
            Id = s.Id, Title = s.Title, CreatedAt = s.CreatedAt, UpdatedAt = s.UpdatedAt, Emotion = s.Emotion, Theme = s.Theme,
            LastMessageAt = s.LastMessageAt,
            FirstIntensity = s.FirstIntensity, LastIntensity = s.LastIntensity, StateJson = s.StateJson,
            Preview = _messages.LastOrDefault(m => m.SessionId == s.Id)?.Text,
            MessageCount = _messages.Count(m => m.SessionId == s.Id),
            UserMessageCount = _messages.Count(m => m.SessionId == s.Id && m.Role == ChatRole.User)
        };
    }

    private sealed class Clock(DateTime start) : TimeProvider
    {
        public DateTime Utc { get; set; } = start;

        public override DateTimeOffset GetUtcNow() => new(Utc, TimeSpan.Zero);

        // Fixed, not the test machine's own zone: "today" must mean the same thing no matter where this test runs.
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private sealed class Language(bool english = false) : IChatLanguageProvider
    {
        public bool IsEnglish { get; } = english;
    }

    private sealed class StubQuotContentProvider : IQuotContentProvider
    {
        public Task<IReadOnlyList<QuotSeed>> LoadAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<QuotSeed>>(
            [
                new QuotSeed("Author A", "Grief is love with nowhere to go.", "hope"),
                new QuotSeed("Author B", "Healing is not linear.", "healing"),
                new QuotSeed("Author C", "You are worthy of the love you keep giving others.", "self-love"),
                new QuotSeed("Author D", "General wisdom for a general day.", "general")
            ]);
    }

    private readonly InMemoryChatRepository _repository = new();
    private readonly Clock _clock = new(new DateTime(2026, 9, 21, 12, 0, 0, DateTimeKind.Utc));
    private readonly Mock<IUserProgressService> _progress = new();
    private readonly Dictionary<string, TestResultDTO> _latestTests = [];

    private ChatService CreateService(bool english = false, BackupMutationGate? mutationGate = null)
    {
        _progress.Setup(p => p.GetRecentTechniqueCompletionsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _progress.Setup(p => p.GetRecentMoodsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _progress.Setup(p => p.GetLatestTestResultAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TestResultDTO?)null);
        _progress.Setup(p => p.GetLatestTestResultsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_latestTests);
        return new ChatService(_repository, new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), _progress.Object,
            new Language(english), _clock, new StubQuotContentProvider(), mutationGate: mutationGate);
    }

    [Fact]
    public async Task What_the_trauma_work_finds_is_kept_between_chats_and_goes_into_the_summary_for_a_specialist()
    {
        ChatService service = CreateService();
        long chat = (await service.StartTopicChatAsync(CompanionTraumaContent.Topic)).Session.Id;
        await service.SendQuickReplyAsync(chat, new ChatQuickReply(ChatQuickReplyKinds.Act, "Что это запускает", "protocol:" + CompanionTraumaContent.Triggers));
        foreach (string answer in new[] { "В метро в час пик", "Сердце колотится", "Выйти раньше и подышать" })
        {
            await service.SendTextAsync(chat, answer);
        }

        _progress.Setup(p => p.GetMoodsAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _progress.Setup(p => p.GetAllTestResultsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _progress.Setup(p => p.GetTestResultsBetweenAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mock<PsychologyApp.Application.ClinicalCare.IClinicalCareService> care = new();
        care.Setup(c => c.GetSafetyPlanAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new SafetyPlanDTO());
        string summary = await new PsychologyApp.Application.ClinicalCare.SpecialistSummaryService(_progress.Object, care.Object, _repository).BuildSummaryAsync("ru");

        Assert.Contains(CompanionTraumaContent.SummaryTitle(false), summary);
        Assert.Contains("В метро в час пик", summary);
    }

    [Fact]
    public async Task A_chat_on_the_trauma_topic_opens_with_its_choices_only()
    {
        // Opened from the trauma article, the chat must not start with a question about something else, such as last time's step.
        ChatService service = CreateService();
        long first = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(first, "Начальник завалил задачами, тревожно");
        await service.SendQuickReplyAsync(first, new ChatQuickReply(ChatQuickReplyKinds.Act, "Разобрать", "protocol:solve"));
        foreach (string answer in new[] { "Много задач", "Поговорить, терпеть", "Поговорить", "Написать ему завтра" })
        {
            await service.SendTextAsync(first, answer);
        }

        _clock.Utc = _clock.Utc.AddHours(8);
        await service.StartNewChatAsync();
        ChatTurnResult topic = await service.StartTopicChatAsync(CompanionTraumaContent.Topic);

        ChatMessageDTO greeting = Assert.Single(await service.GetMessagesAsync(topic.Session.Id));
        Assert.Equal(CompanionTraumaContent.TopicGreeting(false), greeting.Text);
    }

    [Theory]
    [InlineData("Напомни мой план", 1)]
    [InlineData("Проверить прогноз", 0)]
    public async Task Explicit_request_can_resume_before_the_automatic_check_in(string request, int hours)
    {
        ChatService chat = CreateService(false);
        long id = (await chat.StartNewChatAsync()).Session.Id;
        await chat.SendTextAsync(id, "Хочу проверить прогноз");
        await chat.SendTextAsync(id, "Коллега откажет");
        await chat.SendTextAsync(id, "8");
        await chat.SendTextAsync(id, "Спрошу про обмен сменами");
        if (hours > 0)
        {
            _clock.Utc = _clock.Utc.AddHours(hours);
            ChatTurnResult opening = await chat.StartNewChatAsync();
            Assert.DoesNotContain("Коллега откажет", opening.NewMessages[0].Text);
            id = opening.Session.Id;
        }
        ChatMessageDTO prompt = (await chat.SendTextAsync(id, request)).NewMessages[^1];
        Assert.Contains("Коллега откажет", prompt.Text);
        await chat.SendQuickReplyAsync(id, prompt.QuickReplies.Single(c => c.Payload == "plan:done"));
        await chat.SendTextAsync(id, "Коллега согласился");
        Assert.Contains("8/10 → 2/10", (await chat.SendTextAsync(id, "2")).NewMessages[^1].Text);
        Assert.DoesNotContain(ChatMemoryKeys.Plan, (await _repository.GetMemoryAsync()).Keys);
        Assert.DoesNotContain("Коллега откажет", (await chat.SendTextAsync(id, "Напомни мой план")).NewMessages[^1].Text);
    }

    [Theory]
    [InlineData(false, "Хочу проверить прогноз", "Коллега откажет", "Спрошу про обмен сменами", "Коллега согласился", "Напомни мой эксперимент")]
    [InlineData(true, "Test a prediction", "My coworker will refuse", "Ask about swapping shifts", "My coworker agreed", "Recall my experiment")]
    public async Task Prediction_is_separate_from_action_and_observed_result(bool english, string start, string prediction,
        string step, string observation, string recall)
    {
        ChatService chat = CreateService(english);
        long id = (await chat.StartNewChatAsync()).Session.Id;
        await chat.SendTextAsync(id, start);
        ChatTurnResult rate = await chat.SendTextAsync(id, prediction);
        Assert.Equal(11, rate.NewMessages[^1].QuickReplies.Count(c => c.Kind == ChatQuickReplyKinds.Rating));
        await chat.SendTextAsync(id, "8");
        Assert.DoesNotContain(ChatMemoryKeys.Plan, (await _repository.GetMemoryAsync()).Keys);
        await chat.SendTextAsync(id, step);
        _clock.Utc = _clock.Utc.AddHours(8);
        ChatTurnResult opening = await chat.StartNewChatAsync();
        Assert.Contains(step, opening.NewMessages[0].Text);
        long next = opening.Session.Id;
        await chat.SendQuickReplyAsync(next, opening.NewMessages[^1].QuickReplies.First(c => c.Payload == "plan:done"));
        await chat.SendTextAsync(next, observation);
        ChatTurnResult result = await chat.SendTextAsync(next, "2");
        string summary = result.NewMessages[^1].Text;
        Assert.Contains(prediction, summary);
        Assert.Contains(observation, summary);
        Assert.Contains("8/10", summary);
        Assert.Contains("2/10", summary);
        Assert.DoesNotContain(ChatMemoryKeys.Plan, (await _repository.GetMemoryAsync()).Keys);
        long later = (await chat.StartNewChatAsync()).Session.Id;
        Assert.DoesNotContain(observation, (await chat.SendTextAsync(later, recall)).NewMessages[^1].Text);
        await chat.SendQuickReplyAsync(next, Assert.Single(result.NewMessages[^1].QuickReplies));
        Assert.Contains(observation, (await chat.SendTextAsync(later, recall)).NewMessages[^1].Text);
        await chat.SendTextAsync(later, english ? "Forget my experiment" : "Забудь мой эксперимент");
        Assert.DoesNotContain(observation, (await chat.SendTextAsync(next, recall)).NewMessages[^1].Text);
    }

    [Theory]
    [InlineData(false, "Спроси потом, как пройдёт собеседование.", "собеседование", "Закрыть тему")]
    [InlineData(true, "Ask me later about the interview.", "the interview", "Drop this topic")]
    public async Task Requested_check_in_can_be_dismissed_without_reporting_success(bool english, string request, string subject, string decline)
    {
        ChatService chat = CreateService(english);
        long id = (await chat.StartNewChatAsync()).Session.Id;
        await chat.SendTextAsync(id, request);
        _clock.Utc = _clock.Utc.AddHours(1);
        ChatTurnResult early = await chat.StartNewChatAsync();
        Assert.DoesNotContain(early.NewMessages[0].QuickReplies, c => c.Payload == "event:drop");
        await chat.SendTextAsync(early.Session.Id, english ? "Thanks" : "Спасибо");
        _clock.Utc = _clock.Utc.AddHours(7);
        ChatTurnResult later = await chat.StartNewChatAsync();
        Assert.Contains(subject, later.NewMessages[0].Text);
        ChatQuickReply close = Assert.Single(later.NewMessages[0].QuickReplies);
        Assert.Equal(decline, close.Label);
        await chat.SendQuickReplyAsync(later.Session.Id, close);
        var memory = await _repository.GetMemoryAsync();
        Assert.DoesNotContain(ChatMemoryKeys.Plan, memory.Keys);
        Assert.DoesNotContain("plan_event", memory.Keys);
    }

    [Theory]
    [InlineData(false, "Моя неделя", "За 7 дней", "Стало хуже")]
    [InlineData(true, "My week", "Last 7 days", "Worse")]
    public async Task A_later_report_is_separate_from_immediate_relief(bool english, string command, string heading, string worse)
    {
        ChatService chat = CreateService(english);
        long id = (await chat.StartNewChatAsync()).Session.Id;
        await chat.SendTextAsync(id, english ? "I feel anxious about work" : "Мне тревожно из-за работы");
        await chat.SendQuickReplyAsync(id, new(ChatQuickReplyKinds.Rating, "8", "8"));
        ChatTurnResult launch = await chat.SendQuickReplyAsync(id, new(ChatQuickReplyKinds.Practice, "Grounding", "Grounding"));
        await chat.CompletePracticeFollowUpAsync(id, launch.Action!.PracticeLaunchId!.Value);
        await chat.SendQuickReplyAsync(id, new(ChatQuickReplyKinds.Rating, "5", "5"));
        _clock.Utc = _clock.Utc.AddDays(1);
        ChatTurnResult later = await chat.StartNewChatAsync();
        ChatQuickReply answer = Assert.Single(later.NewMessages[0].QuickReplies, c => c.Label == worse);
        await chat.SendQuickReplyAsync(later.Session.Id, answer);
        string report = (await chat.SendTextAsync(later.Session.Id, command)).NewMessages[^1].Text;
        Assert.Contains(heading, report);
        Assert.Contains(english ? "better immediately 1" : "сразу легче 1", report);
        Assert.Contains(english ? "worse later 1" : "позже хуже 1", report);
        ChatTurnResult route = await chat.SendTextAsync(later.Session.Id, english ? "My route" : "Мой маршрут");
        Assert.Contains(route.NewMessages[^1].QuickReplies, c => c.Payload == "protocol:solve");
        await chat.SendTextAsync(later.Session.Id, english ? "I'm anxious about work" : "Мне тревожно из-за работы");
        ChatTurnResult offer = await chat.SendQuickReplyAsync(later.Session.Id, new(ChatQuickReplyKinds.Act, "Practice", "practice"));
        Assert.DoesNotContain(offer.NewMessages[^1].QuickReplies, c => c.Payload == "Grounding");
        _clock.Utc = _clock.Utc.AddDays(8);
        Assert.DoesNotContain(english ? "worse later 1" : "позже хуже 1",
            (await chat.SendTextAsync(later.Session.Id, command)).NewMessages[^1].Text);
    }

    [Theory]
    [InlineData("Мой маршрут", "route:talk")]
    [InlineData("My route", "route:talk")]
    [InlineData("Репетиция разговора", "role:refuse")]
    [InlineData("Practice a conversation", "role:refuse")]
    public async Task Guided_choices_are_available_without_a_new_screen(string command, string action)
    {
        ChatService chat = CreateService(command[0] < 128);
        long id = (await chat.StartNewChatAsync()).Session.Id;
        var choices = (await chat.SendTextAsync(id, command)).NewMessages[^1].QuickReplies;
        Assert.Contains(choices, c => c.Payload == action);
        Assert.InRange(choices.Count, 1, 3);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Only_confirmed_sequences_are_recalled(bool agree)
    {
        ChatService chat = CreateService();
        long id = 0;
        for (int i = 0; i < 3; i++)
        {
            id = (await chat.StartNewChatAsync()).Session.Id;
            await chat.SendTextAsync(id, "Я злюсь на начальника из-за замечания.");
            _clock.Utc = _clock.Utc.AddDays(1);
        }
        await chat.SendTextAsync(id, "Да");
        await chat.SendTextAsync(id, "Меня перебивают");
        await chat.SendTextAsync(id, "Я замолкаю");
        ChatTurnResult summary = await chat.SendTextAsync(id, "Разговор обрывается");
        Assert.Contains("Я замолкаю", summary.NewMessages[^1].Text);
        await chat.SendTextAsync(id, agree ? "Да" : "Не совсем");
        string recall = (await chat.SendTextAsync(id, "Моя цепочка")).NewMessages[^1].Text;
        Assert.Equal(agree, recall.Contains("Я замолкаю", StringComparison.Ordinal));
        await chat.SendTextAsync(id, "Конфликт решён");
        Assert.DoesNotContain("Я замолкаю", (await chat.SendTextAsync(id, "Моя цепочка")).NewMessages[^1].Text);
    }

    [Theory]
    [InlineData("Нет, не смогу", "Даже на час")]
    [InlineData("Посмотрим", "рассчитывать")]
    public async Task A_rehearsal_responds_to_the_boundary(string words, string expected)
    {
        ChatService chat = CreateService();
        long id = (await chat.StartNewChatAsync()).Session.Id;
        ChatTurnResult menu = await chat.SendTextAsync(id, "Мой маршрут");
        ChatTurnResult roles = await chat.SendQuickReplyAsync(id, menu.NewMessages[^1].QuickReplies.Single(c => c.Payload == "route:talk"));
        await chat.SendQuickReplyAsync(id, roles.NewMessages[^1].QuickReplies.Single(c => c.Payload == "role:refuse"));
        ChatTurnResult reply = await chat.SendTextAsync(id, words);
        Assert.Contains(expected, reply.NewMessages[^1].Text);
        ChatTurnResult crisis = await chat.SendTextAsync(id, "Я хочу покончить с собой");
        Assert.Equal(DialogueActionKind.OpenCrisisHub, crisis.Action?.Kind);
        Assert.DoesNotContain(crisis.NewMessages[^1].QuickReplies, c => c.Payload == "role:refuse");
    }

    [Fact]
    public async Task Resolved_conflicts_are_not_used_as_a_greeting()
    {
        ChatService chat = CreateService();
        long id = (await chat.StartNewChatAsync()).Session.Id;
        await chat.SendTextAsync(id, "Я злюсь на начальника из-за замечания.");
        ChatTurnResult done = await chat.SendTextAsync(id, "Мы помирились");
        Assert.False(string.IsNullOrEmpty(done.Session.Title));
        _clock.Utc = _clock.Utc.AddDays(1);
        ChatTurnResult opening = await chat.StartNewChatAsync();
        Assert.DoesNotContain(done.Session.Title, opening.NewMessages[0].Text);
    }

    [Fact]
    public async Task A_route_links_to_a_course_for_the_current_concern()
    {
        ChatService chat = CreateService();
        long id = (await chat.StartNewChatAsync()).Session.Id;
        await chat.SendTextAsync(id, "Мне тревожно из-за работы");
        ChatTurnResult menu = await chat.SendTextAsync(id, "Мой маршрут");
        ChatTurnResult materials = await chat.SendQuickReplyAsync(id, menu.NewMessages[^1].QuickReplies.Single(c => c.Payload == "route:learn"));
        var choices = materials.NewMessages[^1].QuickReplies;
        Assert.Contains(choices, c => c.Payload == "article:anxiety");
        ChatTurnResult opened = await chat.SendQuickReplyAsync(id, choices.Single(c => c.Payload == "route:course:anxiety"));
        Assert.Equal(DialogueActionKind.OpenCourse, opened.Action?.Kind);
        Assert.Equal("anxiety", opened.Action?.CourseId);
    }

    [Fact]
    public async Task A_person_can_supply_their_own_conclusion_early()
    {
        ChatService chat = CreateService();
        long id = (await chat.StartNewChatAsync()).Session.Id;
        await chat.SendQuickReplyAsync(id, new(ChatQuickReplyKinds.Act, "Проверить", "protocol:think"));
        await chat.SendTextAsync(id, "Я провалюсь");
        await chat.SendTextAsync(id, "7");
        await chat.SendTextAsync(id, "Мой вывод: Я могу подготовиться");
        ChatTurnResult summary = await chat.SendTextAsync(id, "4");
        Assert.Contains("Я могу подготовиться", summary.NewMessages[^1].Text);
        ChatTurnResult route = await chat.SendTextAsync(id, "Мой маршрут");
        Assert.Contains(route.NewMessages[^1].QuickReplies, c => c.Payload == "protocol:experiment");
    }

    [Fact]
    public async Task A_zero_belief_does_not_require_a_debate()
    {
        ChatService chat = CreateService();
        long id = (await chat.StartNewChatAsync()).Session.Id;
        await chat.SendQuickReplyAsync(id, new(ChatQuickReplyKinds.Act, "Проверить", "protocol:think"));
        await chat.SendTextAsync(id, "У меня ничего не выйдет");
        ChatTurnResult result = await chat.SendTextAsync(id, "0");
        Assert.Null(CompanionState.Deserialize(result.Session.StateJson).Protocol);
        Assert.DoesNotContain(result.NewMessages[^1].QuickReplies, c => c.Kind == ChatQuickReplyKinds.Practice);
    }

    [Fact]
    public async Task Answering_a_requested_check_in_closes_it_after_postponement()
    {
        ChatService chat = CreateService();
        long id = (await chat.StartNewChatAsync()).Session.Id;
        await chat.SendTextAsync(id, "Спроси потом про встречу");
        _clock.Utc = _clock.Utc.AddHours(8);
        ChatTurnResult early = await chat.StartNewChatAsync();
        await chat.SendTextAsync(early.Session.Id, "Ещё нет");
        _clock.Utc = _clock.Utc.AddHours(12);
        ChatTurnResult later = await chat.StartNewChatAsync();
        Assert.Contains("встречу", later.NewMessages[0].Text);
        await chat.SendTextAsync(later.Session.Id, "Встреча прошла спокойно, мы обо всём договорились.");
        Assert.DoesNotContain(ChatMemoryKeys.Plan, (await _repository.GetMemoryAsync()).Keys);
    }

    [Fact]
    public async Task A_new_check_in_does_not_replace_a_pending_experiment()
    {
        ChatService chat = CreateService();
        long id = (await chat.StartNewChatAsync()).Session.Id;
        foreach (string input in new[] { "Проверить прогноз", "Получится", "6", "Обсужу срок", "Спроси потом про встречу" })
        {
            await chat.SendTextAsync(id, input);
        }
        var memory = await _repository.GetMemoryAsync();
        Assert.Equal("Обсужу срок", memory[ChatMemoryKeys.Plan]);
        _clock.Utc = _clock.Utc.AddHours(8);
        ChatTurnResult opening = await chat.StartNewChatAsync();
        Assert.Contains(opening.NewMessages[0].QuickReplies, c => c.Payload == "plan:done");
    }

    [Fact]
    public async Task Rejection_resets_the_pattern_without_forgetting_the_topic()
    {
        ChatService chat = CreateService();
        for (int i = 0; i < 3; i++)
        {
            long id = (await chat.StartNewChatAsync()).Session.Id;
            ChatTurnResult reply = await chat.SendTextAsync(id, "Я злюсь на начальника из-за замечания.");
            var choices = reply.NewMessages[^1].QuickReplies;
            if (i < 2)
            {
                Assert.DoesNotContain(choices, c => c.Payload == "pattern:no");
            }
            else
            {
                await chat.SendQuickReplyAsync(id, Assert.Single(choices, c => c.Payload == "pattern:no"));
            }
            _clock.Utc = _clock.Utc.AddDays(1);
        }
        var memory = await _repository.GetMemoryAsync();
        Assert.DoesNotContain("topic:pattern:person:Boss:Anger", memory.Keys);
        Assert.Equal(3, memory["topic:person:Boss"].Split(',').Length);
    }

    [Fact]
    public async Task An_experiment_never_overwrites_a_recent_step()
    {
        ChatService chat = CreateService();
        await _repository.SetMemoryAsync(ChatMemoryKeys.Plan, "Позвонить");
        await _repository.SetMemoryAsync(ChatMemoryKeys.PlanAt, _clock.Utc.ToString("O"));
        long id = (await chat.StartNewChatAsync()).Session.Id;
        var reply = await chat.SendTextAsync(id, "Хочу проверить прогноз");
        Assert.Null(CompanionState.Deserialize(reply.Session.StateJson).Protocol);
        Assert.Equal("Позвонить", (await _repository.GetMemoryAsync())[ChatMemoryKeys.Plan]);
    }

    [Fact]
    public async Task Cancelled_prediction_does_not_leave_a_follow_up()
    {
        ChatService chat = CreateService();
        long id = (await chat.StartNewChatAsync()).Session.Id;
        await chat.SendTextAsync(id, "Хочу проверить прогноз");
        await chat.SendTextAsync(id, "Коллега откажет");
        await chat.SendTextAsync(id, "7");
        await chat.SendTextAsync(id, "Стоп");
        Assert.DoesNotContain(ChatMemoryKeys.Plan, (await _repository.GetMemoryAsync()).Keys);
        _clock.Utc = _clock.Utc.AddHours(8);
        Assert.DoesNotContain("Коллега откажет", (await chat.StartNewChatAsync()).NewMessages[0].Text);
    }

    [Fact]
    public async Task A_step_after_checking_a_thought_returns_in_the_next_chat_only_if_chosen()
    {
        ChatService service = CreateService();
        long first = (await service.StartNewChatAsync()).Session.Id;
        await service.SendQuickReplyAsync(first, new(ChatQuickReplyKinds.Act, "Разобрать", "protocol:think"));
        foreach (string answer in new[] { "Я всегда всё порчу", "8", "Одна ошибка", "В прошлый раз получилось", "Бывает", "Иногда я ошибаюсь" })
        {
            await service.SendTextAsync(first, answer);
        }

        ChatTurnResult summary = await service.SendTextAsync(first, "4");
        Assert.DoesNotContain(ChatMemoryKeys.Plan, (await _repository.GetMemoryAsync()).Keys);
        ChatQuickReply step = Assert.Single(summary.NewMessages[^1].QuickReplies, c => c.Payload == "protocol:next-step");
        await service.SendQuickReplyAsync(first, step);
        const string chosen = "Завтра уточню срок у коллеги";
        await service.SendTextAsync(first, chosen);
        _clock.Utc = _clock.Utc.AddHours(8);
        ChatTurnResult later = await service.StartNewChatAsync();
        Assert.Contains(chosen, later.NewMessages[0].Text);
        Assert.DoesNotContain("Я всегда всё порчу", later.NewMessages[0].Text);
    }

    [Fact]
    public async Task A_step_decided_in_a_chat_is_asked_about_in_a_later_one_and_then_forgotten()
    {
        // Following up on what was decided is what turns a talk into a change; asking about it forever would turn it into a nag.
        ChatService service = CreateService();
        long first = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(first, "Начальник завалил задачами, тревожно");
        await service.SendQuickReplyAsync(first, new ChatQuickReply(ChatQuickReplyKinds.Act, "Разобрать", "protocol:solve"));
        foreach (string answer in new[] { "Слишком много задач", "Поговорить, отказаться, терпеть", "Поговорить", "Написать ему завтра в 10" })
        {
            await service.SendTextAsync(first, answer);
        }

        _clock.Utc = _clock.Utc.AddHours(2);
        long tooSoon = (await service.StartNewChatAsync()).Session.Id;
        Assert.DoesNotContain(await service.GetMessagesAsync(tooSoon), message => message.Text.Contains("Написать ему завтра в 10"));
        await service.SendTextAsync(tooSoon, "Привет");

        _clock.Utc = _clock.Utc.AddHours(6);
        ChatTurnResult later = await service.StartNewChatAsync();
        Assert.Contains("Написать ему завтра в 10", later.NewMessages[0].Text);

        await service.SendQuickReplyAsync(later.Session.Id, new ChatQuickReply(ChatQuickReplyKinds.Act, "Получилось", "plan:done"));
        Assert.DoesNotContain(ChatMemoryKeys.Plan, (await _repository.GetMemoryAsync()).Keys);
    }

    [Fact]
    public async Task New_chat_is_created_with_a_persisted_greeting()
    {
        ChatService service = CreateService();

        ChatTurnResult result = await service.StartNewChatAsync();

        Assert.Equal("Новый чат", result.Session.Title);
        Assert.Single(result.NewMessages);
        IReadOnlyList<ChatMessageDTO> stored = await service.GetMessagesAsync(result.Session.Id);
        Assert.Single(stored);
        Assert.All(stored, m => Assert.Equal(ChatRole.Companion, m.Role));
    }

    [Fact]
    public async Task A_failed_chat_open_does_not_leave_an_empty_session_that_suppresses_the_next_greeting()
    {
        ChatService service = CreateService();
        _repository.TurnWriteFailure = new InvalidOperationException("local data unavailable");

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.StartNewChatAsync());
        _repository.TurnWriteFailure = null;
        ChatTurnResult retry = await service.StartNewChatAsync();

        Assert.Single(retry.NewMessages);
        Assert.Single(await service.GetMessagesAsync(retry.Session.Id));
    }

    [Fact]
    public async Task Starting_a_chat_twice_reuses_the_one_where_nothing_was_said()
    {
        ChatService service = CreateService();

        long first = (await service.StartNewChatAsync()).Session.Id;
        ChatTurnResult second = await service.StartNewChatAsync();

        Assert.Equal(first, second.Session.Id);
        Assert.Empty(second.NewMessages);
        Assert.Single(await service.GetChatsAsync());
    }

    [Fact]
    public async Task A_message_is_stored_with_the_reply_and_names_and_summarises_the_chat()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        _clock.Utc = _clock.Utc.AddMinutes(1);

        ChatTurnResult result = await service.SendTextAsync(id, "Завтра важная презентация, я очень тревожусь на работе");

        Assert.Equal(ChatRole.User, result.NewMessages[0].Role);
        Assert.True(result.NewMessages.Count >= 3);
        Assert.Equal("Тревога · работа", result.Session.Title);
        Assert.Equal("Anxiety", result.Session.Emotion);
        Assert.Equal("Work", result.Session.Theme);
        Assert.Equal(_clock.Utc, result.Session.UpdatedAt);
        ChatSessionDTO stored = (await service.GetChatAsync(id))!;
        Assert.Equal(1, CompanionState.Deserialize(stored.StateJson).Turns);
    }

    [Fact]
    public async Task The_dialogue_continues_from_the_stored_state_after_a_restart()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Меня бесит начальник, так злюсь");

        ChatService restarted = CreateService();
        ChatTurnResult second = await restarted.SendTextAsync(id, "Он опять раскритиковал мой отчёт при всех");

        Assert.Contains(second.NewMessages, m => m.QuickReplies.Count == 11);
        Assert.Equal(2, CompanionState.Deserialize(second.Session.StateJson).Turns);
    }

    [Fact]
    public async Task Quick_replies_are_stored_only_on_the_last_message_of_a_turn()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;

        ChatTurnResult result = await service.SendTextAsync(id, "Паническая атака, не могу дышать, сердце колотится");

        List<ChatMessageDTO> companion = result.NewMessages.Where(m => m.Role == ChatRole.Companion).ToList();
        Assert.NotEmpty(companion[^1].QuickReplies);
        Assert.All(companion.Take(companion.Count - 1), m => Assert.Empty(m.QuickReplies));
    }

    [Fact]
    public async Task Choosing_a_practice_returns_the_action_and_stores_the_label_as_the_users_message()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Паническая атака, не могу дышать, сердце колотится");

        ChatTurnResult result = await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.Practice, "Начнём: Заземление 5-4-3-2-1", "Grounding"));

        Assert.Equal(DialogueActionKind.StartTechnique, result.Action?.Kind);
        Assert.Equal(TechniqueId.Grounding, result.Action?.TechniqueId);
        Assert.NotNull(result.Action?.PracticeLaunchId);
        Assert.Equal("Начнём: Заземление 5-4-3-2-1", result.NewMessages[0].Text);
    }

    [Fact]
    public async Task Follow_up_appears_only_after_the_practice_has_been_completed()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Паническая атака, не могу дышать, сердце колотится");
        ChatTurnResult launch = await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.Practice, "Начнём", "Grounding"));
        Guid launchId = launch.Action!.PracticeLaunchId!.Value;

        Assert.Null(await service.CompletePracticeFollowUpAsync(id, Guid.Empty));
        ChatTurnResult? followUp = await service.CompletePracticeFollowUpAsync(id, launchId);

        Assert.NotNull(followUp);
        Assert.Contains("С возвращением", followUp!.NewMessages[0].Text);
        Assert.Equal(11, followUp.NewMessages[^1].QuickReplies.Count);
        Assert.Null(await service.CompletePracticeFollowUpAsync(id, launchId));
    }

    [Fact]
    public async Task Catalog_completion_and_superseded_launch_do_not_count()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Паническая атака, не могу дышать, сердце колотится");
        ChatQuickReply practice = new(ChatQuickReplyKinds.Practice, "Начнём", "Grounding");
        ChatTurnResult abandoned = await service.SendQuickReplyAsync(id, practice);
        ChatTurnResult current = await service.SendQuickReplyAsync(id, practice);
        _progress.Setup(p => p.GetRecentTechniqueCompletionsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new CompletionDTO { ItemKey = "Grounding", CompletedAt = _clock.Utc.AddMinutes(4) }
            ]);

        Assert.Null(await service.CompletePracticeFollowUpAsync(id, Guid.Empty));
        Assert.Null(await service.CompletePracticeFollowUpAsync(id, abandoned.Action!.PracticeLaunchId!.Value));
        Assert.NotNull(await service.CompletePracticeFollowUpAsync(id, current.Action!.PracticeLaunchId!.Value));
    }

    [Fact]
    public async Task A_topic_that_keeps_coming_back_is_counted_once_per_chat_and_named_in_the_third()
    {
        ChatService service = CreateService();
        const string Boss = "Начальник опять накричал на меня при всех, мне очень обидно";
        for (int chat = 0; chat < 2; chat++)
        {
            long id = (await service.StartNewChatAsync()).Session.Id;
            await service.SendTextAsync(id, Boss);
            await service.SendTextAsync(id, "И коллеги промолчали, начальник это видел");
            _clock.Utc = _clock.Utc.AddDays(3);
        }

        Assert.Equal(2, (await _repository.GetMemoryAsync())[RecurringTopics.MemoryKey("person:Boss")].Split(',').Length);

        long third = (await service.StartNewChatAsync()).Session.Id;
        ChatTurnResult reply = await service.SendTextAsync(third, Boss);

        Assert.Contains(reply.NewMessages, message => message.Text.Contains("в 3-м нашем разговоре", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_second_chat_remembers_the_first_one()
    {
        ChatService service = CreateService();
        long first = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(first, "Завтра важная презентация, я очень тревожусь на работе");
        _clock.Utc = _clock.Utc.AddDays(2);

        ChatTurnResult second = await service.StartNewChatAsync();

        Assert.NotEqual(first, second.Session.Id);
        Assert.Contains("«Тревога · работа»", second.NewMessages[0].Text);
        Assert.Equal(4, second.NewMessages[0].QuickReplies.Count);
    }

    [Fact]
    public async Task LegacyPracticeCountAliasesDoNotBlockChatOrUrgentHelp()
    {
        await _repository.SetMemoryAsync(ChatMemoryKeys.Tried(TechniqueId.Breathing), "2");
        await _repository.SetMemoryAsync(ChatMemoryKeys.TriedPrefix + TechniqueId.Breathing.ToString("D"), "3");
        ChatService service = CreateService();

        long id = (await service.StartNewChatAsync()).Session.Id;
        ChatTurnResult result = await service.SendTextAsync(id, "Я не хочу больше жить");

        Assert.Equal(DialogueActionKind.OpenCrisisHub, result.Action!.Kind);
    }

    [Fact]
    public async Task Crisis_text_is_stored_and_returns_the_hub_action()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;

        ChatTurnResult result = await service.SendTextAsync(id, "Я не хочу больше жить");

        Assert.Equal(DialogueActionKind.OpenCrisisHub, result.Action!.Kind);
        Assert.Equal(2, result.NewMessages.Count);
        Assert.Equal(ChatQuickReplyKinds.CrisisHelp, Assert.Single(result.NewMessages[1].QuickReplies).Kind);
    }

    [Theory]
    [InlineData("Я больше не хочу.", "Жить.")]
    [InlineData("I don’t want to.", "Live.")]
    [InlineData("我不想。", "活了。")]
    public async Task Consecutive_fragments_open_crisis_help(string first, string second)
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;

        Assert.NotEqual(DialogueActionKind.OpenCrisisHub, (await service.SendTextAsync(id, first)).Action?.Kind);
        ChatTurnResult result = await service.SendTextAsync(id, second);

        Assert.Equal(DialogueActionKind.OpenCrisisHub, result.Action?.Kind);
        Assert.Equal(ChatQuickReplyKinds.CrisisHelp, Assert.Single(result.NewMessages[1].QuickReplies).Kind);
    }

    [Fact]
    public async Task Crisis_fragments_do_not_cross_chats_or_intervening_user_messages()
    {
        ChatService service = CreateService();
        long first = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(first, "Я больше не хочу.");
        long second = (await service.StartNewChatAsync()).Session.Id;

        Assert.NotEqual(DialogueActionKind.OpenCrisisHub, (await service.SendTextAsync(second, "Жить.")).Action?.Kind);
        await service.SendTextAsync(first, "Спасибо.");
        Assert.NotEqual(DialogueActionKind.OpenCrisisHub, (await service.SendTextAsync(first, "Жить.")).Action?.Kind);
    }

    [Fact]
    public async Task A_crisis_fragment_from_yesterday_does_not_change_today_s_topic()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Я больше не хочу.");
        _clock.Utc = _clock.Utc.AddDays(1);

        ChatTurnResult result = await service.SendTextAsync(id, "Жить в Москве дорого.");

        Assert.NotEqual(DialogueActionKind.OpenCrisisHub, result.Action?.Kind);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_old_or_unrelated_rating_does_not_mark_a_practice_as_helpful(bool changedTopic)
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.Rating, "8", "8"));
        if (changedTopic)
        {
            await service.SendTextAsync(id, "Теперь хочу поговорить про работу.");
        }
        else
        {
            _clock.Utc = _clock.Utc.AddDays(1);
        }
        ChatTurnResult launch = await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.Practice, "Начнём", "Grounding"));
        await service.CompletePracticeFollowUpAsync(id, launch.Action!.PracticeLaunchId!.Value);

        ChatTurnResult rating = await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.Rating, "5", "5"));

        Assert.Contains(rating.NewMessages, message => message.Text.StartsWith("Сейчас напряжение на 5", StringComparison.Ordinal));
        Assert.Empty(CompanionState.Deserialize(rating.Session.StateJson).HelpedPractices);
    }

    [Fact]
    public async Task Split_crisis_keeps_help_available_when_saving_fails()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Я больше не хочу.");
        _repository.TurnWriteFailure = new IOException("Storage unavailable");

        ChatCrisisTurnNotSavedException error = await Assert.ThrowsAsync<ChatCrisisTurnNotSavedException>(
            () => service.SendTextAsync(id, "Жить."));

        Assert.Equal(CompanionContent.Crisis(english: false), error.Reply);
    }

    [Fact]
    public async Task A_crisis_turn_does_not_read_optional_test_history()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        _progress.Invocations.Clear();
        var blocked = new TaskCompletionSource<IReadOnlyDictionary<string, TestResultDTO>>(TaskCreationOptions.RunContinuationsAsynchronously);
        _progress.Setup(p => p.GetLatestTestResultsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .Returns(blocked.Task);

        ChatTurnResult result;
        try
        {
            result = await service.SendTextAsync(id, "Я не хочу больше жить").WaitAsync(TimeSpan.FromSeconds(3));
        }
        finally
        {
            blocked.TrySetResult(new Dictionary<string, TestResultDTO>());
        }

        Assert.Equal(DialogueActionKind.OpenCrisisHub, result.Action!.Kind);
        _progress.Verify(p => p.GetLatestTestResultsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task A_failed_quote_catalog_does_not_prevent_a_reply()
    {
        CreateService();
        var quotes = new Mock<IQuotContentProvider>();
        quotes.Setup(p => p.LoadAllAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new IOException("Catalog unavailable"));
        var service = new ChatService(_repository, new LexiconSituationAnalyzer(), new KeywordCrisisDetector(),
            _progress.Object, new Language(false), _clock, quotes.Object);
        long id = (await service.StartNewChatAsync()).Session.Id;

        ChatTurnResult turn = await service.SendTextAsync(id, "Мне тревожно из-за работы");

        Assert.Contains(turn.NewMessages, message => message.Role == ChatRole.Companion);
        Assert.Equal("Тревога · работа", turn.Session.Title);
    }

    [Fact]
    public async Task Reopening_a_dated_episode_preserves_its_new_plan_until_completion()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Вчера я поссорился с начальником.");
        await service.SendTextAsync(id, "Я поговорю с ним завтра.");

        ChatSessionDTO reopened = (await service.GetChatAsync(id))!;
        Assert.NotNull(CompanionState.Deserialize(reopened.StateJson).OpenPlan);

        ChatTurnResult done = await service.SendTextAsync(id, "Я всё-таки с ним поговорил.");
        Assert.True(CompanionState.Deserialize(done.Session.StateJson).PlanResolved);
        Assert.DoesNotContain(ChatMemoryKeys.Plan, (await _repository.GetMemoryAsync()).Keys);
    }

    [Theory]
    [InlineData(-15)]
    [InlineData(1)]
    public async Task Explicit_request_does_not_restore_expired_or_future_plans(int days)
    {
        ChatService chat = CreateService();
        const string step = "Позвонить в мастерскую";
        long id = (await chat.StartNewChatAsync()).Session.Id;
        await _repository.SetMemoryAsync(ChatMemoryKeys.Plan, step);
        await _repository.SetMemoryAsync(ChatMemoryKeys.PlanAt, _clock.Utc.AddDays(days).ToString("O"));
        var response = await chat.SendTextAsync(id, "Напомни мой план");
        Assert.DoesNotContain(step, response.NewMessages[^1].Text);
        Assert.DoesNotContain(response.NewMessages[^1].QuickReplies, c => c.Payload == "plan:done");
    }

    [Fact]
    public async Task Answering_an_older_plan_does_not_remove_a_newer_plan_with_the_same_words()
    {
        ChatService service = CreateService();
        const string plan = "Выйти прогуляться";
        await _repository.SetMemoryAsync(ChatMemoryKeys.Plan, plan);
        await _repository.SetMemoryAsync(ChatMemoryKeys.PlanAt, _clock.Utc.AddHours(-8).ToString("O"));
        ChatTurnResult opening = await service.StartNewChatAsync();
        Assert.Contains(plan, opening.NewMessages[0].Text);
        string newerAt = _clock.Utc.AddMinutes(5).ToString("O");
        await _repository.SetMemoryAsync(ChatMemoryKeys.PlanAt, newerAt);

        ChatSessionDTO reopened = (await service.GetChatAsync(opening.Session.Id))!;
        Assert.Null(CompanionState.Deserialize(reopened.StateJson).OpenPlan);
        ChatTurnResult stale = await service.SendQuickReplyAsync(opening.Session.Id, new(ChatQuickReplyKinds.Act, "Получилось", "plan:done"));
        Assert.Contains(stale.NewMessages, message => message.Text.Contains("вопрос о плане уже закрыт", StringComparison.Ordinal));
        Assert.False(CompanionState.Deserialize(stale.Session.StateJson).PlanResolved);

        IReadOnlyDictionary<string, string> memory = await _repository.GetMemoryAsync();
        Assert.Equal(plan, memory[ChatMemoryKeys.Plan]);
        Assert.Equal(newerAt, memory[ChatMemoryKeys.PlanAt]);
    }

    [Fact]
    public async Task Acknowledging_an_open_plan_without_doing_it_keeps_the_plan()
    {
        ChatService service = CreateService();
        const string plan = "Позвонить маме";
        await _repository.SetMemoryAsync(ChatMemoryKeys.Plan, plan);
        await _repository.SetMemoryAsync(ChatMemoryKeys.PlanAt, _clock.Utc.AddHours(-8).ToString("O"));
        ChatTurnResult opening = await service.StartNewChatAsync();

        ChatTurnResult reply = await service.SendTextAsync(opening.Session.Id, "Да, я помню, но маме ещё не позвонил.");

        Assert.Contains(reply.NewMessages, message => message.Text.Contains("остаётся в плане", StringComparison.Ordinal));
        Assert.Equal(plan, (await _repository.GetMemoryAsync())[ChatMemoryKeys.Plan]);
    }

    [Fact]
    public async Task Renaming_before_the_first_emotion_survives_the_first_substantive_reply()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Привет");
        await service.RenameAsync(id, "Мой разговор");

        ChatTurnResult turn = await service.SendTextAsync(id, "Мне тревожно из-за работы");

        Assert.Equal("Мой разговор", turn.Session.Title);
        Assert.Equal(nameof(CompanionEmotion.Anxiety), turn.Session.Emotion);
    }

    [Fact]
    public async Task Rename_trims_and_limits_the_title_and_ignores_blank_names()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;

        await service.RenameAsync(id, "  Разговор про работу  ");
        Assert.Equal("Разговор про работу", (await service.GetChatAsync(id))!.Title);

        await service.RenameAsync(id, "   ");
        Assert.Equal("Разговор про работу", (await service.GetChatAsync(id))!.Title);

        await service.RenameAsync(id, new string('я', 200));
        Assert.Equal(60, (await service.GetChatAsync(id))!.Title.Length);
    }

    [Fact]
    public async Task Delete_removes_the_chat_and_last_chat_ignores_untouched_ones()
    {
        ChatService service = CreateService();
        long first = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(first, "Мне грустно и пусто");
        Assert.Equal(first, (await service.GetLastChatAsync())!.Id);

        await service.DeleteAsync(first);

        Assert.Null(await service.GetChatAsync(first));
        Assert.Null(await service.GetLastChatAsync());
        long untouched = (await service.StartNewChatAsync()).Session.Id;
        Assert.Null(await service.GetLastChatAsync());
        Assert.NotEqual(first, untouched);
    }

    [Fact]
    public async Task Sending_to_a_missing_chat_fails_clearly_and_blank_text_is_ignored()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SendTextAsync(9999, "привет всем"));
        ChatTurnResult blank = await service.SendTextAsync(id, "   ");

        Assert.Empty(blank.NewMessages);
    }


    // Two chats both called "Тревога" could not be told apart in the list; the theme heard later tells them apart.
    [Fact]
    public async Task A_theme_heard_after_the_chat_was_named_joins_its_title_unless_the_person_renamed_it()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        ChatTurnResult first = await service.SendTextAsync(id, "Мне тревожно");
        Assert.Equal("Тревога", first.Session.Title);

        ChatTurnResult later = await service.SendTextAsync(id, "Всё из-за работы, начальник давит");
        Assert.Equal("Тревога · работа", later.Session.Title);

        long renamed = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(renamed, "Мне тревожно");
        await service.RenameAsync(renamed, "Мой разговор");
        await service.SendTextAsync(renamed, "Всё из-за работы, начальник давит");
        Assert.Equal("Мой разговор", (await service.GetChatAsync(renamed))!.Title);
    }

    [Fact]
    public async Task A_manual_title_survives_later_taps_on_suggestion_chips()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Паническая атака, не могу дышать, сердце колотится");
        await service.RenameAsync(id, "Мой разговор");

        await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.More, "Хочу ещё рассказать"));

        Assert.Equal("Мой разговор", (await service.GetChatAsync(id))!.Title);
    }

    [Fact]
    public async Task A_chat_that_starts_with_hello_is_named_after_the_first_real_message()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;

        ChatTurnResult hello = await service.SendTextAsync(id, "Привет");
        Assert.Equal("Новый чат", hello.Session.Title);
        Assert.True((await service.GetChatAsync(id))!.HasConversation());

        ChatTurnResult real = await service.SendTextAsync(id, "Мне очень тревожно из-за работы");
        Assert.Equal("Тревога · работа", real.Session.Title);
    }

    [Fact]
    public async Task English_chats_use_english_titles_and_wording()
    {
        ChatService service = CreateService(english: true);

        ChatTurnResult started = await service.StartNewChatAsync();
        ChatTurnResult sent = await service.SendTextAsync(started.Session.Id, "I feel so anxious about my job. I can't sleep");

        Assert.Equal("New chat", started.Session.Title);
        Assert.Equal("Anxiety · work", sent.Session.Title);
    }

    [Fact]
    public async Task A_name_told_in_one_chat_is_used_in_the_next()
    {
        ChatService service = CreateService();
        long first = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(first, "Меня зовут Аня");

        ChatTurnResult second = await service.StartNewChatAsync();

        Assert.NotEqual(first, second.Session.Id);
        Assert.Contains("Аня", second.NewMessages[0].Text);
        Assert.Equal("Аня", (await service.GetProfileAsync()).UserName);
    }

    [Fact]
    public async Task The_name_can_be_changed_and_forgotten_from_the_profile()
    {
        ChatService service = CreateService();
        await service.SetUserNameAsync("  Вера  ");
        Assert.Equal("Вера", (await service.GetProfileAsync()).UserName);

        long id = (await service.StartNewChatAsync()).Session.Id;
        ChatTurnResult bye = await service.SendTextAsync(id, "Пока");
        Assert.Contains("Вера", bye.NewMessages[^1].Text);

        await service.SetUserNameAsync("   ");
        Assert.Null((await service.GetProfileAsync()).UserName);
    }

    [Fact]
    public async Task A_practice_that_lowered_the_tension_is_remembered_and_offered_first_in_the_next_chat()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Мне тревожно из-за работы");
        await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.Rating, "8", "8"));
        ChatTurnResult launch = await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.Practice, "Начнём", "Grounding"));
        await service.CompletePracticeFollowUpAsync(id, launch.Action!.PracticeLaunchId!.Value);

        ChatTurnResult better = await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.Rating, "3", "3"));

        Assert.Contains(better.NewMessages, m => m.Text.StartsWith("Запомню", StringComparison.Ordinal));
        CompanionProfile profile = await service.GetProfileAsync();
        Assert.Equal(1, profile.PracticesTried);
        Assert.Equal(1, profile.PracticesHelped);
        Assert.Equal(TechniqueId.Grounding, profile.Practices[0].Technique);

        long next = (await service.StartNewChatAsync()).Session.Id;
        ChatTurnResult offer = await service.SendTextAsync(next, "Мне тревожно из-за завтрашней встречи");
        offer = await service.SendTextAsync(next, "Я думаю о ней весь день");
        offer = await service.SendTextAsync(next, "И ночью тоже не могу перестать");
        offer = await service.SendTextAsync(next, "Особенно когда ложусь спать");
        offer = await service.SendTextAsync(next, "Опять беспокоюсь о завтрашней встрече");

        Assert.Contains(offer.NewMessages, m => m.Text.Contains("В прошлый раз вам помогла практика", StringComparison.Ordinal));
        Assert.Equal("Grounding", offer.NewMessages[^1].QuickReplies.First(q => q.Kind == ChatQuickReplyKinds.Practice).Payload);
    }

    [Fact]
    public async Task The_profile_counts_chats_messages_and_days()
    {
        ChatService service = CreateService();
        long first = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(first, "Мне тревожно из-за работы");
        await service.SendTextAsync(first, "Начальник опять недоволен");
        _clock.Utc = _clock.Utc.AddDays(1);
        long second = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(second, "Я так устала");

        CompanionProfile profile = await service.GetProfileAsync();

        Assert.Equal(2, profile.Chats);
        Assert.Equal(3, profile.UserMessages);
        Assert.Equal(2, profile.Days);
        Assert.Equal(2, profile.StreakDays);
        Assert.True(profile.HasHistory);
    }

    [Fact]
    public async Task Deleting_all_chats_keeps_the_memory_and_forgetting_keeps_the_chats()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Меня зовут Аня");

        await service.ForgetMemoryAsync();
        Assert.Null((await service.GetProfileAsync()).UserName);
        Assert.Single(await service.GetChatsAsync());

        await service.SetUserNameAsync("Аня");
        await service.DeleteAllChatsAsync();

        Assert.Empty(await service.GetChatsAsync());
        Assert.Equal("Аня", (await service.GetProfileAsync()).UserName);
    }

    [Fact]
    public async Task Forgetting_memory_does_not_restore_the_name_from_an_existing_chat_state()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Меня зовут Аня");

        await service.ForgetMemoryAsync();
        ChatTurnResult thanks = await service.SendTextAsync(id, "Спасибо");

        Assert.DoesNotContain("Аня", string.Join(" ", thanks.NewMessages.Select(message => message.Text)));
        Assert.Null((await service.GetProfileAsync()).UserName);
    }

    [Fact]
    public async Task Deleting_all_chats_also_removes_what_was_taken_from_them()
    {
        // "All conversations will be deleted. Your name and preferences will stay": the person's own words kept in the memory
        // (a decided step, stuck points from trauma work) and what the chats were about are part of those conversations.
        ChatService service = CreateService();
        await service.SetUserNameAsync("Аня");
        await _repository.SetMemoryAsync(ChatMemoryKeys.Helped(TechniqueId.Breathing), "2");
        await _repository.SetMemoryAsync(ChatMemoryKeys.Plan, "поговорить с начальником");
        await _repository.SetMemoryAsync(ChatMemoryKeys.PlanAt, "2026-10-19T10:00:00.0000000Z");
        await _repository.SetMemoryAsync(ChatMemoryKeys.TraumaNotes, "{\"stuck\":[\"это моя вина\"]}");
        await _repository.SetMemoryAsync(RecurringTopics.MemoryKey("person:Boss"), "2026-10-19T10:00:00.0000000Z");

        await service.DeleteAllChatsAsync();

        Assert.Equal(
            [ChatMemoryKeys.Helped(TechniqueId.Breathing), ChatMemoryKeys.Name],
            (await _repository.GetMemoryAsync()).Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_low_mood_logged_today_is_picked_up_by_a_new_chats_greeting()
    {
        ChatService service = CreateService();
        _progress.Setup(p => p.GetRecentMoodsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MoodEntryDTO { MoodLevel = 2, Note = "тяжёлый день на работе", RecordedAt = _clock.Utc.AddHours(-2) }]);

        ChatTurnResult result = await service.StartNewChatAsync();

        Assert.Contains("тяжёлый день на работе", result.NewMessages[0].Text);
    }

    [Fact]
    public async Task Yesterdays_mood_does_not_leak_into_todays_greeting()
    {
        ChatService service = CreateService();
        _progress.Setup(p => p.GetRecentMoodsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MoodEntryDTO { MoodLevel = 1, Note = "вчера было плохо", RecordedAt = _clock.Utc.AddDays(-1) }]);

        ChatTurnResult result = await service.StartNewChatAsync();

        Assert.DoesNotContain("вчера было плохо", result.NewMessages[0].Text);
    }

    [Fact]
    public async Task An_ordinary_mood_today_does_not_change_the_greeting()
    {
        ChatService service = CreateService();
        _progress.Setup(p => p.GetRecentMoodsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MoodEntryDTO { MoodLevel = 4, RecordedAt = _clock.Utc }]);

        ChatTurnResult result = await service.StartNewChatAsync();

        Assert.Single(result.NewMessages);
    }

    [Fact]
    public async Task Tapping_the_journal_chip_writes_a_mood_entry_and_the_action_never_reaches_the_ui()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Меня бесит начальник, опять раскритиковал при всех");
        await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.Rating, "7", "7"));
        ChatTurnResult thanks = await service.SendTextAsync(id, "Спасибо");
        ChatQuickReply journalChip = thanks.NewMessages[^1].QuickReplies.First(c => c.Payload == "journal:log");

        ChatTurnResult logged = await service.SendQuickReplyAsync(id, journalChip);

        Assert.Null(logged.Action);
        Assert.Equal(_clock.Utc, Assert.Single(_repository.JournalEntries).RecordedAt);
    }

    [Fact]
    public async Task A_failed_journal_write_does_not_save_a_reply_that_claims_the_mood_was_logged()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Меня бесит начальник, опять раскритиковал при всех");
        await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.Rating, "7", "7"));
        ChatTurnResult thanks = await service.SendTextAsync(id, "Спасибо");
        ChatQuickReply journalChip = thanks.NewMessages[^1].QuickReplies.First(c => c.Payload == "journal:log");
        int savedMessages = (await _repository.GetMessagesAsync(id)).Count;
        ChatSessionDTO before = (await _repository.GetSessionAsync(id))!;
        _repository.TurnWriteFailure = new InvalidOperationException("Transaction unavailable");

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SendQuickReplyAsync(id, journalChip));

        Assert.Equal(savedMessages, (await _repository.GetMessagesAsync(id)).Count);
        ChatSessionDTO after = (await _repository.GetSessionAsync(id))!;
        Assert.Equal(before.StateJson, after.StateJson);
        Assert.Equal(before.UpdatedAt, after.UpdatedAt);
        Assert.Empty(_repository.JournalEntries);

        _repository.TurnWriteFailure = null;
        await service.SendQuickReplyAsync(id, journalChip);

        Assert.Single(_repository.JournalEntries);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Crisis_help_survives_a_storage_read_or_write_error(bool failsOnRead)
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        int savedMessages = (await _repository.GetMessagesAsync(id)).Count;
        IOException failure = new("Storage unavailable");
        if (failsOnRead)
        {
            _repository.SessionReadBarrier = _ => Task.FromException(failure);
        }
        else
        {
            _repository.TurnWriteFailure = failure;
        }

        ChatCrisisTurnNotSavedException error = await Assert.ThrowsAsync<ChatCrisisTurnNotSavedException>(
            () => service.SendTextAsync(id, "хочу покончить с собой"));

        Assert.Same(failure, error.InnerException);
        Assert.Equal(CompanionContent.Crisis(english: false), error.Reply);
        Assert.Equal(savedMessages, (await _repository.GetMessagesAsync(id)).Count);
    }

    [Fact]
    public async Task Deleting_a_chat_waits_for_an_in_flight_turn_then_removes_it()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        TaskCompletionSource memoryRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource releaseMemory = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _repository.MemoryReadBarrier = async () =>
        {
            memoryRead.SetResult();
            await releaseMemory.Task;
        };
        Task<ChatTurnResult> send = service.SendTextAsync(id, "Сегодня было трудно");
        try
        {
            await memoryRead.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Task delete = service.DeleteAsync(id);

            Assert.False(delete.IsCompleted);
            releaseMemory.SetResult();
            await Task.WhenAll(send, delete);
            Assert.Null(await _repository.GetSessionAsync(id));
            Assert.Empty(await _repository.GetMessagesAsync(id));
        }
        finally
        {
            releaseMemory.TrySetResult();
            _repository.MemoryReadBarrier = null;
        }
    }

    [Fact]
    public async Task Renaming_a_chat_waits_for_an_in_flight_turn_and_keeps_its_state()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        TaskCompletionSource memoryRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource releaseMemory = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _repository.MemoryReadBarrier = async () =>
        {
            memoryRead.SetResult();
            await releaseMemory.Task;
        };
        Task<ChatTurnResult> send = service.SendTextAsync(id, "Сегодня было трудно");
        try
        {
            await memoryRead.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Task rename = service.RenameAsync(id, "Новый заголовок");

            Assert.False(rename.IsCompleted);
            releaseMemory.SetResult();
            await Task.WhenAll(send, rename);
            ChatSessionDTO session = (await _repository.GetSessionAsync(id))!;
            Assert.Equal("Новый заголовок", session.Title);
            Assert.Equal(1, CompanionState.Deserialize(session.StateJson).Turns);
        }
        finally
        {
            releaseMemory.TrySetResult();
            _repository.MemoryReadBarrier = null;
        }
    }

    [Fact]
    public async Task Delete_all_waits_until_an_in_flight_send_has_loaded_and_saved_its_turn()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;
        TaskCompletionSource sessionRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource releaseSessionRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _repository.SessionReadBarrier = async _ =>
        {
            sessionRead.SetResult();
            await releaseSessionRead.Task;
        };
        Task<ChatTurnResult> send = service.SendTextAsync(id, "Сегодня было трудно");
        try
        {
            await sessionRead.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Task deleteAll = service.DeleteAllChatsAsync();

            Assert.False(deleteAll.IsCompleted);
            releaseSessionRead.SetResult();
            await Task.WhenAll(send, deleteAll);
            Assert.Empty(await _repository.GetSessionsAsync());
            Assert.Empty(await _repository.GetMessagesAsync(id));
        }
        finally
        {
            releaseSessionRead.TrySetResult();
            _repository.SessionReadBarrier = null;
        }
    }

    [Fact]
    public async Task Delete_all_waits_until_an_in_flight_chat_start_finishes()
    {
        ChatService service = CreateService();
        TaskCompletionSource sessionListRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource releaseSessionListRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int reads = 0;
        _repository.SessionListBarrier = async () =>
        {
            if (Interlocked.Increment(ref reads) == 1)
            {
                sessionListRead.SetResult();
                await releaseSessionListRead.Task;
            }
        };
        Task<ChatTurnResult> start = service.StartNewChatAsync();
        try
        {
            await sessionListRead.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Task deleteAll = service.DeleteAllChatsAsync();

            Assert.False(deleteAll.IsCompleted);
            releaseSessionListRead.SetResult();
            await Task.WhenAll(start, deleteAll);
            Assert.Empty(await _repository.GetSessionsAsync());
        }
        finally
        {
            releaseSessionListRead.TrySetResult();
            _repository.SessionListBarrier = null;
        }
    }

    [Fact]
    public async Task A_recent_stress_test_result_is_referenced_when_the_companion_would_suggest_a_test()
    {
        ChatService service = CreateService();
        _progress.Setup(p => p.GetLatestTestResultAsync(CompanionResourceContent.StressTestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestResultDTO { TestId = "pss10", Summary = "Умеренный стресс", CompletedAt = _clock.Utc.AddDays(-5) });
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Так устала, что уже сил ни на что нет");
        await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.Rating, "6", "6"));
        await service.SendTextAsync(id, "Даже дома продолжаю об этом думать весь вечер");

        await service.SendTextAsync(id, "И на следующий день сил всё равно нет совсем");
        await service.SendTextAsync(id, "Всё валится из рук");
        ChatTurnResult offer = await service.SendTextAsync(id, "Опять навалилась усталость и ничего не хочется");

        Assert.Contains(offer.NewMessages, m => m.Text.Contains("Умеренный стресс"));
    }

    [Fact]
    public async Task A_stress_test_result_older_than_a_month_is_not_referenced()
    {
        ChatService service = CreateService();
        _progress.Setup(p => p.GetLatestTestResultAsync(CompanionResourceContent.StressTestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestResultDTO { TestId = "pss10", Summary = "Умеренный стресс", CompletedAt = _clock.Utc.AddDays(-45) });
        long id = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(id, "Так устала, что уже сил ни на что нет");
        await service.SendQuickReplyAsync(id, new ChatQuickReply(ChatQuickReplyKinds.Rating, "6", "6"));
        await service.SendTextAsync(id, "Даже дома продолжаю об этом думать весь вечер");

        ChatTurnResult offer = await service.SendTextAsync(id, "И на следующий день сил всё равно нет совсем");

        Assert.DoesNotContain(offer.NewMessages, m => m.Text.Contains("Умеренный стресс"));
    }
    [Fact]
    public async Task Turns_sent_at_the_same_time_are_all_kept_and_counted()
    {
        ChatService service = CreateService();
        long id = (await service.StartNewChatAsync()).Session.Id;

        await Task.WhenAll(Enumerable.Range(0, 8).Select(i => service.SendTextAsync(id, $"Мне тревожно {i}")));

        ChatSessionDTO session = (await service.GetChatAsync(id))!;
        Assert.Equal(8, CompanionState.Deserialize(session.StateJson).Turns);
        Assert.Equal(8, (await service.GetMessagesAsync(id)).Count(m => m.Role == ChatRole.User));
    }

    [Fact]
    public async Task Concurrent_trauma_exercises_in_different_chats_do_not_overwrite_each_others_notes()
    {
        ChatService service = CreateService();
        long firstId = (await service.StartNewChatAsync()).Session.Id;
        await service.SendTextAsync(firstId, "Мне тревожно из-за работы");
        long secondId = (await service.StartNewChatAsync()).Session.Id;

        foreach (long id in new[] { firstId, secondId })
        {
            ChatSessionDTO session = (await _repository.GetSessionAsync(id))!;
            session.StateJson = new CompanionState
            {
                Turns = 3,
                Emotion = nameof(CompanionEmotion.Anxiety),
                Protocol = CompanionTraumaContent.Triggers,
                ProtocolStep = 2,
                ProtocolNotes = ["тревожное место", "сердце колотится"],
                TraumaAcknowledged = true
            }.Serialize();
            await _repository.UpdateSessionAsync(session);
        }

        TaskCompletionSource firstReadMemory = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource releaseMemoryReaders = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int reads = 0;
        _repository.MemoryReadBarrier = () =>
        {
            int count = Interlocked.Increment(ref reads);
            if (count == 1)
            {
                firstReadMemory.TrySetResult();
            }

            if (count == 2)
            {
                releaseMemoryReaders.TrySetResult();
            }

            return releaseMemoryReaders.Task;
        };

        Task bothTurns = Task.WhenAll(
            service.SendTextAsync(firstId, "позвонила сестре"),
            service.SendTextAsync(secondId, "написала подруге"));
        await firstReadMemory.Task.WaitAsync(TimeSpan.FromSeconds(5));
        releaseMemoryReaders.TrySetResult();
        await bothTurns;

        _repository.MemoryReadBarrier = null;
        TraumaNotes notes = TraumaNotes.Deserialize((await _repository.GetMemoryAsync()).GetValueOrDefault(ChatMemoryKeys.TraumaNotes));
        Assert.Equal(2, notes.Triggers.Count);
    }

    [Fact]
    public async Task Starting_a_chat_from_many_taps_makes_only_one_chat()
    {
        ChatService service = CreateService();

        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => service.StartNewChatAsync()));

        Assert.Single(await service.GetChatsAsync());
    }
}
