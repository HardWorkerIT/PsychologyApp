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

/// <summary>
/// The turn engine of <see cref="ChatService"/>: taking one user turn, applying the companion's reply to the
/// session and saving the turn as one transaction.
/// </summary>
public sealed partial class ChatService
{
    private Task<ChatTurnResult> TakeTurnAsync(long sessionId, string userText, CompanionInput input, CancellationToken cancellationToken) =>
        TakeTurnCoreAsync(sessionId, userText, input, cancellationToken);

    private async Task<ChatTurnResult> TakeTurnCoreAsync(long sessionId, string userText, CompanionInput input, CancellationToken cancellationToken)
    {
        DateTime receivedAt = Now();
        bool isCrisis = CompanionDialogue.IsCrisisInput(crisisDetector, language.IsEnglish, input);
        string? crisisMessage = null;
        await _memoryGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // The session snapshot must be read under the same gate as delete-all and memory changes. Otherwise a
            // queued send can save its pre-delete snapshot after delete-all has already finished.
            ChatSessionDTO session = await repository.GetSessionAsync(sessionId, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException($"Chat {sessionId} does not exist.");
            if (userText.Length == 0)
            {
                return new ChatTurnResult(session, [], null);
            }

            CompanionState state = CompanionState.Deserialize(session.StateJson);
            isCrisis |= CompanionDialogue.IsCrisisContinuation(crisisDetector, language.IsEnglish, state, input, receivedAt);
            if (isCrisis)
            {
                DateTime now = Now();
                var dialogue = new CompanionDialogue(analyzer, crisisDetector, language.IsEnglish);
                crisisMessage = CompanionDialogue.CrisisMessageFor(input, crisisDetector, language.IsEnglish) ?? language.CrisisMessage;
                CompanionReply reply = dialogue.CrisisReply(state, crisisMessage);
                CompanionState updated = ApplyReply(session, state, reply, now, firstText: null);
                IReadOnlyList<ChatMessageDTO> added = await StoreAsync(session, updated,
                    [UserMessage(sessionId, userText, now), .. CompanionMessages(session, reply, now)], [], cancellationToken)
                    .ConfigureAwait(false);
                return new ChatTurnResult(session, added, reply.Action);
            }

            return await TakeTurnWithMemoryAsync(sessionId, userText, input, session, state, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (isCrisis && error is not OperationCanceledException)
        {
            throw new ChatCrisisTurnNotSavedException(crisisMessage ?? language.CrisisMessage, error);
        }
        finally
        {
            _memoryGate.Release();
        }
    }

    private async Task<ChatTurnResult> TakeTurnWithMemoryAsync(
        long sessionId,
        string userText,
        CompanionInput input,
        ChatSessionDTO session,
        CompanionState sessionState,
        CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<string, string> memory = await repository.GetMemoryAsync(cancellationToken).ConfigureAwait(false);
        DateTime now = Now();
        CompanionState state = ValidateOpeningPlan(WithMemory(sessionState, memory), memory, session.CreatedAt, now);
        if (state is { Protocol: null, OpenPlan: null, HasPendingStep: true } && input is CompanionInput.FreeText
            && CompanionDialogue.RequestsSavedStep(userText, memory.ContainsKey(ChatMemoryKeys.Prediction)))
        {
            state = WithOpeningPlan(state, memory, now, requested: true);
        }

        CompanionDialogue dialogue = await DialogueAsync(
            cancellationToken,
            currentSessionId: sessionId,
            earlierTopicChats: RecurringTopics.EarlierChats(memory, now),
            techniqueTryCounts: PracticeTryCounts(memory)).ConfigureAwait(false);
        CompanionReply reply = dialogue.Respond(state, input);
        string? titleSource = input switch
        {
            CompanionInput.FreeText => userText,
            CompanionInput.ThoughtRecord record => record.Situation,
            _ => null
        };
        CompanionState updated = ApplyReply(session, state, reply, now, firstText: titleSource);

        // The journal entry and its chat acknowledgement must commit together. Retrying a failed turn then writes one entry.
        MoodEntryDTO? mood = reply.Action is { Kind: DialogueActionKind.LogMood, MoodLevel: { } moodLevel }
            ? new MoodEntryDTO { MoodLevel = moodLevel, Note = reply.Action.Note, RecordedAt = now }
            : null;

        List<ChatMessageDTO> pending =
        [
            UserMessage(sessionId, userText, now),
            .. CompanionMessages(session, reply, now)
        ];
        IReadOnlyList<ChatMessageDTO> added = await StoreAsync(session, updated, pending, MemoryChanges(state, reply, memory, now, session.CreatedAt), cancellationToken, mood).ConfigureAwait(false);

        // Logging to the journal is a side effect the companion carries out itself; the UI never sees it as a navigation instruction.
        if (reply.Action?.Kind == DialogueActionKind.LogMood)
        {
            return new ChatTurnResult(session, added, null);
        }
        return new ChatTurnResult(session, added, reply.Action);
    }

    /// <summary>Copies what the turn learned onto the session: state, recognised feeling, tension, title, activity time.</summary>
    private CompanionState ApplyReply(ChatSessionDTO session, CompanionState before, CompanionReply reply, DateTime now, string? firstText)
    {
        bool emotionWasUnknown = string.IsNullOrWhiteSpace(session.Emotion) || session.Emotion == nameof(CompanionEmotion.Unknown);
        bool themeWasUnknown = string.IsNullOrWhiteSpace(session.Theme);

        CompanionState updatedState = reply.State;
        if (updatedState.HasManualTitle && updatedState.ManualTitleChangedAtUtc is null)
        {
            updatedState = updatedState with { ManualTitleChangedAtUtc = session.UpdatedAt };
        }
        AdvanceRevision(session, now);
        updatedState = updatedState with { DialogueChangedAtUtc = session.UpdatedAt };
        session.FirstIntensity = reply.State.FirstIntensity;
        session.LastIntensity = reply.State.LastIntensity;
        if (reply.Emotion != CompanionEmotion.Unknown)
        {
            session.Emotion = reply.Emotion.ToString();
        }

        if (reply.Theme is { } theme)
        {
            session.Theme = theme.ToString();
        }

        if (reply.State.HasManualTitle)
        {
            return updatedState;
        }

        bool becameKnown = emotionWasUnknown && reply.Emotion != CompanionEmotion.Unknown;
        bool firstFreeText = firstText is not null && reply.State.RecentTexts.Count == 1;
        if ((firstFreeText || becameKnown) && (HasDefaultTitle(session.Title)
            || (emotionWasUnknown && before.RecentTexts.Any(text =>
                session.Title == CompanionDialogueContent.Title(CompanionEmotion.Unknown, null, text, language.IsEnglish)))))
        {
            string source = firstText ?? reply.State.RecentTexts.FirstOrDefault() ?? session.Title;
            session.Title = CompanionDialogueContent.Title(reply.Emotion, reply.Theme, source, language.IsEnglish);
        }
        else if (themeWasUnknown && reply.Theme is { } laterTheme
            && Enum.TryParse(session.Emotion, out CompanionEmotion named) && Enum.IsDefined(named) && named != CompanionEmotion.Unknown
            && session.Title == CompanionDialogueContent.Title(named, null, session.Title, language.IsEnglish))
        {
            // The chat was named by its feeling before its theme was heard ("Тревога"): the theme joins the title, so two
            // such chats can be told apart. A title the person typed is theirs and stays.
            session.Title = CompanionDialogueContent.Title(named, laterTheme, session.Title, language.IsEnglish);
        }

        return updatedState;
    }

    /// <summary>The companion's messages for a reply. Quick replies belong to the last one.</summary>
    private static IEnumerable<ChatMessageDTO> CompanionMessages(ChatSessionDTO session, CompanionReply reply, DateTime now) =>
        reply.Messages.Select((text, i) => new ChatMessageDTO
        {
            SessionId = session.Id,
            Role = ChatRole.Companion,
            Text = text,
            CreatedAt = now,
            QuickReplies = i != reply.Messages.Count - 1 ? []
                : reply.Action?.Kind == DialogueActionKind.OpenCrisisHub ? [new(ChatQuickReplyKinds.CrisisHelp, string.Empty)]
                : reply.QuickReplies
        });

    private static ChatMessageDTO UserMessage(long sessionId, string text, DateTime now) =>
        new() { SessionId = sessionId, Role = ChatRole.User, Text = text, CreatedAt = now };

    private static void AdvanceRevision(ChatSessionDTO session, DateTime now)
    {
        if (now > session.UpdatedAt)
        {
            session.UpdatedAt = now;
        }
        else if (session.UpdatedAt < DateTime.MaxValue)
        {
            session.UpdatedAt = session.UpdatedAt.AddTicks(1);
        }
    }

    /// <summary>Saves the turn (memory, messages and the session) in one transaction and returns the messages with their ids.</summary>
    private async Task<IReadOnlyList<ChatMessageDTO>> StoreAsync(
        ChatSessionDTO session,
        CompanionState state,
        IEnumerable<ChatMessageDTO> messages,
        IReadOnlyList<ChatMemoryChange> memory,
        CancellationToken cancellationToken,
        MoodEntryDTO? mood = null)
    {
        // After a clock rollback the local message ID breaks ties with the previous turn.
        List<ChatMessageDTO> pending = messages.Select(message =>
            session.LastMessageAt is { } previous && message.CreatedAt < previous
                ? new ChatMessageDTO
                {
                    SessionId = message.SessionId,
                    Role = message.Role,
                    Text = message.Text,
                    CreatedAt = previous,
                    QuickReplies = message.QuickReplies
                }
                : message).ToList();
        ChatMessageDTO? lastMessage = pending.LastOrDefault();
        session.LastMessageAt = lastMessage?.CreatedAt ?? session.LastMessageAt;
        session.StateJson = (state with
        {
            PromptKey = lastMessage is not null ? CompanionState.GetPromptKey(lastMessage) : string.Empty
        }).Serialize();
        IReadOnlyList<long> ids = await repository.SaveTurnAsync(session, pending, memory, mood, cancellationToken).ConfigureAwait(false);
        return pending.Select((m, i) => new ChatMessageDTO
        {
            Id = ids[i],
            SessionId = m.SessionId,
            Role = m.Role,
            Text = m.Text,
            CreatedAt = m.CreatedAt,
            QuickReplies = m.QuickReplies
        }).ToList();
    }
}
