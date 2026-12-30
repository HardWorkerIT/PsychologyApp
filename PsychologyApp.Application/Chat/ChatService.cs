using System.Globalization;
using Microsoft.Extensions.Logging;
using PsychologyApp.Application.Abstractions.Integration;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using PsychologyApp.Application.DataBackup;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.UserProgress;

namespace PsychologyApp.Application.Chat;

/// <summary>The language the chat speaks. Provided by the host so Application does not depend on UI settings.</summary>
public interface IChatLanguageProvider
{
    bool IsEnglish { get; }
    string CrisisMessage => CompanionContent.Crisis(IsEnglish);
}

/// <summary>Drains chat writes before the database is replaced and rejects new writes until erasure is complete.</summary>
public interface IChatEraseLifecycle
{
    Task PrepareForEraseAsync();
    void CompleteErase();
}

/// <param name="Session">The chat after the turn (updated title, summary, activity time).</param>
/// <param name="NewMessages">Everything appended by this turn, user message first.</param>
/// <param name="Action">Something the UI must do after showing the messages.</param>
public sealed record ChatTurnResult(ChatSessionDTO Session, IReadOnlyList<ChatMessageDTO> NewMessages, DialogueAction? Action);

public sealed record ChatOpeningSnapshot(ChatSessionDTO? Session, ChatMessagePage History);

/// <summary>A crisis response that must reach the person even though the turn could not be saved.</summary>
public sealed class ChatCrisisTurnNotSavedException(string reply, Exception innerException)
    : Exception("The crisis turn could not be saved.", innerException)
{
    public string Reply { get; } = reply;
}

/// <summary>A bounded slice of one chat, oldest first, with a flag for an earlier page.</summary>
public sealed record ChatMessagePage(IReadOnlyList<ChatMessageDTO> Messages, bool HasOlderMessages)
{
    public static ChatMessagePage FromHistory(IReadOnlyList<ChatMessageDTO> history, long? beforeMessageId, int pageSize)
    {
        int limit = Math.Clamp(pageSize, 1, 500);
        IEnumerable<ChatMessageDTO> candidates = history;
        if (beforeMessageId is { } before)
        {
            if (history.FirstOrDefault(message => message.Id == before) is not { } cursor)
            {
                return new([], false);
            }

            var cursorPosition = (cursor.CreatedAt, cursor.OriginalCreatedAt ?? DateTime.MaxValue, cursor.Id);
            candidates = history.Where(message =>
                (message.CreatedAt, message.OriginalCreatedAt ?? DateTime.MaxValue, message.Id).CompareTo(cursorPosition) < 0);
        }

        List<ChatMessageDTO> newestFirst = candidates.OrderByDescending(message => message.CreatedAt)
            .ThenByDescending(message => message.OriginalCreatedAt ?? DateTime.MaxValue)
            .ThenByDescending(message => message.Id).Take(limit + 1).ToList();
        return new(newestFirst.Take(limit).Reverse().ToList(), newestFirst.Count > limit);
    }
}

public interface IChatService
{
    /// <summary>Opens a fresh chat, or the newest one if nothing has been said in it yet (no pile of empty chats).</summary>
    Task<ChatTurnResult> StartNewChatAsync(CancellationToken cancellationToken = default);

    /// <summary>Opens a chat on a topic (for example trauma, from its articles): the companion starts with that topic's choices.</summary>
    Task<ChatTurnResult> StartTopicChatAsync(string topic, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatSessionDTO>> GetChatsAsync(CancellationToken cancellationToken = default);

    /// <summary>The most recent chat where something was said, for the home screen.</summary>
    Task<ChatSessionDTO?> GetLastChatAsync(CancellationToken cancellationToken = default);

    Task<ChatSessionDTO?> GetChatAsync(long sessionId, CancellationToken cancellationToken = default);

    Task<ChatOpeningSnapshot> GetOpeningSnapshotAsync(long sessionId, int pageSize, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatMessageDTO>> GetMessagesAsync(long sessionId, CancellationToken cancellationToken = default);

    /// <summary>Loads at most <paramref name="pageSize"/> messages before an optional message id; the first page is the newest.</summary>
    async Task<ChatMessagePage> GetMessagesPageAsync(
        long sessionId,
        long? beforeMessageId,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ChatMessageDTO> all = await GetMessagesAsync(sessionId, cancellationToken).ConfigureAwait(false);
        return ChatMessagePage.FromHistory(all, beforeMessageId, pageSize);
    }

    Task<ChatTurnResult> SendTextAsync(long sessionId, string text, CancellationToken cancellationToken = default);
    Task<ChatTurnResult> SendThoughtRecordAsync(long sessionId, CompanionInput.ThoughtRecord record, CancellationToken cancellationToken = default);

    Task<ChatTurnResult> SendQuickReplyAsync(long sessionId, ChatQuickReply reply, CancellationToken cancellationToken = default);

    /// <summary>If a practice started from this chat has been completed since, asks how the person feels now. Null otherwise.</summary>
    Task<ChatTurnResult?> CompletePracticeFollowUpAsync(long sessionId, Guid launchId, CancellationToken cancellationToken = default);

    Task RenameAsync(long sessionId, string title, CancellationToken cancellationToken = default);

    Task DeleteAsync(long sessionId, CancellationToken cancellationToken = default);

    /// <summary>Statistics and memory shown on the companion's profile screen.</summary>
    Task<CompanionProfile> GetProfileAsync(CancellationToken cancellationToken = default);

    /// <summary>Sets how the companion addresses the person. A blank name makes it forget the name.</summary>
    Task SetUserNameAsync(string? name, CancellationToken cancellationToken = default);

    /// <summary>Deletes every chat and what the memory took from them; the name and the practice counters stay.</summary>
    Task DeleteAllChatsAsync(CancellationToken cancellationToken = default);

    /// <summary>Forgets the name and which practices helped. Chats are kept.</summary>
    Task ForgetMemoryAsync(CancellationToken cancellationToken = default);
}

public sealed partial class ChatService(
    IChatRepository repository,
    ISituationAnalyzer analyzer,
    ICrisisDetector crisisDetector,
    IUserProgressService progress,
    IChatLanguageProvider language,
    TimeProvider time,
    IQuotContentProvider quotes,
    IEmotionGuesser? emotionGuesser = null,
    ILogger<ChatService>? logger = null,
    BackupMutationGate? mutationGate = null) : IChatService, IChatEraseLifecycle
{
    private const int MaxTitleLength = 60;
    private const int MaxNameLength = 30;
    private const int LowMoodLevel = 2;
    private const int StressTestRelevantDays = 30;

    // A turn reads and writes both its session snapshot and shared cross-chat memory, so mutations are serialized by _memoryGate.
    private readonly SemaphoreSlim _newChatGate = new(1, 1);
    // The session snapshot and cross-chat memory must be read and written with deletes/forgetting as one ordered operation.
    private readonly SemaphoreSlim _memoryGate = mutationGate?.Chat ?? new(1, 1);
    private readonly object _mutationSync = new();
    private bool _eraseInProgress;
    private int _activeMutations;
    private TaskCompletionSource? _mutationsDrained;

    public async Task PrepareForEraseAsync()
    {
        Task? drain = null;
        lock (_mutationSync)
        {
            _eraseInProgress = true;
            if (_activeMutations > 0)
            {
                _mutationsDrained ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                drain = _mutationsDrained.Task;
            }
        }

        if (drain is not null)
        {
            await drain.ConfigureAwait(false);
        }
    }

    public void CompleteErase()
    {
        lock (_mutationSync)
        {
            _eraseInProgress = false;
            _mutationsDrained = null;
        }
    }

    public Task<ChatTurnResult> StartNewChatAsync(CancellationToken cancellationToken = default) => StartChatAsync(topic: null, cancellationToken);

    public Task<ChatTurnResult> StartTopicChatAsync(string topic, CancellationToken cancellationToken = default) => StartChatAsync(topic, cancellationToken);

    private Task<ChatTurnResult> StartChatAsync(string? topic, CancellationToken cancellationToken) =>
        WithMutationResultLeaseAsync(() => StartChatCoreAsync(topic, cancellationToken));

    private async Task<ChatTurnResult> StartChatCoreAsync(string? topic, CancellationToken cancellationToken)
    {
        // "Is there an untouched chat?" then "create one" must not interleave, or two taps make two empty chats.
        await _newChatGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await _memoryGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                return await StartNewChatCoreAsync(topic, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _memoryGate.Release();
            }
        }
        finally
        {
            _newChatGate.Release();
        }
    }

    private async Task<ChatTurnResult> StartNewChatCoreAsync(string? topic, CancellationToken cancellationToken)
    {
        IReadOnlyList<ChatSessionDTO> sessions = await repository.GetSessionsAsync(cancellationToken).ConfigureAwait(false);
        DateTime now = Now();

        ChatSessionDTO? untouched = sessions.FirstOrDefault(s => !s.HasConversation());
        if (untouched is not null && topic is null)
        {
            return new ChatTurnResult(untouched, [], null);
        }

        // An untouched chat holds only the companion's greeting: a chat on a topic replaces it, so the two openings do not mix.
        if (untouched is not null)
        {
            await repository.DeleteSessionAsync(untouched.Id, cancellationToken).ConfigureAwait(false);
        }

        ChatSessionDTO? previous = sessions.FirstOrDefault(s =>
            !string.IsNullOrWhiteSpace(s.Emotion) && s.Emotion != nameof(CompanionEmotion.Unknown) && s.MessageCount >= 2);
            if (previous is not null && CompanionState.Deserialize(previous.StateJson).SituationResolved)
            {
                previous = null;
            }

        long id = await repository.CreateSessionAsync(DefaultTitle(), now, cancellationToken).ConfigureAwait(false);
        try
        {
            ChatSessionDTO session = (await repository.GetSessionAsync(id, cancellationToken).ConfigureAwait(false))!;
            IReadOnlyDictionary<string, string> memory = await repository.GetMemoryAsync(cancellationToken).ConfigureAwait(false);
            CompanionDialogue dialogue = await DialogueAsync(
                cancellationToken,
                includeTodayMood: true,
                techniqueTryCounts: PracticeTryCounts(memory)).ConfigureAwait(false);
            CompanionState opening = WithMemory(new CompanionState(), memory);
            // A chat on a topic starts with that topic: the step decided last time waits for an ordinary chat.
            CompanionReply reply = topic is not null
                ? dialogue.OpenTopic(opening, topic)
                : dialogue.Open(WithOpeningPlan(opening, memory, now), previous);
            IReadOnlyList<ChatMessageDTO> added = await StoreAsync(session, reply.State, CompanionMessages(session, reply, now), [], cancellationToken).ConfigureAwait(false);

            return new ChatTurnResult(session, added, null);
        }
        catch
        {
            // Session creation precedes greeting generation. Do not leave a blank row that the next open would mistake for a valid chat.
            await repository.DeleteSessionAsync(id, CancellationToken.None).ConfigureAwait(false);
            throw;
        }
    }

    public Task<IReadOnlyList<ChatSessionDTO>> GetChatsAsync(CancellationToken cancellationToken = default) =>
        repository.GetSessionsAsync(cancellationToken);

    public async Task<ChatSessionDTO?> GetLastChatAsync(CancellationToken cancellationToken = default) =>
        (await repository.GetSessionsAsync(cancellationToken).ConfigureAwait(false))
            .FirstOrDefault(s => s.HasConversation());

    public async Task<ChatSessionDTO?> GetChatAsync(long sessionId, CancellationToken cancellationToken = default)
    {
        ChatSessionDTO? session = await repository.GetSessionAsync(sessionId, cancellationToken).ConfigureAwait(false);
        await ValidateOpeningPlanAsync(session, cancellationToken).ConfigureAwait(false);
        return session;
    }

    public async Task<ChatOpeningSnapshot> GetOpeningSnapshotAsync(long sessionId, int pageSize, CancellationToken cancellationToken = default)
    {
        ChatOpeningSnapshot snapshot = await repository.GetOpeningSnapshotAsync(sessionId, pageSize, cancellationToken).ConfigureAwait(false);
        await ValidateOpeningPlanAsync(snapshot.Session, cancellationToken).ConfigureAwait(false);
        return snapshot;
    }

    private async Task ValidateOpeningPlanAsync(ChatSessionDTO? session, CancellationToken cancellationToken)
    {
        if (session is not null && CompanionState.Deserialize(session.StateJson) is { OpenPlan: not null } state)
        {
            IReadOnlyDictionary<string, string> memory = await repository.GetMemoryAsync(cancellationToken).ConfigureAwait(false);
            session.StateJson = ValidateOpeningPlan(state, memory, session.CreatedAt, Now()).Serialize();
        }
    }

    public Task<IReadOnlyList<ChatMessageDTO>> GetMessagesAsync(long sessionId, CancellationToken cancellationToken = default) =>
        repository.GetMessagesAsync(sessionId, cancellationToken);

    public Task<ChatMessagePage> GetMessagesPageAsync(
        long sessionId,
        long? beforeMessageId,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        repository.GetMessagesPageAsync(sessionId, beforeMessageId, pageSize, cancellationToken);

    public Task<ChatTurnResult> SendTextAsync(long sessionId, string text, CancellationToken cancellationToken = default)
    {
        string capitalized = ChatText.Capitalize(text);
        return WithMutationResultLeaseAsync(() => TakeTurnAsync(sessionId, capitalized, new CompanionInput.FreeText(capitalized), cancellationToken));
    }

    public Task<ChatTurnResult> SendQuickReplyAsync(long sessionId, ChatQuickReply reply, CancellationToken cancellationToken = default) =>
        WithMutationResultLeaseAsync(() => TakeTurnAsync(sessionId, reply.Label, new CompanionInput.QuickReply(reply), cancellationToken));

    public Task<ChatTurnResult> SendThoughtRecordAsync(long sessionId, CompanionInput.ThoughtRecord record, CancellationToken cancellationToken = default) =>
        WithMutationResultLeaseAsync(() => TakeTurnAsync(sessionId, record.Format(language.IsEnglish), record, cancellationToken));

    public Task<ChatTurnResult?> CompletePracticeFollowUpAsync(long sessionId, Guid launchId, CancellationToken cancellationToken = default) =>
        WithMutationResultLeaseAsync(() => RunPracticeFollowUpAsync(sessionId, launchId, cancellationToken));

    private async Task<ChatTurnResult?> RunPracticeFollowUpAsync(long sessionId, Guid launchId, CancellationToken cancellationToken)
    {
        // The shared memory gate already serializes same-chat turns; a separate per-session gate would accumulate forever.
        await _memoryGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await CheckPracticeFollowUpCoreAsync(sessionId, launchId, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _memoryGate.Release();
        }
    }

    private async Task<ChatTurnResult?> CheckPracticeFollowUpCoreAsync(long sessionId, Guid launchId, CancellationToken cancellationToken)
    {
        ChatSessionDTO? session = await repository.GetSessionAsync(sessionId, cancellationToken).ConfigureAwait(false);
        if (session is null)
        {
            return null;
        }

        CompanionState state = CompanionState.Deserialize(session.StateJson);
        if (state.PendingPractice is null || launchId == Guid.Empty || state.PendingPracticeLaunchId != launchId)
        {
            return null;
        }

        DateTime now = Now();
        CompanionDialogue dialogue = await DialogueAsync(cancellationToken).ConfigureAwait(false);
        CompanionReply reply = dialogue.FollowUpAfterPractice(state);
        CompanionState updated = ApplyReply(session, state, reply, now, firstText: null);
        IReadOnlyList<ChatMessageDTO> added = await StoreAsync(session, updated, CompanionMessages(session, reply, now), [], cancellationToken).ConfigureAwait(false);
        return new ChatTurnResult(session, added, null);
    }

    public Task RenameAsync(long sessionId, string title, CancellationToken cancellationToken = default) =>
        WithMutationLeaseAsync(() => RenameCoreAsync(sessionId, title, cancellationToken));

    private async Task RenameCoreAsync(long sessionId, string title, CancellationToken cancellationToken)
    {
        await _memoryGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ChatSessionDTO? session = await repository.GetSessionAsync(sessionId, cancellationToken).ConfigureAwait(false);
            string trimmed = title.Trim();
            if (session is null || trimmed.Length == 0)
            {
                return;
            }

            CompanionState before = CompanionState.Deserialize(session.StateJson);
            DateTime dialogueAt = before.DialogueChangedAtUtc ?? session.LastMessageAt ?? session.UpdatedAt;
            session.Title = trimmed.Length > MaxTitleLength ? trimmed[..MaxTitleLength] : trimmed;
            DateTime now = Now();
            AdvanceRevision(session, now);
            session.StateJson = (before with
            {
                HasManualTitle = true,
                ManualTitleChangedAtUtc = session.UpdatedAt,
                DialogueChangedAtUtc = dialogueAt
            }).Serialize();
            await repository.UpdateSessionAsync(session, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _memoryGate.Release();
        }
    }

    public Task DeleteAsync(long sessionId, CancellationToken cancellationToken = default) =>
        WithMutationLeaseAsync(() => DeleteCoreAsync(sessionId, cancellationToken));

    private async Task DeleteCoreAsync(long sessionId, CancellationToken cancellationToken)
    {
        await _memoryGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await repository.DeleteSessionAsync(sessionId, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _memoryGate.Release();
        }
    }

    public async Task<CompanionProfile> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        // Independent reads. (Database access is queued one operation at a time, so this is for clarity, not speed.)
        Task<IReadOnlyList<ChatSessionDTO>> sessionsTask = repository.GetSessionsAsync(cancellationToken);
        Task<IReadOnlyDictionary<string, string>> memoryTask = repository.GetMemoryAsync(cancellationToken);
        await Task.WhenAll(sessionsTask, memoryTask).ConfigureAwait(false);
        return ChatStatistics.Compute(await sessionsTask.ConfigureAwait(false), await memoryTask.ConfigureAwait(false), Now(), time.LocalTimeZone);
    }

    public Task SetUserNameAsync(string? name, CancellationToken cancellationToken = default) =>
        WithMutationLeaseAsync(() => SetUserNameCoreAsync(name, cancellationToken));

    private async Task SetUserNameCoreAsync(string? name, CancellationToken cancellationToken)
    {
        string trimmed = (name ?? string.Empty).Trim();
        await _memoryGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (trimmed.Length == 0)
            {
                await repository.DeleteMemoryAsync(ChatMemoryKeys.Name, cancellationToken).ConfigureAwait(false);
                return;
            }

            await repository.SetMemoryAsync(ChatMemoryKeys.Name, trimmed.Length > MaxNameLength ? trimmed[..MaxNameLength] : trimmed, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _memoryGate.Release();
        }
    }

    public Task DeleteAllChatsAsync(CancellationToken cancellationToken = default) =>
        WithMutationLeaseAsync(() => DeleteAllChatsCoreAsync(cancellationToken));

    private async Task DeleteAllChatsCoreAsync(CancellationToken cancellationToken)
    {
        await _memoryGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            IReadOnlyDictionary<string, string> memory = await repository.GetMemoryAsync(cancellationToken).ConfigureAwait(false);
            string[] retainedMemoryKeys = memory.Keys.Where(ChatMemoryKeys.OutlivesChats).ToArray();
            await repository.DeleteAllChatsAndMemoryExceptAsync(retainedMemoryKeys, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _memoryGate.Release();
        }
    }

    public Task ForgetMemoryAsync(CancellationToken cancellationToken = default) =>
        WithMutationLeaseAsync(() => ForgetMemoryCoreAsync(cancellationToken));

    private async Task ForgetMemoryCoreAsync(CancellationToken cancellationToken)
    {
        await _memoryGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await repository.ClearMemoryAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _memoryGate.Release();
        }
    }

    /// <summary>
    /// Builds a dialogue engine with everything it might reference ready in advance: the quote catalog (cached after the
    /// first load), a recent stress self-assessment if there is one, and — only when opening a chat, since nowhere else
    /// needs it — today's journal entry if it was a low one.
    /// </summary>
    private async Task<CompanionDialogue> DialogueAsync(
        CancellationToken cancellationToken,
        bool includeTodayMood = false,
        long? currentSessionId = null,
        IReadOnlyDictionary<string, int>? earlierTopicChats = null,
        IReadOnlyDictionary<TechniqueId, int>? techniqueTryCounts = null)
    {
        // Heavy days that keep coming back are measured: earlier chats of two weeks that ended at 7 or more, and the questionnaires already taken.
        DateTime now = Now();
        DateTime since = now - HeavyWindow;
        Task<int> heavyTask = ReadOptionalAsync("high-tension history",
            () => repository.CountHighTensionSessionsAsync(since, now, currentSessionId, HeavyTension, cancellationToken), 0, cancellationToken);

        Task<IReadOnlyDictionary<string, TestResultDTO>> takenTask = ReadOptionalAsync("questionnaires",
            () => progress.GetLatestTestResultsAsync(["phq9", "gad7", "pcl5"], cancellationToken),
            new Dictionary<string, TestResultDTO>(), cancellationToken);
        Task<IReadOnlyList<QuotSeed>> quotesTask = ReadOptionalAsync("quotes",
            () => quotes.LoadAllAsync(cancellationToken), [], cancellationToken);
        Task<TestResultDTO?> stressTestTask = ReadOptionalAsync("stress test",
            () => progress.GetLatestTestResultAsync(CompanionResourceContent.StressTestId, cancellationToken), null, cancellationToken);
        Task<IReadOnlyList<MoodEntryDTO>> moodsTask = includeTodayMood
            ? ReadOptionalAsync("recent mood", () => progress.GetRecentMoodsAsync(3, cancellationToken), [], cancellationToken)
            : Task.FromResult<IReadOnlyList<MoodEntryDTO>>([]);
        await Task.WhenAll(takenTask, quotesTask, stressTestTask, moodsTask, heavyTask).ConfigureAwait(false);
        IReadOnlyDictionary<string, TestResultDTO> taken = await takenTask.ConfigureAwait(false);
        IReadOnlyList<QuotSeed> availableQuotes = await quotesTask.ConfigureAwait(false);
        TestResultDTO? latestStressTest = await stressTestTask.ConfigureAwait(false);
        IReadOnlyList<MoodEntryDTO> recentMoods = await moodsTask.ConfigureAwait(false);
        HashSet<string> recentlyTaken = [.. taken.Where(pair => pair.Value.CompletedAt >= since && pair.Value.CompletedAt <= now).Select(pair => pair.Key)];

        TestResultDTO? stressTest = latestStressTest is { } result
            && result.CompletedAt <= now
            && (now - result.CompletedAt).TotalDays <= StressTestRelevantDays
            ? result
            : null;
        MoodEntryDTO? todayLowMood = recentMoods.FirstOrDefault(m => m.MoodLevel <= LowMoodLevel && IsLocalToday(m.RecordedAt, now));

        return new(
            analyzer,
            crisisDetector,
            language.IsEnglish,
            time: time,
            quotes: availableQuotes,
            todayLowMood: todayLowMood,
            recentStressTest: stressTest,
            emotionGuesser: emotionGuesser,
            recentHeavyChats: await heavyTask.ConfigureAwait(false),
            recentlyTakenTests: recentlyTaken,
            earlierTopicChats: earlierTopicChats,
            techniqueTryCounts: techniqueTryCounts);
    }

    private async Task<T> ReadOptionalAsync<T>(string source, Func<Task<T>> read, T fallback, CancellationToken cancellationToken)
    {
        try
        {
            return await read().ConfigureAwait(false);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            logger?.LogWarning("Chat context source {Source} unavailable ({ErrorType}).", source, error.GetType().Name);
            return fallback;
        }
    }

    private bool IsLocalToday(DateTime recordedAtUtc, DateTime nowUtc)
    {
        TimeZoneInfo zone = time.LocalTimeZone;
        DateOnly recordedDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(recordedAtUtc, DateTimeKind.Utc), zone));
        DateOnly today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc), zone));
        return recordedDay == today;
    }

    private async Task<T> WithMutationResultLeaseAsync<T>(Func<Task<T>> operation)
    {
        using MutationLease lease = AcquireMutationLease();
        return await operation().ConfigureAwait(false);
    }

    private async Task WithMutationLeaseAsync(Func<Task> operation)
    {
        using MutationLease lease = AcquireMutationLease();
        await operation().ConfigureAwait(false);
    }

    private MutationLease AcquireMutationLease()
    {
        lock (_mutationSync)
        {
            if (_eraseInProgress)
            {
                throw new OperationCanceledException("Chat data is being erased.");
            }

            _activeMutations++;
            return new MutationLease(this);
        }
    }

    private void ReleaseMutationLease()
    {
        lock (_mutationSync)
        {
            _activeMutations--;
            if (_eraseInProgress && _activeMutations == 0)
            {
                _mutationsDrained?.TrySetResult();
            }
        }
    }

    private DateTime Now() => time.GetUtcNow().UtcDateTime;

    private string DefaultTitle() => language.IsEnglish ? EnglishDefaultTitle : RussianDefaultTitle;

    private const string EnglishDefaultTitle = "New chat";
    private const string RussianDefaultTitle = "Новый чат";

    private sealed class MutationLease(ChatService owner) : IDisposable
    {
        private ChatService? _owner = owner;

        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.ReleaseMutationLease();
    }

    /// <summary>The name a chat has until its feeling or the person names it, in either language it was created in.</summary>
    public static bool HasDefaultTitle(string title) => title is EnglishDefaultTitle or RussianDefaultTitle;
}
