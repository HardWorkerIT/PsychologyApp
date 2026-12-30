using System.Collections.ObjectModel;
using System.Windows.Input;
using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Shared.ViewModels;

namespace PsychologyApp.Presentation.Pages.Chat.Conversation;

/// <param name="TimeText">Clock time shown inside the bubble.</param>
/// <param name="DateText">Set on the first message of a day: the divider shown above it ("Today", "21 September").</param>
/// <param name="StartsGroup">First bubble of a run from the same sender: gets more space above it, like in real messengers.</param>
public sealed record ChatBubble(string Text, bool IsUser, string TimeText, string? DateText = null, bool StartsGroup = true)
{
    public LayoutOptions Alignment => IsUser ? LayoutOptions.End : LayoutOptions.Start;

    public long? MessageId { get; init; }

    public DateTime CreatedUtc { get; init; }
    public ICommand? CrisisHelpCommand { get; init; }
    public bool HasCrisisHelp => CrisisHelpCommand is not null;
    public string CrisisHelpText => AppStrings.CrisisHubTitle;

    /// <summary>True for a message that has just arrived: the page slides it in once, then clears the flag. History is never animated.</summary>
    public bool Animate { get; set; }

    public bool HasDate => DateText is not null;

    public Thickness OuterMargin => new(0, StartsGroup ? 10 : 2, 0, 0);
}

/// <summary>A suggestion chip under the last companion message. Carries its own command so the template needs no ancestor binding.</summary>
public sealed record QuickReplyItem(ChatQuickReply Reply, ICommand Command)
{
    public string Label => Reply.Label;

    /// <summary>A practice offer is the main step of the message: it is drawn filled, the other chips stay outlined.</summary>
    public bool IsPractice => Reply.Kind == ChatQuickReplyKinds.Practice;
}

/// <summary>One conversation in the messenger. Every message is persisted by <see cref="IChatService"/> before it is shown, so leaving the page never loses anything.</summary>
public sealed class ChatViewModel : BaseViewModel
{
    private const int MinTypingDelayMs = 250;
    private const int MaxTypingDelayMs = 1100;
    private const int PerCharacterDelayMs = 8;
    private const int HandOverDelayMs = 500;
    private const int HistoryPageSize = 100;

    private readonly IChatService _chat;
    private readonly ICrisisDetector _crisisDetector;
    private readonly IChatLanguageProvider _language;
    private readonly TimeProvider _time;
    private readonly CancellationTokenSource _lifetime = new();

    private long? _sessionId;
    private CompanionState? _companionState;
    private Guid? _completedPracticeLaunch;

    /// <summary>A chat opened on a topic (trauma, from its articles) starts with that topic's choices instead of a plain greeting.</summary>
    private readonly string? _topic;

    /// <summary>Words picked on the empty chat list; sent once, as the person's first message, when the new chat has loaded.</summary>
    private string? _opener;
    private CompanionInput.ThoughtRecord? _thoughtRecord;
    private bool _thoughtRecordOffered;
    private Task? _loading;
    private bool _isLoading = true;
    private bool _busy;
    private string _title = string.Empty;
    private string _draftText = string.Empty;
    private bool _isTyping;
    private bool _isComposerFocused;
    private bool _hasOlderMessages;
    private bool _isLoadingOlder;
    private bool _isOlderMessagesLoadFailed;
    private bool _isInitialLoadFailed;
    private long? _oldestLoadedMessageId;
    private DateTime? _lastCreatedUtc;
    private bool? _lastWasUser;

    public ChatViewModel(
        IChatService chat,
        INavigationService navigationService,
        IChatLanguageProvider language,
        TimeProvider time,
        long? sessionId,
        PsychologyApp.Presentation.Shared.Services.Dialogs.IDialogService dialogs,
        ICrisisDetector crisisDetector,
        string? topic = null,
        string? opener = null,
        CompanionInput.ThoughtRecord? thoughtRecord = null)
    {
        _topic = topic;
        _opener = string.IsNullOrWhiteSpace(opener) ? null : opener;
        _thoughtRecord = thoughtRecord;
        ModuleName = AppStrings.ChatsTitle;
        PageName = AppStrings.ChatHeroTitle;
        _chat = chat;
        _crisisDetector = crisisDetector;
        _language = language;
        _time = time;
        _sessionId = sessionId;
        _title = AppStrings.ChatProfileTitle;

        BindNavigation(navigationService);
        BackCommand = new AsyncCommand(() => ConfirmBackAsync(dialogs));
        OpenCrisisHelpCommand = new AsyncCommand(OpenCrisisHelpAsync);
        // The header of an open chat leads to that chat's page; before the chat exists there is only the companion to show.
        OpenProfileCommand = new AsyncCommand(() => _sessionId is { } id
            ? NavigationService!.GoToChatInfoAsync(id)
            : NavigationService!.GoToCompanionProfileAsync());
        SendCommand = new Command(() => Run(SendDraftAsync));
        _actionsCommand = new Command(() =>
        {
            if (ComposerActions is not null)
            {
                Run(() => PickActionAsync(dialogs));
            }
        });
        QuickReplyCommand = new Command<ChatQuickReply>(reply =>
        {
            // A tap can arrive after the prompt has changed. The slider creates its own reply.
            if (reply is not null && _replyOptions.FirstOrDefault(option =>
                option == reply || (option.Kind == ChatQuickReplyKinds.Rating
                    && reply.Kind == option.Kind && reply.Payload == option.Payload)) is { } current)
            {
                Run(() => SendQuickReplyAsync(current));
            }
        });
        LoadOlderMessagesCommand = new AsyncCommand(RetryOlderMessagesAsync);
        RetryInitialLoadCommand = new AsyncCommand(RetryInitialLoadAsync);
    }

    public RangeObservableCollection<ChatBubble> Messages { get; } = [];

    public ObservableCollection<QuickReplyItem> QuickReplies { get; } = [];

    public ICommand BackCommand { get; }
    private ICommand OpenCrisisHelpCommand { get; }
    public ICommand OpenProfileCommand { get; }
    public ICommand SendCommand { get; }
    private readonly ICommand _actionsCommand;
    public ICommand? ComposerActions => HasLoaded && !_busy && _sessionId is not null && string.IsNullOrEmpty(DraftText)
        && !IsRatingMode && _companionState?.Protocol is null && Messages.LastOrDefault(m => !m.IsUser)?.HasCrisisHelp != true
        && _companionState?.LastQuestionId?.StartsWith("role:", StringComparison.Ordinal) != true
        && _companionState?.LastQuestionId?.StartsWith("chain-", StringComparison.Ordinal) != true
        ? _actionsCommand : null;
    public ICommand QuickReplyCommand { get; }
    public ICommand LoadOlderMessagesCommand { get; }
    public ICommand RetryInitialLoadCommand { get; }

    internal event EventHandler? TechniqueNavigationStarting;

    public string Title
    {
        get => _title;
        private set
        {
            if (SetProperty(ref _title, value))
            {
                OnPropertyChanged(nameof(StatusText));
            }
        }
    }

    public string DraftText
    {
        get => _draftText;
        set
        {
            if (SetProperty(ref _draftText, value))
            {
                OnPropertyChanged(nameof(CanSend));
                OnPropertyChanged(nameof(ComposerActions));
            }
        }
    }

    internal async Task ConfirmBackAsync(PsychologyApp.Presentation.Shared.Services.Dialogs.IDialogService dialogs)
    {
        if (IsPersistingDraft)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(DraftText)
            || await dialogs.AskSheetAsync(AppStrings.ChatDiscardDraftTitle, AppStrings.ChatDiscardDraftBody,
                AppStrings.ChatDiscardDraftAccept, AppStrings.Cancel, isDestructive: true))
        {
            await GoBackAsync();
        }
    }

    public bool IsTyping
    {
        get => _isTyping;
        private set
        {
            if (SetProperty(ref _isTyping, value))
            {
                OnPropertyChanged(nameof(StatusText));
            }
        }
    }

    private IReadOnlyList<ChatQuickReply> _replyOptions = [];
    public bool HasQuickReplies => IsRatingMode || QuickReplies.Count > 0;
    public bool HasOlderMessages
    {
        get => _hasOlderMessages;
        private set => SetProperty(ref _hasOlderMessages, value);
    }

    public bool IsLoadingOlderMessages
    {
        get => _isLoadingOlder;
        private set => SetProperty(ref _isLoadingOlder, value);
    }

    public bool IsOlderMessagesLoadFailed
    {
        get => _isOlderMessagesLoadFailed;
        private set => SetProperty(ref _isOlderMessagesLoadFailed, value);
    }

    public bool IsInitialLoadFailed
    {
        get => _isInitialLoadFailed;
        private set
        {
            if (SetProperty(ref _isInitialLoadFailed, value))
            {
                OnPropertyChanged(nameof(HasLoaded));
                OnPropertyChanged(nameof(ComposerActions));
            }
        }
    }

    /// <summary>The reply is the 0..10 tension question: one slider is shown instead of eleven chips.</summary>
    public bool IsRatingMode { get; private set; }
    public bool IsGuidedRating => IsRatingMode && QuickReplies.Count > 0;

    public bool ShowChips => QuickReplies.Count > 0;

    /// <summary>Choices give the conversation more room while the person is typing; they return as soon as the editor closes.</summary>
    public bool ShowQuickReplies => ShowChips && !_isComposerFocused;

    public bool ShowTensionPicker => IsRatingMode && !_isComposerFocused;

    public bool ShowReplyOptionsToggle => _isComposerFocused && (ShowChips || IsRatingMode);

    public string ReplyOptionsText => AppStrings.ChatShowReplyOptions;

    internal void SetComposerFocused(bool focused)
    {
        if (_isComposerFocused == focused)
        {
            return;
        }

        _isComposerFocused = focused;
        OnPropertyChanged(nameof(ShowQuickReplies));
        OnPropertyChanged(nameof(ShowTensionPicker));
        OnPropertyChanged(nameof(ShowReplyOptionsToggle));
    }

    /// <summary>The tension the person gave last in this chat, so the slider can show "was 8 -> now 5" after a practice.</summary>
    public int? RatingReference { get; private set; }

    /// <summary>True only after the first session and history load has succeeded.</summary>
    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                OnPropertyChanged(nameof(HasLoaded));
                OnPropertyChanged(nameof(ComposerActions));
            }
        }
    }

    public bool HasLoaded => !IsLoading && !IsInitialLoadFailed;
    public string LoadingText => AppStrings.ChatLoadingText;

    /// <summary>The send button is available only when there is a draft and the companion is ready for another turn.</summary>
    public bool CanSend => !_busy && !string.IsNullOrWhiteSpace(_draftText);

    /// <summary>Subtitle under the chat name: "typing..." while the companion answers, otherwise a privacy reminder.</summary>
    /// <summary>Under the companion's own name the status is only "offline"; under a chat's name it says whose chat it is.</summary>
    private bool _isPersistingDraft;
    private bool IsPersistingDraft
    {
        get => _isPersistingDraft;
        set
        {
            if (_isPersistingDraft != value)
            {
                _isPersistingDraft = value;
                OnPropertyChanged(nameof(StatusText));
            }
        }
    }

    public string StatusText => IsPersistingDraft ? AppStrings.Saving : IsTyping
        ? AppStrings.DialogueTyping
        : Title == AppStrings.ChatProfileTitle ? AppStrings.ChatStatusOffline : AppStrings.ChatStatusIdle;

    /// <summary>
    /// A chat not named yet shows the companion's name: "New chat" said nothing about who is on the other side. The chat's own
    /// name takes over once its feeling is heard or the person names it.
    /// </summary>
    private static string HeaderTitle(string title) => ChatService.HasDefaultTitle(title) ? AppStrings.ChatProfileTitle : title;

    public string OpenProfileText => AppStrings.ChatProfileOpen;
    public string Placeholder => AppStrings.ChatInputPlaceholder;
    public string SendText => AppStrings.Send;
    public string TypingText => AppStrings.DialogueTyping;
    public string ScrollToNewestText => AppStrings.ChatScrollToNewest;
    public string ScrollToOldestText => AppStrings.ChatScrollToOldest;
    public string OlderMessagesLoadFailedText => AppStrings.LoadFailed;
    public string RetryOlderMessagesText => AppStrings.RetryQuestion;

    /// <summary>Loads the history (or starts a new chat) once; safe to call on every appearing, also concurrently. A failed load can be retried.</summary>
    public async Task LoadAsync()
    {
        Task load = _loading ??= LoadCoreAsync();
        try
        {
            await load;
            IsInitialLoadFailed = false;
        }
        catch
        {
            _loading = null;
            IsInitialLoadFailed = true;
            throw;
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LoadCoreAsync()
    {
        long id = _sessionId ?? (await Task.Run(() => _topic is { } topic
            ? _chat.StartTopicChatAsync(topic, _lifetime.Token)
            : _chat.StartNewChatAsync(_lifetime.Token))).Session.Id;
        // Keep the new id even if reading its history fails, so retry does not create another empty chat.
        _sessionId = id;

        ChatOpeningSnapshot snapshot = await _chat.GetOpeningSnapshotAsync(id, HistoryPageSize, _lifetime.Token);
        ChatSessionDTO? session = snapshot.Session;
        if (session is null)
        {
            throw new InvalidOperationException("The chat session could not be loaded.");
        }

        ChatMessagePage history = snapshot.History;

        // Visible history changes only after both the session and its first page have loaded.
        Title = HeaderTitle(session.Title);
        _companionState = CompanionState.Deserialize(session.StateJson);
        Messages.AddRange(history.Messages.Select(m => CreateBubble(m, animate: false)).ToList());
        _oldestLoadedMessageId = history.Messages.FirstOrDefault()?.Id;
        HasOlderMessages = history.HasOlderMessages;

        ChatMessageDTO? last = history.Messages.LastOrDefault();
        bool hasOpenPlan = _companionState.OpenPlan is not null;
        SetQuickReplies(last is not null && _companionState.CanUseQuickReplies(last)
            ? last.QuickReplies.Where(reply => hasOpenPlan
                || reply.Payload?.StartsWith("plan:", StringComparison.Ordinal) != true).ToArray()
            : []);
    }

    public async Task LoadOlderMessagesAsync()
    {
        if (!HasOlderMessages || IsLoadingOlderMessages || IsOlderMessagesLoadFailed
            || _sessionId is not { } sessionId || _oldestLoadedMessageId is not { } beforeMessageId)
        {
            return;
        }

        IsLoadingOlderMessages = true;
        try
        {
            ChatMessagePage page = await LoadMessagePageAsync(sessionId, beforeMessageId, _lifetime.Token);
            if (_lifetime.IsCancellationRequested || page.Messages.Count == 0)
            {
                HasOlderMessages = page.Messages.Count > 0 && page.HasOlderMessages;
                return;
            }

            // Build the older page without assuming a predecessor, then repair the one grouping boundary with the loaded page.
            DateTime? newestCreatedUtc = _lastCreatedUtc;
            bool? newestWasUser = _lastWasUser;
            _lastCreatedUtc = null;
            _lastWasUser = null;
            List<ChatBubble> older = page.Messages
                .Select(message => CreateBubble(message, animate: false))
                .ToList();
            _lastCreatedUtc = newestCreatedUtc;
            _lastWasUser = newestWasUser;

            ChatBubble existingOldest = Messages[0];
            ChatBubble olderLast = older[^1];
            bool newDay = !ChatTimeFormatter.SameDay(olderLast.CreatedUtc, existingOldest.CreatedUtc);
            ChatBubble correctedOldest = existingOldest with
            {
                DateText = newDay ? ChatTimeFormatter.DayLabel(existingOldest.CreatedUtc, Now(), _language.IsEnglish) : null,
                StartsGroup = newDay || olderLast.IsUser != existingOldest.IsUser
            };
            Messages.InsertRangeAndReplace(0, older, older.Count, correctedOldest);
            _oldestLoadedMessageId = page.Messages[0].Id;
            HasOlderMessages = page.HasOlderMessages;
            IsOlderMessagesLoadFailed = false;
        }
        catch (OperationCanceledException)
        {
            // The page was unloaded while the older page was being read.
        }
        catch (Exception loadError)
        {
            BestEffort.Report(loadError);
            IsOlderMessagesLoadFailed = true;
        }
        finally
        {
            IsLoadingOlderMessages = false;
        }
    }

    private async Task<ChatMessagePage> LoadMessagePageAsync(long sessionId, long? beforeMessageId, CancellationToken cancellationToken)
    {
        Task<ChatMessagePage>? paged = _chat.GetMessagesPageAsync(sessionId, beforeMessageId, HistoryPageSize, cancellationToken);
        if (paged is not null)
        {
            ChatMessagePage? page = await paged;
            if (page is not null)
            {
                return page;
            }
        }

        // Older test doubles and third-party hosts that have not implemented paging retain the original API behavior.
        IReadOnlyList<ChatMessageDTO> all = await _chat.GetMessagesAsync(sessionId, cancellationToken);
        return ChatMessagePage.FromHistory(all, beforeMessageId, HistoryPageSize);
    }

    private async Task RetryOlderMessagesAsync()
    {
        if (!IsOlderMessagesLoadFailed || IsLoadingOlderMessages)
        {
            return;
        }

        IsOlderMessagesLoadFailed = false;
        await LoadOlderMessagesAsync();
    }

    private async Task RetryInitialLoadAsync()
    {
        if (!IsInitialLoadFailed || _busy || _lifetime.IsCancellationRequested)
        {
            return;
        }

        IsInitialLoadFailed = false;
        IsLoading = true;
        await OnAppearedAsync();
    }

    /// <summary>Called whenever the page appears: after a practice is finished the companion asks how the person feels.</summary>
    public async Task OnAppearedAsync()
    {
        if (_busy)
        {
            return;
        }

        SetBusy(true);
        try
        {
            try
            {
                await LoadAsync();
            }
            catch (Exception loadError) when (loadError is not OperationCanceledException)
            {
                BestEffort.Report(loadError);
                return;
            }

            if (_sessionId is not { } id)
            {
                return;
            }

            if (!_thoughtRecordOffered && _thoughtRecord is { } record && !_lifetime.IsCancellationRequested)
            {
                _thoughtRecordOffered = true;
                DraftText = record.Format(_language.IsEnglish);
                await RunGuardedAsync(SendDraftAsync);
                return;
            }

            // The same path as a typed message, so the crisis check and the engine read it as the person's own words.
            if (_opener is { } opener && !_lifetime.IsCancellationRequested)
            {
                _opener = null;
                DraftText = opener;
                await RunGuardedAsync(SendDraftAsync);
                return;
            }

            try
            {
                if (_completedPracticeLaunch is not { } launchId)
                {
                    return;
                }

                ChatTurnResult? followUp = await Task.Run(() => _chat.CompletePracticeFollowUpAsync(id, launchId, _lifetime.Token));
                _completedPracticeLaunch = null;
                if (followUp is not null)
                {
                    Title = HeaderTitle(followUp.Session.Title);
                    _companionState = CompanionState.Deserialize(followUp.Session.StateJson);
                    await RevealAsync(followUp.NewMessages);
                }
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                IsTyping = false;
                BestEffort.Report(error);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <summary>Stops pending typing delays when the page is unloaded. Nothing is lost: messages are already stored.</summary>
    public void Close() => _lifetime.Cancel();

    protected override void RefreshLocalizedProperties() =>
        Notify(nameof(Placeholder), nameof(SendText), nameof(TypingText), nameof(StatusText), nameof(OpenProfileText),
            nameof(LoadingText), nameof(ScrollToNewestText), nameof(ScrollToOldestText),
            nameof(OlderMessagesLoadFailedText), nameof(RetryOlderMessagesText));

    private void Run(Func<Task> action)
    {
        if (_lifetime.IsCancellationRequested || _busy || _sessionId is null || !HasLoaded)
        {
            return;
        }

        SetBusy(true);
        RunGuardedAsync(action).FireAndForget();
    }

    private void SetBusy(bool isBusy)
    {
        if (_busy == isBusy)
        {
            return;
        }

        _busy = isBusy;
        OnPropertyChanged(nameof(CanSend));
        OnPropertyChanged(nameof(ComposerActions));
    }

    private async Task RunGuardedAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
            // Page closed while the companion was "typing".
        }
        catch (Exception ex)
        {
            IsTyping = false;
            AsyncCommandExtensions.DefaultErrorHandler?.Invoke(ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task PickActionAsync(IDialogService dialogs)
    {
        DialogOptionItem[] options =
        [
            new("route:menu", AppStrings.ChatToolsRoute),
            new("protocol:think", AppStrings.ChatToolsThought),
            new("route:talk", AppStrings.ChatToolsTalk),
            new("route:week", AppStrings.ChatToolsWeek)
        ];
        var choice = await dialogs.PickOptionStepAsync(AppStrings.ChatTools, options, AppStrings.Cancel);
        if (!_lifetime.IsCancellationRequested && string.IsNullOrEmpty(DraftText)
            && options.FirstOrDefault(o => o.Value == choice.Value) is { } selected)
        {
            await SendQuickReplyAsync(new ChatQuickReply(ChatQuickReplyKinds.Act, selected.Title, selected.Value));
        }
    }

    private Task SendDraftAsync()
    {
        string draft = DraftText;
        if (_thoughtRecord is { } record && draft == record.Format(_language.IsEnglish))
        {
            return SendThoughtRecordAsync(record, draft);
        }

        string text = ChatText.Capitalize(draft);
        if (text.Length == 0)
        {
            return Task.CompletedTask;
        }

        return TakeTurnAsync(text, new CompanionInput.FreeText(text),
            () => _chat.SendTextAsync(_sessionId!.Value, text, CancellationToken.None), draft);
    }

    private async Task SendThoughtRecordAsync(CompanionInput.ThoughtRecord record, string draft)
    {
        await TakeTurnAsync(draft, record,
            () => _chat.SendThoughtRecordAsync(_sessionId!.Value, record, CancellationToken.None), draft);
        if (DraftText != draft)
        {
            _thoughtRecord = null;
        }
    }

    private async Task SendQuickReplyAsync(ChatQuickReply reply)
    {
        // The value just given is what the next slider shows as "was N".
        int? picked = reply.Kind == ChatQuickReplyKinds.Rating && int.TryParse(reply.Payload, out int value) ? value : null;
        int? previousRating = RatingReference;
        if (!IsGuidedRating)
        {
            RatingReference = picked ?? previousRating;
        }
        try
        {
            await TakeTurnAsync(reply.Label, new CompanionInput.QuickReply(reply),
                () => _chat.SendQuickReplyAsync(_sessionId!.Value, reply, CancellationToken.None));
        }
        catch
        {
            RatingReference = previousRating;
            throw;
        }
    }

    private async Task TakeTurnAsync(
        string userText,
        CompanionInput input,
        Func<Task<ChatTurnResult>> send,
        string? sentDraft = null)
    {
        IReadOnlyList<ChatQuickReply> previousReplies = _replyOptions;
        DateTime? previousCreatedUtc = _lastCreatedUtc;
        bool? previousWasUser = _lastWasUser;
        ChatBubble userBubble = CreateBubble(userText, isUser: true, Now(), animate: true);
        Messages.Add(userBubble);
        SetQuickReplies([]);
        bool isCrisis = CompanionDialogue.IsCrisisInput(_crisisDetector, _language.IsEnglish, input, _companionState, Now());
        ChatBubble? immediateHelp = null;
        IsTyping = !isCrisis;
        if (isCrisis)
        {
            string message = CompanionDialogue.CrisisMessageFor(input, _crisisDetector, _language.IsEnglish) ?? _language.CrisisMessage;
            immediateHelp = CreateBubble(message, isUser: false, Now(),
                animate: false, isCrisisHelp: true);
            Messages.Add(immediateHelp);
            OpenCrisisHelpCommand.Execute(null);
        }

        // The service awaits without ConfigureAwait(false), so understanding the message would run on the UI thread.
        ChatTurnResult result;
        IsPersistingDraft = sentDraft is not null && !isCrisis;
        try
        {
            result = await Task.Run(send);
            if (sentDraft is not null && DraftText == sentDraft)
            {
                DraftText = string.Empty;
            }
        }
        catch (Exception error)
        {
            if (!_lifetime.IsCancellationRequested)
            {
                Messages.Remove(userBubble);
                if (immediateHelp is not null)
                {
                    Messages.Remove(immediateHelp);
                }
                _lastCreatedUtc = previousCreatedUtc;
                _lastWasUser = previousWasUser;
                if (sentDraft is not null && DraftText != sentDraft)
                {
                    DraftText = string.IsNullOrEmpty(DraftText) ? sentDraft : $"{sentDraft}\n{DraftText}";
                }

                if (error is ChatCrisisTurnNotSavedException || isCrisis)
                {
                    IsTyping = false;
                    string response = error is ChatCrisisTurnNotSavedException crisis
                        ? crisis.Reply : _language.CrisisMessage;
                    Messages.Add(CreateBubble(response, isUser: false, Now(), animate: false, isCrisisHelp: true));
                    BestEffort.Report(error);
                    if (!isCrisis)
                    {
                        OpenCrisisHelpCommand.Execute(null);
                    }
                    return;
                }

                SetQuickReplies(previousReplies);
            }

            throw;
        }
        finally
        {
            IsPersistingDraft = false;
        }

        if (_lifetime.IsCancellationRequested)
        {
            return;
        }

        Title = HeaderTitle(result.Session.Title);
        _companionState = CompanionState.Deserialize(result.Session.StateJson);

        if (result.Action?.Kind == DialogueActionKind.OpenCrisisHub)
        {
            if (immediateHelp is null)
            {
                IsTyping = false;
                foreach (ChatMessageDTO message in result.NewMessages.Skip(1))
                {
                    Messages.Add(CreateBubble(message, animate: false, forceCrisisHelp: true));
                }
                OpenCrisisHelpCommand.Execute(null);
            }
            return;
        }

        // NewMessages[0] is the user's own message, which is already on screen.
        await RevealAsync(result.NewMessages.Skip(1).ToList());
        await HandleActionAsync(result.Action);
    }

    private async Task RevealAsync(IReadOnlyList<ChatMessageDTO> companionMessages)
    {
        if (companionMessages.Count == 0)
        {
            IsTyping = false;
            SetQuickReplies([]);
            return;
        }

        long totalCharacters = companionMessages.Sum(message => (long)message.Text.Length);
        int totalTypingDelayMs = (int)Math.Clamp(totalCharacters * PerCharacterDelayMs, MinTypingDelayMs, MaxTypingDelayMs);
        int delayPerMessageMs = (totalTypingDelayMs + companionMessages.Count - 1) / companionMessages.Count;

        foreach (ChatMessageDTO message in companionMessages)
        {
            IsTyping = true;
            await Task.Delay(delayPerMessageMs, _lifetime.Token);
            IsTyping = false;
            Messages.Add(CreateBubble(message, animate: true));
        }

        IsTyping = false;
        SetQuickReplies(companionMessages.LastOrDefault()?.QuickReplies ?? []);
    }

    private async Task HandleActionAsync(DialogueAction? action)
    {
        switch (action)
        {
            case { Kind: DialogueActionKind.StartTechnique, TechniqueId: { } technique }:
                await Task.Delay(HandOverDelayMs, _lifetime.Token);
                TechniqueNavigationStarting?.Invoke(this, EventArgs.Empty);
                if (action.PracticeLaunchId is { } launchId)
                {
                    string? situation = _companionState?.PracticeSituation;
                    if (situation is not null && _crisisDetector.IsCrisis(situation))
                    {
                        situation = null;
                    }

                    await NavigationService!.GoToChatPracticeAsync(technique, () => _completedPracticeLaunch = launchId, situation);
                }
                else
                {
                    await NavigationService!.GoToTechniqueAsync(technique);
                }
                break;

            case { Kind: DialogueActionKind.OpenTests }:
                await Task.Delay(HandOverDelayMs, _lifetime.Token);
                await NavigationService!.GoToTestsTabAsync();
                break;

            case { Kind: DialogueActionKind.OpenSomatic }:
                await Task.Delay(HandOverDelayMs, _lifetime.Token);
                await NavigationService!.GoToArticleAsync(PsychologyApp.Application.Articles.ArticleIds.BodyAndStress);
                break;

            case { Kind: DialogueActionKind.OpenTest, TestId: { } questionnaire }:
                await Task.Delay(HandOverDelayMs, _lifetime.Token);
                await NavigationService!.GoToTestAsync(questionnaire);
                break;

            case { Kind: DialogueActionKind.OpenArticle, ArticleId: { } articleId }:
                await Task.Delay(HandOverDelayMs, _lifetime.Token);
                await NavigationService!.GoToArticleAsync(articleId);
                break;

            case { Kind: DialogueActionKind.OpenCourse, CourseId: { } courseId }:
                await Task.Delay(HandOverDelayMs, _lifetime.Token);
                await NavigationService!.GoToCourseAsync(courseId);
                break;

            case { Kind: DialogueActionKind.OpenPrayers }:
                await Task.Delay(HandOverDelayMs, _lifetime.Token);
                await NavigationService!.GoToPrayersAsync();
                break;

            case { Kind: DialogueActionKind.OpenQuotes }:
                await Task.Delay(HandOverDelayMs, _lifetime.Token);
                await NavigationService!.GoToQuotesAsync();
                break;

            case { Kind: DialogueActionKind.OpenTestHistory, TestId: { } testId }:
                await Task.Delay(HandOverDelayMs, _lifetime.Token);
                await NavigationService!.GoToTestHistoryAsync(testId, AppStrings.ChatStressTestTitle);
                break;
        }
    }

    private void SetQuickReplies(IReadOnlyList<ChatQuickReply> replies)
    {
        if (Messages.LastOrDefault()?.HasCrisisHelp == true)
        {
            replies = [];
        }
        _replyOptions = replies;
        IsRatingMode = replies.Count >= 11 && replies
            .Where(reply => reply.Kind == ChatQuickReplyKinds.Rating)
            .Select(reply => reply.Payload)
            .ToHashSet(StringComparer.Ordinal)
            .SetEquals(Enumerable.Range(0, 11).Select(number => number.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        QuickReplies.Clear();
        foreach (ChatQuickReply reply in replies)
        {
            if (reply.Kind != ChatQuickReplyKinds.CrisisHelp && !(IsRatingMode && reply.Kind == ChatQuickReplyKinds.Rating))
            {
                QuickReplies.Add(new QuickReplyItem(reply, QuickReplyCommand));
            }
        }

        OnPropertyChanged(nameof(HasQuickReplies));
        OnPropertyChanged(nameof(IsRatingMode));
        OnPropertyChanged(nameof(IsGuidedRating));
        OnPropertyChanged(nameof(ShowChips));
        OnPropertyChanged(nameof(ShowQuickReplies));
        OnPropertyChanged(nameof(ShowTensionPicker));
        OnPropertyChanged(nameof(ShowReplyOptionsToggle));
        OnPropertyChanged(nameof(RatingReference));
    }

    /// <summary>Builds a bubble with a day divider above the first message of a day and tighter spacing inside a run from one sender. Bubbles must be created in display order.</summary>
    private ChatBubble CreateBubble(ChatMessageDTO message, bool animate, bool forceCrisisHelp = false)
    {
        bool isUser = message.Role == ChatRole.User;
        bool isCrisisHelp = !isUser && (forceCrisisHelp
            || message.QuickReplies.Any(reply => reply.Kind == ChatQuickReplyKinds.CrisisHelp)
            || message.Text == CompanionContent.Crisis(english: true)
            || message.Text == CompanionContent.Crisis(english: false));
        return CreateBubble(message.Text, isUser, message.CreatedAt, animate, message.Id, isCrisisHelp);
    }

    private Task OpenCrisisHelpAsync() => NavigationService!.GoToCrisisHubAsync();

    private ChatBubble CreateBubble(string text, bool isUser, DateTime createdUtc, bool animate, long? messageId = null, bool isCrisisHelp = false)
    {
        bool newDay = _lastCreatedUtc is not { } last || !ChatTimeFormatter.SameDay(last, createdUtc);
        ChatBubble bubble = new(
            text,
            isUser,
            ChatTimeFormatter.Clock(createdUtc),
            newDay ? ChatTimeFormatter.DayLabel(createdUtc, Now(), _language.IsEnglish) : null,
            StartsGroup: newDay || _lastWasUser != isUser)
        {
            Animate = animate,
            MessageId = messageId,
            CrisisHelpCommand = isCrisisHelp ? OpenCrisisHelpCommand : null,
            CreatedUtc = createdUtc
        };
        _lastCreatedUtc = createdUtc;
        _lastWasUser = isUser;
        return bubble;
    }

    private DateTime Now() => _time.GetUtcNow().UtcDateTime;
}
