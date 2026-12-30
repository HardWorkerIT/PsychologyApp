using Moq;
using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using PsychologyApp.Presentation.Pages.Chat.Conversation;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using Xunit;

namespace PsychologyApp.Presentation.Tests.ViewModels;

/// <summary>The conversation screen: what is shown, what is sent, and where a companion action leads.</summary>
[Collection("AsyncErrorHooks")]
public sealed class ChatViewModelTests
{
    private static readonly DateTime Now = new(2026, 10, 6, 12, 0, 0, DateTimeKind.Utc);
    private static long _nextMessageId;

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(Now, TimeSpan.Zero);
    }

    private readonly Mock<IChatService> _chat = new();
    private readonly Mock<INavigationService> _navigation = new();
    private readonly Mock<IDialogService> _dialogs = new();

    private ChatViewModel Create(long? sessionId = 5, string? opener = null, CompanionInput.ThoughtRecord? thoughtRecord = null)
    {
        Mock<IChatLanguageProvider> language = new();
        language.SetupGet(l => l.IsEnglish).Returns(false);
        language.SetupGet(l => l.CrisisMessage).Returns("Помощь доступна сейчас.");
        _navigation.Setup(n => n.GoToCrisisHubAsync()).Returns(Task.CompletedTask);
        _navigation.Setup(n => n.GoToTechniqueAsync(It.IsAny<TechniqueId>())).Returns(Task.CompletedTask);
        _navigation.Setup(n => n.GoToTestsTabAsync()).Returns(Task.CompletedTask);
        return new ChatViewModel(_chat.Object, _navigation.Object, language.Object, new FixedTime(), sessionId, _dialogs.Object,
            new KeywordCrisisDetector(), opener: opener, thoughtRecord: thoughtRecord);
    }

    [Theory]
    [InlineData("route:menu")]
    [InlineData("protocol:think")]
    [InlineData("route:talk")]
    [InlineData("route:week")]
    public async Task Composer_action_sends_only_the_selected_option(string selection)
    {
        History(Message(ChatRole.Companion, "Hello", Now));
        _dialogs.Setup(d => d.PickOptionStepAsync(It.IsAny<string>(),
            It.Is<IReadOnlyList<DialogOptionItem>>(items => items.Any(item => item.Value == selection)), It.IsAny<string>()))
            .ReturnsAsync(new DialogSelection<string>(selection, false));
        _chat.Setup(c => c.SendQuickReplyAsync(5, It.IsAny<ChatQuickReply>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Turn(null, "OK"));
        ChatViewModel vm = Create();
        await vm.LoadAsync();
        var shortcut = Assert.IsAssignableFrom<System.Windows.Input.ICommand>(vm.ComposerActions);
        vm.DraftText = "Unsent";
        Assert.Null(vm.ComposerActions);
        shortcut.Execute(null);
        Assert.Equal("Unsent", vm.DraftText);
        vm.DraftText = "";
        shortcut.Execute(null);
        _chat.Verify(c => c.SendQuickReplyAsync(5, It.Is<ChatQuickReply>(r => r.Kind == ChatQuickReplyKinds.Act
            && r.Payload == selection), It.IsAny<CancellationToken>()), Times.Once);
        vm.Close();
    }

    [Fact]
    public async Task Cancelling_the_menu_keeps_the_chat_ready_without_sending()
    {
        History(Message(ChatRole.Companion, "Hello", Now));
        _dialogs.Setup(d => d.PickOptionStepAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<DialogOptionItem>>(), It.IsAny<string>()))
            .ReturnsAsync(new DialogSelection<string>(null, true));
        ChatViewModel vm = Create();
        await vm.LoadAsync();
        vm.ComposerActions!.Execute(null);
        Assert.NotNull(vm.ComposerActions);
        Assert.Single(vm.Messages);
        _chat.Verify(c => c.SendQuickReplyAsync(5, It.IsAny<ChatQuickReply>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Reopening_mixed_crisis_history_keeps_only_help()
    {
        History(Message(ChatRole.Companion, "Help", Now,
            [new ChatQuickReply(ChatQuickReplyKinds.CrisisHelp, ""), .. RatingChips(),
             new ChatQuickReply(ChatQuickReplyKinds.Act, "Start", "route:menu")]));
        ChatViewModel vm = Create();
        await vm.LoadAsync();

        Assert.True(vm.Messages[^1].HasCrisisHelp);
        Assert.False(vm.HasQuickReplies);
        Assert.False(vm.ShowTensionPicker);
        Assert.Null(vm.ComposerActions);
    }

    [Fact]
    public async Task Delayed_rating_cannot_answer_a_different_prompt()
    {
        ChatQuickReply chip = new(ChatQuickReplyKinds.Emotion, "Anxiety", "Anxiety");
        History(Message(ChatRole.Companion, "Choose", Now, chip));
        ChatViewModel vm = Create();
        await vm.LoadAsync();

        vm.QuickReplyCommand.Execute(RatingChips()[7]);

        Assert.Single(vm.Messages);
        Assert.Equal(chip, Assert.Single(vm.QuickReplies).Reply);
        _chat.Verify(c => c.SendQuickReplyAsync(5, It.IsAny<ChatQuickReply>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Closed_chat_does_not_send_a_queued_reply()
    {
        History(Message(ChatRole.Companion, "Rate", Now, RatingChips()));
        ChatViewModel vm = Create();
        await vm.LoadAsync();
        vm.Close();

        vm.QuickReplyCommand.Execute(RatingChips()[3]);

        Assert.Single(vm.Messages);
        _chat.Verify(c => c.SendQuickReplyAsync(5, It.IsAny<ChatQuickReply>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Composer_does_not_interrupt_a_rating()
    {
        History(Message(ChatRole.Companion, "Rate", Now, RatingChips()));
        ChatViewModel vm = Create();
        await vm.LoadAsync();
        Assert.Null(vm.ComposerActions);
    }

    [Fact]
    public async Task CancellingExitKeepsTheUnsentDraft()
    {
        _dialogs.SetupSequence(d => d.AskSheetAsync(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), true))
            .ReturnsAsync(false).ReturnsAsync(true);
        ChatViewModel viewModel = Create();
        viewModel.DraftText = "Unsent draft";

        await viewModel.ConfirmBackAsync(_dialogs.Object);

        Assert.Equal("Unsent draft", viewModel.DraftText);
        _navigation.Verify(n => n.GoBackAsync(), Times.Never);

        await viewModel.ConfirmBackAsync(_dialogs.Object);

        _navigation.Verify(n => n.GoBackAsync(), Times.Once);
    }

    private void History(params ChatMessageDTO[] messages)
    {
        _chat.Setup(c => c.GetOpeningSnapshotAsync(5, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatOpeningSnapshot(new ChatSessionDTO { Id = 5, Title = "My chat" }, new(messages, false)));
    }

    [Fact]
    public async Task Reopening_a_chat_does_not_restore_actions_for_an_obsolete_plan()
    {
        History(Message(ChatRole.Companion, "Как получилось?", Now, new ChatQuickReply(ChatQuickReplyKinds.Act, "Получилось", "plan:done")));
        ChatViewModel viewModel = Create();

        await viewModel.LoadAsync();

        Assert.Single(viewModel.Messages);
        Assert.Empty(viewModel.QuickReplies);
    }

    private static ChatMessageDTO Message(ChatRole role, string text, DateTime at, params ChatQuickReply[] chips) =>
        new() { Id = Interlocked.Increment(ref _nextMessageId), SessionId = 5, Role = role, Text = text, CreatedAt = at, QuickReplies = chips };

    private static ChatTurnResult Turn(DialogueAction? action, params string[] companionTexts) =>
        new(
            new ChatSessionDTO { Id = 5, Title = "My chat" },
            [Message(ChatRole.User, "user", Now), .. companionTexts.Select(t => Message(ChatRole.Companion, t, Now))],
            action);

    [Fact]
    public async Task TheHistoryBecomesBubblesInOrderWithADividerAndGrouping()
    {
        History(
            Message(ChatRole.Companion, "hello", Now.AddDays(-1)),
            Message(ChatRole.Companion, "how are you", Now.AddDays(-1).AddMinutes(1)),
            Message(ChatRole.User, "tired", Now.AddMinutes(-10)));
        ChatViewModel viewModel = Create();

        await viewModel.LoadAsync();

        Assert.Equal(["hello", "how are you", "tired"], viewModel.Messages.Select(m => m.Text));
        Assert.Equal("My chat", viewModel.Title);
        Assert.True(viewModel.Messages[0].HasDate);
        Assert.False(viewModel.Messages[1].HasDate);
        Assert.True(viewModel.Messages[2].HasDate);
        Assert.True(viewModel.Messages[0].StartsGroup);
        Assert.False(viewModel.Messages[1].StartsGroup);
        Assert.True(viewModel.Messages[2].StartsGroup);
        Assert.All(viewModel.Messages, m => Assert.False(m.Animate));
        Assert.True(viewModel.HasLoaded);
    }

    [Fact]
    public async Task OnlyTheLastCompanionMessageOffersChips()
    {
        ChatQuickReply chip = new(ChatQuickReplyKinds.Emotion, "Anxiety", "Anxiety");
        History(Message(ChatRole.Companion, "pick", Now, chip));
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();
        Assert.True(viewModel.HasQuickReplies);
        Assert.Equal("Anxiety", Assert.Single(viewModel.QuickReplies).Label);

        History(Message(ChatRole.Companion, "pick", Now, chip), Message(ChatRole.User, "thanks", Now.AddMinutes(1)));
        ChatViewModel afterUser = Create();
        await afterUser.LoadAsync();
        Assert.False(afterUser.HasQuickReplies);
    }

    [Fact]
    public async Task QuickReplyChoicesCollapseWhileTypingAndReturnWhenTheComposerCloses()
    {
        ChatQuickReply chip = new(ChatQuickReplyKinds.Emotion, "Anxiety", "Anxiety");
        History(Message(ChatRole.Companion, "pick", Now, chip));
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();

        Assert.True(viewModel.ShowQuickReplies);
        Assert.False(viewModel.ShowReplyOptionsToggle);

        viewModel.SetComposerFocused(true);

        Assert.False(viewModel.ShowQuickReplies);
        Assert.True(viewModel.ShowReplyOptionsToggle);

        viewModel.SetComposerFocused(false);

        Assert.True(viewModel.ShowQuickReplies);
        Assert.False(viewModel.ShowReplyOptionsToggle);
    }

    [Fact]
    public async Task TensionScaleCollapsesWhileTypingAndReturnsWhenTheComposerCloses()
    {
        History(Message(ChatRole.Companion, "How tense do you feel?", Now, RatingChips()));
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();

        Assert.True(viewModel.ShowTensionPicker);
        Assert.False(viewModel.ShowReplyOptionsToggle);

        viewModel.SetComposerFocused(true);

        Assert.False(viewModel.ShowTensionPicker);
        Assert.True(viewModel.ShowReplyOptionsToggle);

        viewModel.SetComposerFocused(false);

        Assert.True(viewModel.ShowTensionPicker);
        Assert.False(viewModel.ShowReplyOptionsToggle);
    }

    [Fact]
    public async Task WithoutASessionANewChatIsStartedAndShown()
    {
        _chat.Setup(c => c.StartNewChatAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatTurnResult(new ChatSessionDTO { Id = 5, Title = "New" }, [], null));
        History(Message(ChatRole.Companion, "hi", Now));
        ChatViewModel viewModel = Create(sessionId: null);

        await viewModel.LoadAsync();

        _chat.Verify(c => c.StartNewChatAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(["hi"], viewModel.Messages.Select(m => m.Text));
    }

    [Fact]
    public async Task AChatOpenedWithReadyWordsSendsThemOnceAsThePersonsFirstMessage()
    {
        _chat.Setup(c => c.StartNewChatAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatTurnResult(new ChatSessionDTO { Id = 5, Title = "New" }, [], null));
        History(Message(ChatRole.Companion, "hi", Now));
        _chat.Setup(c => c.SendTextAsync(5, "I can't fall asleep", It.IsAny<CancellationToken>())).ReturnsAsync(Turn(null, "Let's look at it"));
        ChatViewModel viewModel = Create(sessionId: null, opener: "I can't fall asleep");

        await viewModel.OnAppearedAsync();
        await viewModel.OnAppearedAsync();

        _chat.Verify(c => c.SendTextAsync(5, "I can't fall asleep", It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(["hi", "I can't fall asleep", "Let's look at it"], viewModel.Messages.Select(m => m.Text));
        Assert.True(viewModel.Messages[1].IsUser);
    }

    [Fact]
    public async Task AChatOpenedFromADiscussionSendsTheSavedBreakdownOnlyOnce()
    {
        var saved = new CompanionInput.ThoughtRecord("Ситуация", "Первый вывод", "Получил ответ", "Вывод изменился");
        _chat.Setup(c => c.StartNewChatAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatTurnResult(new ChatSessionDTO { Id = 5, Title = "New" }, [], null));
        History(Message(ChatRole.Companion, "hi", Now));
        _chat.Setup(c => c.SendThoughtRecordAsync(5, saved, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Turn(null, "Что стало яснее?"));
        ChatViewModel viewModel = Create(sessionId: null, thoughtRecord: saved);

        await viewModel.OnAppearedAsync();
        await viewModel.OnAppearedAsync();

        _chat.Verify(c => c.SendThoughtRecordAsync(5, saved, It.IsAny<CancellationToken>()), Times.Once);
        _chat.Verify(c => c.SendTextAsync(5, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(["hi", saved.Format(false), "Что стало яснее?"], viewModel.Messages.Select(m => m.Text));
    }

    [Fact]
    public async Task AFailedReadyMessageRemainsInTheComposer()
    {
        History(Message(ChatRole.Companion, "hi", Now));
        const string opener = "I can't fall asleep";
        _chat.Setup(c => c.SendTextAsync(5, opener, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Write unavailable"));
        ChatViewModel vm = Create(opener: opener);

        await vm.OnAppearedAsync();

        Assert.Equal(opener, vm.DraftText);
        Assert.True(vm.CanSend);
        Assert.DoesNotContain(vm.Messages, message => message.IsUser);
    }

    [Theory]
    [InlineData(null, "Я не хочу жить")]
    [InlineData("Я больше не хочу.", "Жить.")]
    public async Task ARecognizedCrisisOpensHelpBeforeStorageAndKeepsTheActionAfterReopening(string? first, string input)
    {
        History(Message(ChatRole.Companion, "hi", Now));
        if (first is not null)
        {
            CompanionDialogue dialogue = new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), false, time: new FixedTime());
            string state = dialogue.Respond(new CompanionState(), new CompanionInput.FreeText(first)).State.Serialize();
            _chat.Setup(c => c.GetOpeningSnapshotAsync(5, It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ChatOpeningSnapshot(new ChatSessionDTO { Id = 5, Title = "My chat", StateJson = state },
                    new([Message(ChatRole.Companion, "hi", Now)], false)));
        }
        var write = new TaskCompletionSource<ChatTurnResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        _chat.Setup(c => c.SendTextAsync(5, input, It.IsAny<CancellationToken>())).Returns(write.Task);
        ChatViewModel vm = Create();
        await vm.LoadAsync();
        vm.DraftText = input;

        vm.SendCommand.Execute(null);

        _navigation.Verify(n => n.GoToCrisisHubAsync(), Times.Once);
        Assert.False(write.Task.IsCompleted);
        Assert.True(vm.Messages[^1].HasCrisisHelp);
        Assert.Equal("Помощь доступна сейчас.", vm.Messages[^1].Text);
        Assert.False(vm.IsTyping);

        var helpMessage = Message(ChatRole.Companion, "Help", Now, new ChatQuickReply(ChatQuickReplyKinds.CrisisHelp, ""));
        write.SetResult(new(new ChatSessionDTO { Id = 5 }, [Message(ChatRole.User, input, Now), helpMessage],
            new DialogueAction(DialogueActionKind.OpenCrisisHub)));
        await VmTestHelpers.WaitUntilAsync(() => vm.DraftText.Length == 0);
        History(helpMessage, Message(ChatRole.User, "Later message", Now));
        ChatViewModel reopened = Create();
        await reopened.LoadAsync();

        Assert.Null(reopened.ComposerActions);
        reopened.Messages[0].CrisisHelpCommand!.Execute(null);
        _navigation.Verify(n => n.GoToCrisisHubAsync(), Times.Exactly(2));
    }

    [Fact]
    public async Task LoadingTwiceAtOnceReadsTheHistoryOnce()
    {
        History(Message(ChatRole.Companion, "hi", Now));
        ChatViewModel viewModel = Create();

        await Task.WhenAll(viewModel.LoadAsync(), viewModel.LoadAsync());
        await viewModel.LoadAsync();

        _chat.Verify(c => c.GetOpeningSnapshotAsync(5, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
        _chat.Verify(c => c.GetChatAsync(5, It.IsAny<CancellationToken>()), Times.Never);
        _chat.Verify(c => c.GetMessagesAsync(5, It.IsAny<CancellationToken>()), Times.Never);
        Assert.Single(viewModel.Messages);
    }

    [Fact]
    public async Task AFailedLoadCanBeRetried()
    {
        int calls = 0;
        _chat.Setup(c => c.GetOpeningSnapshotAsync(5, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(() => ++calls == 1 ? throw new InvalidOperationException("db")
                : Task.FromResult(new ChatOpeningSnapshot(new ChatSessionDTO { Id = 5, Title = "My chat" },
                    new([Message(ChatRole.Companion, "hi", Now)], false))));
        ChatViewModel viewModel = Create();

        await Assert.ThrowsAsync<InvalidOperationException>(viewModel.LoadAsync);
        Assert.Empty(viewModel.Messages);

        await viewModel.LoadAsync();
        Assert.Single(viewModel.Messages);
    }

    [Fact]
    public async Task SendingCapitalisesTheDraftShowsItAtOnceAndAddsTheAnswer()
    {
        History();
        string? sent = null;
        _chat.Setup(c => c.SendTextAsync(5, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<long, string, CancellationToken>((_, text, _) => sent = text)
            .ReturnsAsync(Turn(null, "I hear you"));
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();
        viewModel.DraftText = "i feel low";
        Assert.True(viewModel.CanSend);

        await VmTestHelpers.RunAsync(viewModel.SendCommand);
        await VmTestHelpers.WaitUntilAsync(() => viewModel.Messages.Count == 2 && !viewModel.IsTyping, 5000);

        Assert.Equal("I feel low", sent);
        Assert.Equal(string.Empty, viewModel.DraftText);
        Assert.False(viewModel.CanSend);
        Assert.Equal(["I feel low", "I hear you"], viewModel.Messages.Select(m => m.Text));
        Assert.True(viewModel.Messages[0].IsUser);
        Assert.False(viewModel.Messages[1].IsUser);
        Assert.True(viewModel.Messages[1].Animate);
    }

    [Fact]
    public async Task SendAvailabilityReturnsAfterAReplyAndDoesNotIgnoreTheNextDraft()
    {
        History();
        TaskCompletionSource<ChatTurnResult> response = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _chat.Setup(c => c.SendTextAsync(5, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((long _, string _, CancellationToken _) => response.Task);
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();
        viewModel.DraftText = "first";
        TaskCompletionSource sendEnabled = new(TaskCreationOptions.RunContinuationsAsynchronously);
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(viewModel.CanSend) && viewModel.CanSend)
            {
                sendEnabled.TrySetResult();
            }
        };

        viewModel.SendCommand.Execute(null);
        await VmTestHelpers.WaitUntilAsync(() => viewModel.IsTyping, 5000);
        viewModel.DraftText = "second";

        Assert.False(viewModel.CanSend);

        response.SetResult(Turn(null, "I'm listening"));
        await sendEnabled.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Contains(viewModel.Messages, message => message.Text == "I'm listening");
        Assert.False(viewModel.IsTyping);
        Assert.Equal("second", viewModel.DraftText);
        Assert.True(viewModel.CanSend);
    }

    [Fact]
    public async Task ClosingThePageDoesNotCancelAnAlreadySentMessage()
    {
        History();
        TaskCompletionSource<CancellationToken> requestStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<ChatTurnResult> turn = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _chat.Setup(c => c.SendTextAsync(5, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((long _, string _, CancellationToken cancellationToken) =>
            {
                requestStarted.TrySetResult(cancellationToken);
                return turn.Task;
            });
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();
        viewModel.DraftText = "I feel anxious";

        viewModel.SendCommand.Execute(null);
        CancellationToken sendToken = await requestStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        viewModel.Close();

        Assert.False(sendToken.IsCancellationRequested);
        turn.SetResult(Turn(null, "I hear you"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ABlankDraftSendsNothing(string draft)
    {
        History();
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();
        viewModel.DraftText = draft;

        viewModel.SendCommand.Execute(null);
        await Task.Delay(100);

        _chat.Verify(c => c.SendTextAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Empty(viewModel.Messages);
    }

    [Fact]
    public async Task AnUnsavedCrisisTurnKeepsTheDraftAndShowsHelpWithoutRestoringPriorSuggestions()
    {
        ChatQuickReply chip = new(ChatQuickReplyKinds.Emotion, "Anxiety", "Anxiety");
        History(Message(ChatRole.Companion, "Pick a feeling", Now, chip));
        _chat.Setup(c => c.SendTextAsync(5, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ChatCrisisTurnNotSavedException("Crisis help", new IOException("Storage unavailable")));
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();
        Assert.Single(viewModel.QuickReplies);
        viewModel.DraftText = "help";

        await VmTestHelpers.RunAsync(viewModel.SendCommand);
        await VmTestHelpers.WaitUntilAsync(() => viewModel.CanSend);

        Assert.Equal("help", viewModel.DraftText);
        Assert.Empty(viewModel.QuickReplies);
        Assert.Equal("Crisis help", viewModel.Messages[^1].Text);
        _navigation.Verify(n => n.GoToCrisisHubAsync(), Times.Once);
    }

    [Fact]
    public async Task ACrisisActionOpensTheCrisisScreenAfterTheAnswer()
    {
        History();
        _chat.Setup(c => c.SendTextAsync(5, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Turn(new DialogueAction(DialogueActionKind.OpenCrisisHub), "You are not alone"));
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();
        viewModel.DraftText = "help";

        await VmTestHelpers.RunAsync(viewModel.SendCommand);
        await VmTestHelpers.WaitUntilAsync(() => _navigation.Invocations.Any(i => i.Method.Name == nameof(INavigationService.GoToCrisisHubAsync)), 5000);

        _navigation.Verify(n => n.GoToCrisisHubAsync(), Times.Once);
    }

    [Fact]
    public async Task AnOfferedPracticeStartsThatPractice()
    {
        History();
        _chat.Setup(c => c.SendTextAsync(5, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Turn(new DialogueAction(DialogueActionKind.StartTechnique, TechniqueId: TechniqueId.Grounding), "Let us try"));
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();
        viewModel.DraftText = "ok";

        await VmTestHelpers.RunAsync(viewModel.SendCommand);
        await VmTestHelpers.WaitUntilAsync(() => _navigation.Invocations.Any(i => i.Method.Name == nameof(INavigationService.GoToTechniqueAsync)), 5000);

        _navigation.Verify(n => n.GoToTechniqueAsync(TechniqueId.Grounding), Times.Once);
    }

    [Fact]
    public async Task A_chat_practice_requires_the_completion_callback_from_its_own_launch()
    {
        History();
        Guid launch = Guid.NewGuid();
        Action? complete = null;
        _navigation.Setup(n => n.GoToChatPracticeAsync(TechniqueId.Grounding, It.IsAny<Action>(), null))
            .Callback<TechniqueId, Action, string?>((_, callback, _) => complete = callback)
            .Returns(Task.CompletedTask);
        _chat.Setup(c => c.SendTextAsync(5, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Turn(new DialogueAction(DialogueActionKind.StartTechnique, TechniqueId.Grounding, PracticeLaunchId: launch), "Let us try"));
        _chat.Setup(c => c.CompletePracticeFollowUpAsync(5, launch, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ChatTurnResult?)null);
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();
        viewModel.DraftText = "ok";
        await VmTestHelpers.RunAsync(viewModel.SendCommand);
        await VmTestHelpers.WaitUntilAsync(() => complete is not null);

        await viewModel.OnAppearedAsync();
        _chat.Verify(c => c.CompletePracticeFollowUpAsync(5, It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);

        complete!();
        await viewModel.OnAppearedAsync();
        await viewModel.OnAppearedAsync();
        _chat.Verify(c => c.CompletePracticeFollowUpAsync(5, launch, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AFailedSendStopsTheTypingIndicatorReportsTheErrorAndAllowsTryingAgain()
    {
        History();
        _chat.SetupSequence(c => c.SendTextAsync(5, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"))
            .ReturnsAsync(Turn(null, "back"));
        List<Exception> reported = [];
        Action<Exception>? previous = AsyncCommandExtensions.DefaultErrorHandler;
        AsyncCommandExtensions.DefaultErrorHandler = reported.Add;
        try
        {
            ChatViewModel viewModel = Create();
            await viewModel.LoadAsync();

            viewModel.DraftText = "first";
            await VmTestHelpers.RunAsync(viewModel.SendCommand);
            await VmTestHelpers.WaitUntilAsync(() => reported.Count == 1);
            Assert.False(viewModel.IsTyping);
            Assert.Equal("first", viewModel.DraftText);
            Assert.DoesNotContain(viewModel.Messages, message => message.IsUser && message.Text == "First");

            viewModel.DraftText = "second";
            await VmTestHelpers.WaitUntilAsync(() => viewModel.CanSend);
            await VmTestHelpers.RunAsync(viewModel.SendCommand);
            await VmTestHelpers.WaitUntilAsync(() => viewModel.Messages.Any(m => m.Text == "back"), 5000);
        }
        finally
        {
            AsyncCommandExtensions.DefaultErrorHandler = previous;
        }
    }

    [Fact]
    public async Task AFailedTextSendKeepsTheOriginalDraftNewTextAndReplyOptions()
    {
        ChatQuickReply chip = new(ChatQuickReplyKinds.Emotion, "Anxiety", "Anxiety");
        History(Message(ChatRole.Companion, "Pick a feeling", Now, chip));
        TaskCompletionSource<ChatTurnResult> pendingSend = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _chat.Setup(c => c.SendTextAsync(5, It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(pendingSend.Task);
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();

        viewModel.DraftText = "first message";
        viewModel.SendCommand.Execute(null);
        await VmTestHelpers.WaitUntilAsync(() => viewModel.IsTyping);
        Assert.Equal("first message", viewModel.DraftText);
        await viewModel.ConfirmBackAsync(_dialogs.Object);
        _navigation.Verify(n => n.GoBackAsync(), Times.Never);
        viewModel.DraftText = "another detail";
        pendingSend.SetException(new IOException("Database unavailable"));
        await VmTestHelpers.WaitUntilAsync(() => viewModel.CanSend);

        Assert.Equal("first message\nanother detail", viewModel.DraftText);
        Assert.Equal(chip, Assert.Single(viewModel.QuickReplies).Reply);
        Assert.DoesNotContain(viewModel.Messages, message => message.IsUser);
    }

    [Fact]
    public async Task AFailedQuickReplyRestoresItsChipAndRemovesTheUnsentBubble()
    {
        ChatQuickReply chip = new(ChatQuickReplyKinds.Emotion, "Anxiety", "Anxiety");
        History(Message(ChatRole.Companion, "Pick a feeling", Now, chip));
        _chat.Setup(c => c.SendQuickReplyAsync(5, chip, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"));
        List<Exception> reported = [];
        Action<Exception>? previous = AsyncCommandExtensions.DefaultErrorHandler;
        AsyncCommandExtensions.DefaultErrorHandler = reported.Add;
        try
        {
            ChatViewModel viewModel = Create();
            await viewModel.LoadAsync();

            viewModel.QuickReplyCommand.Execute(chip);
            await VmTestHelpers.WaitUntilAsync(() => reported.Count == 1);

            Assert.Equal(chip, Assert.Single(viewModel.QuickReplies).Reply);
            Assert.DoesNotContain(viewModel.Messages, message => message.IsUser && message.Text == chip.Label);
            Assert.False(viewModel.IsTyping);
        }
        finally
        {
            AsyncCommandExtensions.DefaultErrorHandler = previous;
        }
    }

    [Fact]
    public async Task ATappedChipIsSentAsAQuickReply()
    {
        ChatQuickReply chip = new(ChatQuickReplyKinds.Emotion, "Anxiety", "Anxiety");
        History(Message(ChatRole.Companion, "pick", Now, chip));
        ChatQuickReply? sent = null;
        _chat.Setup(c => c.SendQuickReplyAsync(5, It.IsAny<ChatQuickReply>(), It.IsAny<CancellationToken>()))
            .Callback<long, ChatQuickReply, CancellationToken>((_, reply, _) => sent = reply)
            .ReturnsAsync(Turn(null, "Understood"));
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();

        viewModel.QuickReplies[0].Command.Execute(chip);
        await VmTestHelpers.WaitUntilAsync(() => sent is not null, 5000);

        Assert.Equal(chip, sent);
        Assert.False(viewModel.HasQuickReplies);
    }

    private static ChatQuickReply[] RatingChips() =>
        [.. Enumerable.Range(0, 11).Select(n => new ChatQuickReply(ChatQuickReplyKinds.Rating, n.ToString(), n.ToString()))];

    [Fact]
    public async Task ElevenRatingChipsBecomeOneSliderAndHideTheChips()
    {
        History(Message(ChatRole.Companion, "How strong is the tension?", Now, RatingChips()));
        ChatViewModel viewModel = Create();

        await viewModel.LoadAsync();

        Assert.True(viewModel.IsRatingMode);
        Assert.False(viewModel.ShowChips);
        Assert.Null(viewModel.RatingReference);
    }

    [Fact]
    public async Task GuidedRatingKeepsStopAccessibleWithoutElevenNumberChips()
    {
        ChatQuickReply stop = new(ChatQuickReplyKinds.Act, "Stop", "protocol:stop");
        History(Message(ChatRole.Companion, "How true does this feel?", Now, [.. RatingChips(), stop]));
        ChatViewModel chat = Create();
        await chat.LoadAsync();

        Assert.True(chat.ShowTensionPicker);
        Assert.True(chat.ShowQuickReplies);
        Assert.Equal(stop, Assert.Single(chat.QuickReplies).Reply);
        chat.SetComposerFocused(true);
        Assert.False(chat.ShowQuickReplies);
        Assert.False(chat.ShowTensionPicker);
        chat.SetComposerFocused(false);
        Assert.True(chat.ShowTensionPicker);
        Assert.True(chat.ShowQuickReplies);
    }

    [Fact]
    public async Task RepeatedRatingsDoNotEnableValuesThatWereNotOffered()
    {
        ChatQuickReply[] choices = RatingChips();
        choices[10] = choices[9];
        History(Message(ChatRole.Companion, "Pick", Now, choices));
        ChatViewModel chat = Create();
        await chat.LoadAsync();
        Assert.False(chat.ShowTensionPicker);
        Assert.True(chat.ShowQuickReplies);
        Assert.DoesNotContain(chat.QuickReplies, c => c.Reply.Payload == "10");
    }

    [Fact]
    public async Task OrdinaryChipsStayChipsAndAFewRatingsAreNotASlider()
    {
        History(Message(ChatRole.Companion, "pick", Now, new ChatQuickReply(ChatQuickReplyKinds.Emotion, "Anxiety", "Anxiety")));
        ChatViewModel chips = Create();
        await chips.LoadAsync();
        Assert.False(chips.IsRatingMode);
        Assert.True(chips.ShowChips);

        History(Message(ChatRole.Companion, "pick", Now, new ChatQuickReply(ChatQuickReplyKinds.Rating, "3", "3")));
        ChatViewModel few = Create();
        await few.LoadAsync();
        Assert.False(few.IsRatingMode);
    }

    [Fact]
    public async Task ThePickedValueIsRememberedSoTheNextSliderCanShowWhatChanged()
    {
        History(Message(ChatRole.Companion, "How strong is the tension?", Now, RatingChips()));
        ChatQuickReply? sent = null;
        _chat.Setup(c => c.SendQuickReplyAsync(5, It.IsAny<ChatQuickReply>(), It.IsAny<CancellationToken>()))
            .Callback<long, ChatQuickReply, CancellationToken>((_, reply, _) => sent = reply)
            .ReturnsAsync(Turn(null, "Thank you"));
        ChatViewModel viewModel = Create();
        await viewModel.LoadAsync();

        viewModel.QuickReplyCommand.Execute(new ChatQuickReply(ChatQuickReplyKinds.Rating, "8", "8"));
        await VmTestHelpers.WaitUntilAsync(() => sent is not null, 5000);

        Assert.Equal(8, viewModel.RatingReference);
        Assert.False(viewModel.IsRatingMode);
    }
}
