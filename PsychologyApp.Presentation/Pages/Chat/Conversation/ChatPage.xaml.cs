using System.Collections.Specialized;
using PsychologyApp.Application.Chat;
using PsychologyApp.Presentation.Features.Chat.DependencyInjection;
using PsychologyApp.Presentation.Shared.Common;

namespace PsychologyApp.Presentation.Pages.Chat.Conversation;

public partial class ChatPage : ContentPage
{
    private const double BubbleSlideOffset = 14;
    private const int ChipStaggerMs = 55;
    private const int MaxStaggeredChips = 5;

    private readonly ChatViewModel _viewModel;

    /// <summary>Whether the bottom of the conversation was on screen at the last scroll event; new messages only pull the view down while this is true.</summary>
    private bool _isNearBottom = true;
    private bool _hasReachedNewestAfterLoad;
    private ChatBubble? _prependAnchorBubble;
    private long? _prependAnchorMessageId;

    public ChatPage(IChatViewModelFactory viewModelFactory, long? sessionId, INavigation hostNavigation, string? topic = null, string? opener = null, PsychologyApp.Application.Chat.CompanionInput.ThoughtRecord? thoughtRecord = null)
    {
        InitializeComponent();
        _viewModel = viewModelFactory.CreateConversation(sessionId, hostNavigation, topic, opener, thoughtRecord);
        BindingContext = _viewModel;
        MessageList.SizeChanged += OnMessageListSizeChanged;
        _viewModel.Messages.CollectionChanged += OnMessagesChanged;
        _viewModel.TechniqueNavigationStarting += OnTechniqueNavigationStarting;

        // Real messenger typing: capital letter at the start of each sentence, spell check and suggestions.
        InputBar.Input.Keyboard = Keyboard.Create(KeyboardFlags.CapitalizeSentence | KeyboardFlags.Spellcheck | KeyboardFlags.Suggestions);
        InputBar.Input.Focused += (_, _) => _viewModel.SetComposerFocused(true);
        InputBar.Input.Unfocused += (_, _) => _viewModel.SetComposerFocused(false);

        // Unloaded (page popped), not Disappearing: the latter also fires when the app is merely backgrounded.
        Unloaded += (_, _) =>
        {
            MessageList.SizeChanged -= OnMessageListSizeChanged;
            _viewModel.Messages.CollectionChanged -= OnMessagesChanged;
            _viewModel.TechniqueNavigationStarting -= OnTechniqueNavigationStarting;
            _viewModel.Close();
        };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _keyboard.Enable();
        AppearAsync().FireAndForget();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        DismissKeyboard();
        _keyboard.Restore();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.BackCommand.CanExecute(null))
        {
            _viewModel.BackCommand.Execute(null);
        }

        return true;
    }

    private void OnTechniqueNavigationStarting(object? sender, EventArgs e) => DismissKeyboard();

    private void DismissKeyboard()
    {
#if ANDROID
        var windowToken = (InputBar.Input.Handler?.PlatformView as Android.Views.View)?.WindowToken;
#endif
        InputBar.Input.Unfocus();
        _viewModel.SetComposerFocused(false);
#if ANDROID
        if (windowToken is not null
            && Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.GetSystemService(Android.Content.Context.InputMethodService)
                is Android.Views.InputMethods.InputMethodManager inputMethodManager)
        {
            inputMethodManager.HideSoftInputFromWindow(windowToken, Android.Views.InputMethods.HideSoftInputFlags.None);
        }
#endif
    }

    private void OnReplyOptionsTapped(object? sender, TappedEventArgs e)
    {
        UiHaptics.Tick();
        _isNearBottom = true;
        InputBar.Input.Unfocus();
    }

    private double _lastListHeight;

    private void OnMessageListSizeChanged(object? sender, EventArgs e)
    {
        double previous = _lastListHeight;
        _lastListHeight = MessageList.Height;
        if (_lastListHeight <= 0 || previous <= _lastListHeight || !_isNearBottom || _viewModel.IsLoadingOlderMessages)
        {
            return;
        }

        // The reply panel can grow after the message itself has already scrolled into view.
        Dispatcher.Dispatch(() =>
        {
            if (IsLoaded && !_viewModel.IsLoadingOlderMessages)
            {
                ScrollToBottom(animate: false);
            }
        });
    }

    private readonly KeyboardResize _keyboard = new();

    private async Task AppearAsync()
    {
        bool wasNearBottom = _isNearBottom;
        await _viewModel.OnAppearedAsync();

        // First load may request a scroll before layout. On return, leave someone reading older messages where they are.
        if (wasNearBottom && _isNearBottom)
        {
            ScrollToBottom(animate: false);
        }
    }

    /// <summary>A message that has just arrived slides up and fades in once; history and recycled rows are left alone.</summary>
    private void OnBubbleContextChanged(object? sender, EventArgs e)
    {
        if (sender is not VisualElement view)
        {
            return;
        }

        if (view.BindingContext is not ChatBubble { Animate: true } bubble || ReduceMotion.IsEnabled)
        {
            UiAnimations.ResetVisualState(view);
            return;
        }

        bubble.Animate = false;
        view.Opacity = 0;
        UiAnimations.SafeRevealLiteAsync(view, y: BubbleSlideOffset, duration: UiAnimations.MediumDuration, allowHidden: true, delayMs: 16).FireAndForget();
    }

    /// <summary>Suggestion chips appear one after another instead of all at once.</summary>
    private void OnChipContextChanged(object? sender, EventArgs e)
    {
        if (sender is not VisualElement chip)
        {
            return;
        }

        if (chip.BindingContext is not QuickReplyItem item || ReduceMotion.IsEnabled)
        {
            UiAnimations.ResetVisualState(chip);
            return;
        }

        chip.Opacity = 0;
        int index = Math.Clamp(_viewModel.QuickReplies.IndexOf(item), 0, MaxStaggeredChips);
        UiAnimations.SafeRevealLiteAsync(chip, y: 8, allowHidden: true, delayMs: 60 + (index * ChipStaggerMs)).FireAndForget();
    }

    /// <summary>The slider replaces the eleven rating chips; its answer goes through the same command.</summary>
    private void OnTensionChosen(object? sender, int value) =>
        _viewModel.QuickReplyCommand.Execute(new ChatQuickReply(ChatQuickReplyKinds.Rating, value.ToString(), value.ToString()));

    /// <summary>
    /// Follows new messages to the bottom, but only while the person was already there: reading back through history is
    /// not interrupted by the companion "typing" a new reply. Sending a message of one's own always follows, and always
    /// wins. Scrolling is deferred a tick and wrapped defensively: asking Android's CollectionView to scroll to an index
    /// right after a bulk change (loading history fires one Reset for the whole batch) can hit the list before it has
    /// finished laying out the new items and crash the native view.
    /// </summary>
    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_viewModel.Messages.Count == 0)
        {
            return;
        }

        if (_viewModel.IsLoadingOlderMessages
            && e.Action == NotifyCollectionChangedAction.Reset
            && _prependAnchorBubble is { } anchor)
        {
            int index = _prependAnchorMessageId is { } messageId
                ? FindMessageIndex(messageId)
                : _viewModel.Messages.IndexOf(anchor);
            if (index < 0)
            {
                index = _viewModel.Messages.IndexOf(anchor);
            }
            _prependAnchorBubble = null;
            _prependAnchorMessageId = null;
            Dispatcher.Dispatch(() => SafeScrollTo(index, ScrollToPosition.Start, animate: false));
            return;
        }

        bool isOwnMessage = e.Action == NotifyCollectionChangedAction.Add
            && e.NewItems is { Count: > 0 } added
            && added[^1] is ChatBubble { IsUser: true };
        if (e.Action == NotifyCollectionChangedAction.Add && !_isNearBottom && !isOwnMessage)
        {
            return;
        }

        bool animate = e.Action == NotifyCollectionChangedAction.Add && _viewModel.Messages.Count > 1;
        Dispatcher.Dispatch(() => ScrollToBottom(animate));
    }

    private void OnMessageListScrolled(object? sender, ItemsViewScrolledEventArgs e)
    {
        int count = _viewModel.Messages.Count;
        bool canScrollUp = count > 0 && e.FirstVisibleItemIndex > 0;
        bool canScrollDown = count > 0 && e.LastVisibleItemIndex >= 0 && e.LastVisibleItemIndex < count - 1;
        ScrollToTopButton.IsVisible = canScrollUp;
        ScrollToBottomButton.IsVisible = canScrollDown;
        _isNearBottom = !canScrollDown;
        if (count > 0 && e.LastVisibleItemIndex >= count - 1)
        {
            _hasReachedNewestAfterLoad = true;
        }

        if (_viewModel.IsLoadingOlderMessages)
        {
            if (_isNearBottom)
            {
                _prependAnchorBubble = null;
                _prependAnchorMessageId = null;
            }
            else if (e.FirstVisibleItemIndex >= 0 && e.FirstVisibleItemIndex < count)
            {
                _prependAnchorBubble = _viewModel.Messages[e.FirstVisibleItemIndex];
                _prependAnchorMessageId = _prependAnchorBubble.MessageId;
            }

            return;
        }

        if (_hasReachedNewestAfterLoad
            && e.FirstVisibleItemIndex is >= 0 and <= 2
            && _viewModel.HasOlderMessages
            && !_viewModel.IsOlderMessagesLoadFailed
            && !_viewModel.IsLoadingOlderMessages)
        {
            _prependAnchorBubble = _viewModel.Messages[e.FirstVisibleItemIndex];
            _prependAnchorMessageId = _prependAnchorBubble.MessageId;
            LoadOlderFromTopAsync(_prependAnchorBubble).FireAndForget();
        }
    }

    private async Task LoadOlderFromTopAsync(ChatBubble anchor)
    {
        await _viewModel.LoadOlderMessagesAsync();
        if (!_viewModel.IsOlderMessagesLoadFailed
            && (ReferenceEquals(_prependAnchorBubble, anchor)
                || (_prependAnchorMessageId is { } messageId && anchor.MessageId == messageId)))
        {
            _prependAnchorBubble = null;
            _prependAnchorMessageId = null;
        }
    }

    private int FindMessageIndex(long messageId)
    {
        for (int index = 0; index < _viewModel.Messages.Count; index++)
        {
            if (_viewModel.Messages[index].MessageId == messageId)
            {
                return index;
            }
        }

        return -1;
    }

    private void OnScrollToTopTapped(object? sender, TappedEventArgs e)
    {
        _isNearBottom = false;
        JumpTo(0, ScrollToPosition.Start, sender);
    }

    private void OnScrollToBottomTapped(object? sender, TappedEventArgs e)
    {
        _isNearBottom = true;
        JumpTo(_viewModel.Messages.Count - 1, ScrollToPosition.End, sender);
    }

    private void JumpTo(int index, ScrollToPosition position, object? button)
    {
        if (index < 0)
        {
            return;
        }

        try
        {
            UiHaptics.PerformClick();
        }
        catch (FeatureNotSupportedException)
        {
        }

        if (button is VisualElement view)
        {
            UiAnimations.SafePulseAsync(view).FireAndForget();
        }

        SafeScrollTo(index, position, animate: true);
    }

    private void ScrollToBottom(bool animate) => SafeScrollTo(_viewModel.Messages.Count - 1, ScrollToPosition.End, animate);

    private void SafeScrollTo(int index, ScrollToPosition position, bool animate)
    {
        int last = _viewModel.Messages.Count - 1;
        if (last < 0)
        {
            return;
        }

        try
        {
            MessageList.ScrollTo(Math.Clamp(index, 0, last), position: position, animate: animate);
        }
        catch (Exception bestEffortError)
        {
            // A scroll that Android's list isn't ready for must never crash the chat; the message is safely on screen either way.
            BestEffort.Report(bestEffortError);
        }
    }
}
