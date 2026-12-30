using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PsychologyApp.Application.Conversation.Companion;
using PsychologyApp.Domain.Practice;

namespace PsychologyApp.Application.Chat;

/// <summary>
/// Everything the companion needs to continue a chat exactly where it stopped. Persisted with the session.
/// Immutable: the engine returns an updated copy for every turn.
/// </summary>
public sealed record CompanionState
{
    private const int MaxRecentTexts = 3;
    private const int MaxAsked = 128;
    private const int MaxContextNotes = 8;
    private const int MaxNotesPerContext = 2;
    private const int ContextNoteRefreshTurns = 4;

    /// <summary>Number of free-text messages the person has sent.</summary>
    public int Turns { get; init; }

    /// <summary>How many of those messages were only a greeting.</summary>
    public int Greetings { get; init; }

    /// <summary>Messages that told something: the pace of questions and offers follows these, not the greetings.</summary>
    public int ContentTurns => Math.Max(0, Turns - Greetings);

    /// <summary>A <c>CompanionEmotion</c> name; "Unknown" until something is recognised.</summary>
    public string Emotion { get; init; } = "Unknown";

    /// <summary>The person explicitly denied the previous emotion; recent text must not bring it back.</summary>
    public bool EmotionExplicitlyCleared { get; init; }

    public string? Theme { get; init; }
    public int? FirstIntensity { get; init; }
    public int? LastIntensity { get; init; }
    internal bool HasSwitchedTopic { get; init; }
    internal int? TopicFirstIntensity { get; init; }
    internal int? CurrentTopicFirstIntensity => HasSwitchedTopic ? TopicFirstIntensity : FirstIntensity;
    internal int? CurrentTopicLastIntensity => HasSwitchedTopic && TopicFirstIntensity is null ? null : LastIntensity;

    /// <summary>User turns since a practice was last offered. Large at the start so the first offer is not blocked.</summary>
    public int TurnsSinceOffer { get; init; } = 99;

    public int UnknownStreak { get; init; }

    /// <summary>Messages in a row that were not understood at all (digits, key mashing, one or two empty words). Not a feeling streak:
    /// it only decides when to stop asking for words and offer the feelings to pick from.</summary>
    public int UnclearStreak { get; init; }
    public bool ScaleAsked { get; init; }

    /// <summary>The next 0..10 answer is the tension after a practice, not before it.</summary>
    public bool AwaitingPostPracticeRating { get; init; }

    /// <summary>Distinct ids of questions already asked; retained long enough to avoid restarting the question cycle in long chats.</summary>
    public IReadOnlyList<string> AskedQuestions { get; init; } = [];
    public IReadOnlyList<string> RecentTexts { get; init; } = [];
    internal CompanionInput.ThoughtRecord? SavedThoughtRecord { get; init; }
    internal string? CheckedConclusion { get; init; }
    internal string? Prediction { get; init; }
    internal int? PredictionRating { get; init; }
    internal string? ExperimentSummary { get; init; }
    // Loaded from the current memory on each turn. Never restore forgotten memory from a chat snapshot.
    internal string? RememberedExperiment { get; init; }
    internal bool HasPendingStep { get; init; }
    internal bool NewEventCheckIn { get; init; }
    internal bool EventCheckIn { get; init; }
    internal bool PauseQuestions { get; init; }
    internal bool BriefReplies { get; init; }
    internal string? PatternCounted { get; init; }
    internal string? ConfirmedSequence { get; init; }
    internal bool SituationResolved { get; init; }

    // Only the active situation can be offered for reuse. Never take the last arbitrary message.
    public string? PracticeSituation => TraumaAcknowledged || GriefShared || PendingSituation is not null
        ? null
        : ActiveEpisode?.Text ?? SavedThoughtRecord?.Situation ?? FirstQuote;
    internal string? PendingSituation { get; init; }
    internal string? PreviousCrisisFragment { get; init; }
    internal DateTime? PreviousCrisisFragmentAtUtc { get; init; }

    /// <summary>Short excerpts, optionally tagged with a theme, person or event, beyond the rolling recent-text window.</summary>
    internal IReadOnlyList<CompanionContextNote> ContextNotes { get; init; } = [];
    internal int? ActiveEpisodeTurn { get; init; }
    internal int? PlanEpisodeTurn { get; init; }
    internal IReadOnlyList<int> PendingEpisodeTurns { get; init; } = [];

    internal CompanionContextNote? ActiveEpisode => ActiveEpisodeTurn is { } turn
        ? ContextNotes.FirstOrDefault(note => note.EpisodeTurn == turn)
        : null;

    /// <summary>Turn of the last earlier excerpt explicitly recalled to the person.</summary>
    internal int LastRecalledContextTurn { get; init; }

    /// <summary>Technique started from this chat whose result the companion still wants to ask about.</summary>
    public string? PendingPractice { get; init; }
    public DateTime? PendingPracticeStartedUtc { get; init; }
    internal Guid? PendingPracticeLaunchId { get; init; }
    internal int? PracticeBaseline { get; init; }
    internal DateTime? LastIntensityAtUtc { get; init; }

    public string? OfferedPrimary { get; init; }
    public string? OfferedAlternative { get; init; }

    /// <summary>Who the conversation is about (a <c>CompanionPerson</c> name), if it has come up.</summary>
    public string? Person { get; init; }

    /// <summary>The second state of a mixed feeling (a <c>CompanionEmotion</c> name), or Unknown.</summary>
    public string Secondary { get; init; } = "Unknown";

    /// <summary>The first eligible non-trauma excerpt, used for at most one later callback when the conversation allows it.</summary>
    public string? FirstQuote { get; init; }

    /// <summary>User turn at which the last summary was offered.</summary>
    public int LastRecapTurn { get; init; }

    public bool CallbackAsked { get; init; }

    /// <summary>The companion's last message asked something, so a bare "yes" / "no" is an answer to it.</summary>
    public bool QuestionPending { get; init; }

    /// <summary>How the person asked to be called, if they said so. Used sparingly, like a friend would.</summary>
    public string? UserName { get; init; }

    /// <summary>The companion has just asked for a name, so a short reply may be one.</summary>
    public bool NamePending { get; init; }

    /// <summary>The last question the companion asked, so "what?" / "repeat" can be answered.</summary>
    public string? LastQuestion { get; init; }

    /// <summary>Beginnings of the latest companion messages, used to avoid saying the same thing twice in a row.</summary>
    public IReadOnlyList<string> RecentReplies { get; init; } = [];

    /// <summary>The practice whose result the companion asked about last; if the tension dropped, it becomes a helped practice.</summary>
    public string? LastPractice { get; init; }

    /// <summary>The last practice launched from this chat, retained after feedback to avoid immediately promoting it again.</summary>
    public string? LastLaunchedPractice { get; init; }

    internal string? LastUnhelpfulPractice { get; init; }

    /// <summary>Practices in this chat after which the tension dropped.</summary>
    public IReadOnlyList<string> HelpedPractices { get; init; } = [];

    /// <summary>The practice that has helped this person most across chats, loaded when the chat starts.</summary>
    public string? PreferredPractice { get; init; }

    /// <summary>The companion has already said "last time this helped you" in this chat.</summary>
    public bool PreferredMentioned { get; init; }

    /// <summary>A complementary resource (test, body check, quote, calming audio) already offered once in this chat,
    /// so the companion does not repeat the same kind of suggestion at every practice offer.</summary>
    public string? OfferedResource { get; init; }

    /// <summary>The companion has already logged a mood entry to the journal from this chat, or offered to and been declined
    /// implicitly by moving on — either way, it does not ask again in the same conversation.</summary>
    /// <summary>The person said they do not want practices: no automatic offers, only when they ask.</summary>
    public bool PracticesDeclined { get; init; }
    internal CompanionDecision? Decision { get; init; }
    internal CompanionUserDecision? StandaloneUserDecision { get; init; }
    internal CompanionUserDecision? UserDecision => ActiveEpisode is { } active
        ? active.UserDecision : StandaloneUserDecision;

    internal CompanionState WithUserDecision(CompanionUserDecision? decision) =>
        ActiveEpisode is { } active
            ? this with { ContextNotes = ContextNotes.Select(note => note == active ? note with { UserDecision = decision } : note).ToArray() }
            : this with { StandaloneUserDecision = decision };

    /// <summary>The person asked to avoid breathing/body-focused practices in this conversation.</summary>
    public bool AvoidsBodyFocus { get; init; }

    /// <summary>The note about talking to a doctor or psychologist was already given in this chat.</summary>
    public bool ProfessionalHelpNoted { get; init; }

    /// <summary>The person told us someone died: no scales, no practice offers, no quick fixes until they ask for them.</summary>
    public bool GriefShared { get; init; }

    public bool JournalLogged { get; init; }

    /// <summary>What happened, as a <c>CompanionEvent</c> name (the "case card"); null until the person describes something.</summary>
    public string? Event { get; init; }

    /// <summary>What the person needs from the conversation: "vent", "understand" or "calm"; null until they said.</summary>
    public string? Goal { get; init; }

    public bool GoalAsked { get; init; }

    /// <summary>Id of the question the companion has just asked, so a short answer is read against it. Cleared by any reply that asks nothing new.</summary>
    public string? LastQuestionId { get; init; }
    internal PracticeReview[] Reviews { get; init; } = [];
    internal int? ImmediateEffect { get; init; }
    internal int? LaterEffect { get; init; }

    /// <summary>How tense the person rated themselves at the end of the previous chat; compared with the first rating of this one.</summary>
    public int? PreviousIntensity { get; init; }

    /// <summary>A guided exercise run inside the chat ("think": checking a thought, "solve": problem solving), or null.</summary>
    public string? Protocol { get; init; }

    /// <summary>Which question of the exercise was asked last.</summary>
    public int ProtocolStep { get; init; }

    /// <summary>The person's answers in the exercise so far, in order.</summary>
    public IReadOnlyList<string> ProtocolNotes { get; init; } = [];

    /// <summary>How much the person believed the thought at the start of a thought check.</summary>
    public int? ProtocolBelief { get; init; }

    /// <summary>A guided exercise was offered in this chat; it is offered once.</summary>
    public bool ProtocolOffered { get; init; }

    /// <summary>A step the person decided on in this chat, to be asked about in the next one.</summary>
    public string? NewPlan { get; init; }

    /// <summary>The step decided on in an earlier chat that this chat opened by asking about.</summary>
    public string? OpenPlan { get; init; }
    public string? OpenPlanAt { get; init; }
    public bool HasManualTitle { get; init; }
    internal DateTime? ManualTitleChangedAtUtc { get; init; }
    internal DateTime? DialogueChangedAtUtc { get; init; }
    // Null represents older local chats. An empty key suppresses buttons when their provenance is unknown.
    internal string? PromptKey { get; init; }

    public bool CanUseQuickReplies(ChatMessageDTO message) =>
        message.Role == ChatRole.Companion && message.QuickReplies.Count > 0
        && (PromptKey is null || (PromptKey.Length > 0 && PromptKey == GetPromptKey(message)));

    internal static string GetPromptKey(ChatMessageDTO message)
    {
        if (message.Role != ChatRole.Companion || ChatQuickReplyJson.Serialize(message.QuickReplies) is not { } replies)
        {
            return string.Empty;
        }

        DateTime time = (message.OriginalCreatedAt ?? message.CreatedAt).ToUniversalTime();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{time:O}:{message.Text.Length}:{message.Text}{replies}")));
    }

    /// <summary>The earlier step has been asked about and answered: it is no longer remembered.</summary>
    public bool PlanResolved { get; init; }

    /// <summary>A questionnaire was suggested in this chat because heavy days kept coming back.</summary>
    public bool TestSuggested { get; init; }

    /// <summary>An article was suggested in this chat.</summary>
    public bool ArticleOffered { get; init; }

    /// <summary>A hard event was mentioned and answered in a trauma-informed way: "what happened?" is not asked any more in this chat.</summary>
    public bool TraumaAcknowledged { get; init; }

    /// <summary>The topic this chat was counted under in the memory of recurring topics; a chat counts once (<see cref="RecurringTopics"/>).</summary>
    public string? TopicCounted { get; init; }

    /// <summary>The companion has said in this chat that a topic keeps coming back; it says so once.</summary>
    public bool PatternNoted { get; init; }

    /// <summary>
    /// The serialized <see cref="Chat.TraumaNotes"/> from the memory between chats. Loaded from the memory every turn and written back when it
    /// changes, so it is deliberately not part of <see cref="Serialize"/>: the chat's own copy would only go stale.
    /// </summary>
    public string? TraumaNotes { get; init; }

    public CompanionState WithText(string text) => this with
    {
        Turns = Turns + 1,
        RecentTexts = [.. RecentTexts.TakeLast(MaxRecentTexts - 1), text]
    };

    public CompanionState WithAsked(string questionId)
    {
        List<string> asked = AskedQuestions
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .TakeLast(MaxAsked)
            .ToList();
        if (!asked.Contains(questionId, StringComparer.Ordinal))
        {
            asked.Add(questionId);
            if (asked.Count > MaxAsked)
            {
                asked.RemoveAt(0);
            }
        }

        return asked.SequenceEqual(AskedQuestions, StringComparer.Ordinal) ? this : this with { AskedQuestions = asked };
    }

    internal CompanionState RememberContextNote(string? text, string? theme, string? person, string? contextEvent)
    {
        if (ActiveEpisode is not null)
        {
            return this;
        }

        string excerpt = text?.Trim() ?? string.Empty;
        if (excerpt.Length < 8)
        {
            return this;
        }

        List<CompanionContextNote> notes = ContextNotes.OrderBy(note => note.Turn).ToList();
        string storedExcerpt = excerpt[..Math.Min(excerpt.Length, 110)];
        List<int> matchingIndexes = notes
            .Select((note, index) => (note, index))
            .Where(item => item.note.EpisodeTurn is null && SameContext(item.note, theme, person, contextEvent))
            .Select(item => item.index)
            .ToList();
        int duplicateIndex = notes.FindLastIndex(note =>
            string.Equals(note.Text, storedExcerpt, StringComparison.OrdinalIgnoreCase)
            && note.EpisodeTurn is null && SameContext(note, theme, person, contextEvent));

        if (matchingIndexes.Count > 0)
        {
            int lastActiveTurn = matchingIndexes.Max(index => notes[index].LastActiveTurn);
            if (Turns - lastActiveTurn < ContextNoteRefreshTurns)
            {
                return this;
            }

            foreach (int index in matchingIndexes)
            {
                notes[index] = notes[index] with { LastActiveTurn = Turns };
            }

            if (duplicateIndex >= 0)
            {
                return this with { ContextNotes = KeepContextNotes(notes) };
            }
        }

        if (matchingIndexes.Count >= MaxNotesPerContext)
        {
            notes.RemoveAt(matchingIndexes[^1]);
        }

        CompanionContextNote note = new(Turns, storedExcerpt, theme, person, contextEvent, Turns);
        notes.Add(note);
        return this with { ContextNotes = KeepContextNotes(notes) };
    }

    internal CompanionState RememberDatedEpisode(string text, string? theme, string person, string contextEvent, DateOnly date)
    {
        int turn = Turns + 1;
        string excerpt = text.Trim();
        if (excerpt.Length < 8)
        {
            return this;
        }

        CompanionContextNote note = new(turn, excerpt[..Math.Min(excerpt.Length, 110)], theme, person, contextEvent, turn, turn, date);
        return this with { ActiveEpisodeTurn = turn, ContextNotes = KeepContextNotes([.. ContextNotes, note]) };
    }

    internal CompanionState SaveEpisodeProgress(bool activity)
    {
        CompanionContextNote? active = ActiveEpisode;
        // Event questions have a stable id and can be recreated without storing assistant text.
        string? pendingQuestion = QuestionPending && LastQuestionId?.StartsWith("e:", StringComparison.Ordinal) == true
            ? LastQuestionId : null;
        if (active is null || (active.Goal == Goal && active.LastPractice == LastLaunchedPractice
            && active.LastUnhelpfulPractice == LastUnhelpfulPractice
            && active.PendingQuestion == pendingQuestion && ReferenceEquals(active.AskedQuestions, AskedQuestions)
            && (!activity || active.LastActiveTurn == Turns)))
        {
            return this;
        }

        return this with
        {
            ContextNotes = ContextNotes.Select(note => note == active
                ? note with
                {
                    Goal = Goal,
                    LastPractice = LastLaunchedPractice,
                    LastUnhelpfulPractice = LastUnhelpfulPractice,
                    AskedQuestions = AskedQuestions,
                    PendingQuestion = pendingQuestion,
                    LastActiveTurn = activity ? Turns : note.LastActiveTurn
                }
                : note).ToArray()
        };
    }

    private static bool SameContext(CompanionContextNote left, CompanionContextNote right) =>
        left.EpisodeTurn is not null || right.EpisodeTurn is not null
            ? left.EpisodeTurn == right.EpisodeTurn
            : SameContext(left, right.Theme, right.Person, right.Event);

    private static CompanionContextNote[] KeepContextNotes(IReadOnlyList<CompanionContextNote> notes)
    {
        List<CompanionContextNote> kept = [];
        foreach (CompanionContextNote candidate in notes.OrderBy(note => note.Turn))
        {
            if (!kept.Any(anchor => SameContext(candidate, anchor)))
            {
                kept.Add(candidate);
            }
        }

        // Rank context anchors by latest activity so a returning topic keeps its early reference even after other topics appear.
        kept = kept
            .Select(anchor => (
                Anchor: anchor,
                LastTurn: notes
                    .Where(candidate => SameContext(candidate, anchor))
                    .Max(candidate => candidate.LastActiveTurn)))
            .OrderBy(item => item.LastTurn)
            .ThenBy(item => item.Anchor.Turn)
            .TakeLast(MaxContextNotes)
            .Select(item => item.Anchor)
            .ToList();
        foreach (CompanionContextNote candidate in notes.OrderByDescending(note => note.Turn))
        {
            if (kept.Count >= MaxContextNotes)
            {
                break;
            }

            if (!kept.Any(existing => existing.Turn == candidate.Turn))
            {
                kept.Add(candidate);
            }
        }

        return kept.OrderBy(note => note.Turn).ToArray();
    }

    private static bool SameContext(CompanionContextNote note, string? theme, string? person, string? contextEvent)
    {
        if (theme is null && person is null && contextEvent is null)
        {
            return note.Theme is null && note.Person is null && note.Event is null;
        }

        if (contextEvent is not null)
        {
            return note.Event == contextEvent
                && (person is null || note.Person is null || note.Person == person)
                && (theme is null || note.Theme is null || note.Theme == theme);
        }

        if (person is not null)
        {
            return note.Event is null && note.Person == person && (theme is null || note.Theme is null || note.Theme == theme);
        }

        return theme is not null && note.Event is null && note.Person is null && note.Theme == theme;
    }

    public string Serialize()
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter w = new(buffer))
        {
            w.WriteStartObject();
            w.WriteNumber("turns", Turns);
            w.WriteNumber("greetings", Greetings);
            w.WriteString("emotion", Emotion);
            w.WriteBoolean("emotionCleared", EmotionExplicitlyCleared);
            WriteOptional(w, "theme", Theme);
            WriteOptional(w, "first", FirstIntensity);
            WriteOptional(w, "last", LastIntensity);
            w.WriteBoolean("switchedTopic", HasSwitchedTopic);
            WriteOptional(w, "topicFirstIntensity", TopicFirstIntensity);
            w.WriteNumber("sinceOffer", TurnsSinceOffer);
            w.WriteNumber("unknownStreak", UnknownStreak);
            w.WriteNumber("unclearStreak", UnclearStreak);
            w.WriteBoolean("scaleAsked", ScaleAsked);
            w.WriteBoolean("awaitingPost", AwaitingPostPracticeRating);
            WriteArray(w, "asked", AskedQuestions);
            WriteArray(w, "recent", RecentTexts);
            if (SavedThoughtRecord is { } record)
            {
                w.WriteString("journalSituation", record.Situation);
                w.WriteString("journalConclusion", record.Conclusion);
                WriteOptional(w, "journalLaterEvent", record.LaterEvent);
                WriteOptional(w, "journalLaterConclusion", record.LaterConclusion);
            }
            WriteOptional(w, "previousCrisisFragment", PreviousCrisisFragment);
            WriteOptional(w, "previousCrisisFragmentAt", PreviousCrisisFragmentAtUtc?.ToString("O"));
            WriteContextNotes(w, ContextNotes);
            WriteOptional(w, "activeEpisode", ActiveEpisodeTurn);
            WriteOptional(w, "planEpisode", PlanEpisodeTurn);
            if (PendingEpisodeTurns.Count > 0)
            {
                w.WriteStartArray("pendingEpisodes");
                foreach (int turn in PendingEpisodeTurns)
                {
                    w.WriteNumberValue(turn);
                }

                w.WriteEndArray();
            }
            w.WriteNumber("lastContextRecall", LastRecalledContextTurn);
            WriteOptional(w, "pending", PendingPractice);
            WriteOptional(w, "pendingAt", PendingPracticeStartedUtc?.ToUniversalTime().ToString("O"));
            WriteOptional(w, "pendingPracticeLaunch", PendingPracticeLaunchId?.ToString("D"));
            WriteOptional(w, "practiceBaseline", PracticeBaseline);
            WriteOptional(w, "lastIntensityAt", LastIntensityAtUtc?.ToString("O"));
            WriteOptional(w, "primary", OfferedPrimary);
            WriteOptional(w, "alternative", OfferedAlternative);
            WriteOptional(w, "person", Person);
            w.WriteString("secondary", Secondary);
            WriteOptional(w, "firstQuote", FirstQuote);
            w.WriteNumber("lastRecap", LastRecapTurn);
            w.WriteBoolean("callbackAsked", CallbackAsked);
            w.WriteBoolean("questionPending", QuestionPending);
            WriteOptional(w, "userName", UserName);
            w.WriteBoolean("namePending", NamePending);
            WriteOptional(w, "lastQuestion", LastQuestion);
            WriteArray(w, "recentReplies", RecentReplies);
            WriteOptional(w, "lastPractice", LastPractice);
            WriteOptional(w, "lastLaunchedPractice", LastLaunchedPractice);
            WriteOptional(w, "lastUnhelpfulPractice", LastUnhelpfulPractice);
            WriteArray(w, "helped", HelpedPractices);
            WriteOptional(w, "preferred", PreferredPractice);
            w.WriteBoolean("preferredMentioned", PreferredMentioned);
            WriteOptional(w, "offeredResource", OfferedResource);
            w.WriteBoolean("journalLogged", JournalLogged);
            w.WriteBoolean("grief", GriefShared);
            w.WriteBoolean("declined", PracticesDeclined);
            CompanionUserDecision.Write(w, StandaloneUserDecision);
            if (Decision is { } decision && decision.Turn <= Turns)
            {
                w.WriteString("decisionKind", decision.Kind.ToString());
                w.WriteNumber("decisionTurn", decision.Turn);
                w.WriteBoolean("decisionFirstUnavailable", decision.FirstUnavailable);
                w.WriteBoolean("decisionSecondUnavailable", decision.SecondUnavailable);
            }
            w.WriteBoolean("avoidBodyFocus", AvoidsBodyFocus);
            w.WriteBoolean("helpNoted", ProfessionalHelpNoted);
            WriteOptional(w, "event", Event);
            WriteOptional(w, "goal", Goal);
            w.WriteBoolean("goalAsked", GoalAsked);
            w.WriteBoolean("pauseQuestions", PauseQuestions);
            w.WriteBoolean("briefReplies", BriefReplies);
            w.WriteBoolean("eventCheckIn", EventCheckIn);
            WriteOptional(w, "lastQuestionId", LastQuestionId);
            WriteOptional(w, "pendingSituation", PendingSituation);
            WriteOptional(w, "prevIntensity", PreviousIntensity);
            WriteOptional(w, "protocol", Protocol);
            w.WriteNumber("protocolStep", ProtocolStep);
            WriteArray(w, "protocolNotes", ProtocolNotes);
            WriteOptional(w, "checkedConclusion", CheckedConclusion);
            WriteOptional(w, "prediction", Prediction);
            WriteOptional(w, "predictionRating", PredictionRating);
            WriteOptional(w, "experimentSummary", ExperimentSummary);
            WriteOptional(w, "patternCounted", PatternCounted);
            WriteOptional(w, "confirmedSequence", ConfirmedSequence);
            w.WriteBoolean("situationResolved", SituationResolved);
            WriteOptional(w, "protocolBelief", ProtocolBelief);
            w.WriteBoolean("protocolOffered", ProtocolOffered);
            WriteOptional(w, "newPlan", NewPlan);
            WriteOptional(w, "openPlan", OpenPlan);
            WriteOptional(w, "openPlanAt", OpenPlanAt);
            if (HasManualTitle)
            {
                w.WriteBoolean("manualTitle", true);
                WriteOptional(w, "manualTitleChangedAt", ManualTitleChangedAtUtc?.ToString("O"));
            }
            WriteOptional(w, "dialogueChangedAt", DialogueChangedAtUtc?.ToString("O"));
            if (PromptKey is not null)
            {
                w.WriteString("promptKey", PromptKey);
            }
            w.WriteBoolean("planResolved", PlanResolved);
            w.WriteBoolean("testSuggested", TestSuggested);
            w.WriteBoolean("articleOffered", ArticleOffered);
            w.WriteBoolean("traumaAcknowledged", TraumaAcknowledged);
            WriteOptional(w, "topicCounted", TopicCounted);
            w.WriteBoolean("patternNoted", PatternNoted);
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>Restores a state; a missing or damaged blob yields a fresh state instead of an error.</summary>
    public static CompanionState Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new CompanionState();
        }

        try
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement r = doc.RootElement;
            CompanionState state = new()
            {
                Turns = Int(r, "turns") ?? 0,
                Greetings = Int(r, "greetings") ?? 0,
                Emotion = EnumName<CompanionEmotion>(r, "emotion") ?? nameof(CompanionEmotion.Unknown),
                EmotionExplicitlyCleared = Bool(r, "emotionCleared"),
                Theme = EnumName<CompanionTheme>(r, "theme"),
                FirstIntensity = Int(r, "first"),
                LastIntensity = Int(r, "last"),
                HasSwitchedTopic = Bool(r, "switchedTopic"),
                TopicFirstIntensity = Int(r, "topicFirstIntensity"),
                TurnsSinceOffer = Int(r, "sinceOffer") ?? 99,
                UnknownStreak = Int(r, "unknownStreak") ?? 0,
                UnclearStreak = Int(r, "unclearStreak") ?? 0,
                ScaleAsked = Bool(r, "scaleAsked"),
                AwaitingPostPracticeRating = Bool(r, "awaitingPost"),
                AskedQuestions = Array(r, "asked").Distinct(StringComparer.Ordinal).TakeLast(MaxAsked).ToArray(),
                RecentTexts = Array(r, "recent"),
                SavedThoughtRecord = Str(r, "journalSituation") is { } situation && Str(r, "journalConclusion") is { } conclusion
                    ? new CompanionInput.ThoughtRecord(situation, conclusion, Str(r, "journalLaterEvent"), Str(r, "journalLaterConclusion"))
                    : null,
                PreviousCrisisFragment = Str(r, "previousCrisisFragment"),
                PreviousCrisisFragmentAtUtc = ReadUtc(r, "previousCrisisFragmentAt"),
                ContextNotes = ReadContextNotes(r, Int(r, "turns") ?? 0),
                ActiveEpisodeTurn = Int(r, "activeEpisode"),
                PlanEpisodeTurn = Int(r, "planEpisode"),
                PendingEpisodeTurns = ReadPendingEpisodeTurns(r),
                LastRecalledContextTurn = Int(r, "lastContextRecall") ?? 0,
                PendingPractice = EnumName<TechniqueId>(r, "pending"),
                PendingPracticeLaunchId = Guid.TryParse(Str(r, "pendingPracticeLaunch"), out Guid launch) ? launch : null,
                PracticeBaseline = Int(r, "practiceBaseline") is >= 0 and <= 10 and { } baseline ? baseline : null,
                LastIntensityAtUtc = ReadUtc(r, "lastIntensityAt"),
                PendingPracticeStartedUtc = Str(r, "pendingAt") is { } at
                    && DateTime.TryParse(at, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime parsed)
                        ? parsed.ToUniversalTime()
                        : null,
                OfferedPrimary = EnumName<TechniqueId>(r, "primary"),
                OfferedAlternative = EnumName<TechniqueId>(r, "alternative"),
                Person = EnumName<CompanionPerson>(r, "person"),
                Secondary = EnumName<CompanionEmotion>(r, "secondary") ?? nameof(CompanionEmotion.Unknown),
                FirstQuote = Str(r, "firstQuote"),
                LastRecapTurn = Int(r, "lastRecap") ?? 0,
                CallbackAsked = Bool(r, "callbackAsked"),
                QuestionPending = Bool(r, "questionPending"),
                UserName = Str(r, "userName"),
                NamePending = Bool(r, "namePending"),
                LastQuestion = Str(r, "lastQuestion"),
                RecentReplies = Array(r, "recentReplies"),
                LastPractice = EnumName<TechniqueId>(r, "lastPractice"),
                LastLaunchedPractice = EnumName<TechniqueId>(r, "lastLaunchedPractice"),
                LastUnhelpfulPractice = EnumName<TechniqueId>(r, "lastUnhelpfulPractice"),
                HelpedPractices = Array(r, "helped")
                    .Select(name => Enum.TryParse(name, out TechniqueId id) && Enum.IsDefined(id) ? id.ToString() : null)
                    .OfType<string>()
                    .ToArray(),
                PreferredPractice = EnumName<TechniqueId>(r, "preferred"),
                PreferredMentioned = Bool(r, "preferredMentioned"),
                OfferedResource = Str(r, "offeredResource"),
                JournalLogged = Bool(r, "journalLogged"),
                GriefShared = Bool(r, "grief"),
                PracticesDeclined = Bool(r, "declined"),
                Decision = ReadDecision(r),
                StandaloneUserDecision = CompanionUserDecision.Read(r),
                AvoidsBodyFocus = Bool(r, "avoidBodyFocus"),
                ProfessionalHelpNoted = Bool(r, "helpNoted"),
                Event = EnumName<CompanionEvent>(r, "event"),
                Goal = Str(r, "goal"),
                GoalAsked = Bool(r, "goalAsked"),
                PauseQuestions = Bool(r, "pauseQuestions"),
                BriefReplies = Bool(r, "briefReplies"),
                EventCheckIn = Bool(r, "eventCheckIn"),
                LastQuestionId = Str(r, "lastQuestionId"),
                PendingSituation = Str(r, "pendingSituation") is { Length: > 0 and <= 500 } pending ? pending : null,
                PreviousIntensity = Int(r, "prevIntensity"),
                Protocol = Str(r, "protocol"),
                ProtocolStep = Int(r, "protocolStep") ?? 0,
                ProtocolNotes = Array(r, "protocolNotes"),
                CheckedConclusion = Str(r, "checkedConclusion"),
                Prediction = Str(r, "prediction"),
                PredictionRating = Int(r, "predictionRating"),
                ExperimentSummary = Str(r, "experimentSummary"),
                PatternCounted = Str(r, "patternCounted"),
                ConfirmedSequence = Str(r, "confirmedSequence"),
                SituationResolved = Bool(r, "situationResolved"),
                ProtocolBelief = Int(r, "protocolBelief"),
                ProtocolOffered = Bool(r, "protocolOffered"),
                NewPlan = Str(r, "newPlan"),
                OpenPlan = Str(r, "openPlan"),
                OpenPlanAt = Str(r, "openPlanAt"),
                HasManualTitle = Bool(r, "manualTitle"),
                ManualTitleChangedAtUtc = ReadUtc(r, "manualTitleChangedAt"),
                DialogueChangedAtUtc = ReadUtc(r, "dialogueChangedAt"),
                PromptKey = Str(r, "promptKey"),
                PlanResolved = Bool(r, "planResolved"),
                TestSuggested = Bool(r, "testSuggested"),
                ArticleOffered = Bool(r, "articleOffered"),
                TraumaAcknowledged = Bool(r, "traumaAcknowledged"),
                TopicCounted = Str(r, "topicCounted"),
                PatternNoted = Bool(r, "patternNoted")
            };

            return HasValidProtocolState(state.Protocol, state.ProtocolStep, state.ProtocolBelief)
                ? state
                : state with { Protocol = null, ProtocolStep = 0, ProtocolNotes = [], ProtocolBelief = null };
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return new CompanionState();
        }
    }

    private static void WriteOptional(Utf8JsonWriter w, string name, string? value)
    {
        if (value is not null)
        {
            w.WriteString(name, value);
        }
    }

    private static void WriteOptional(Utf8JsonWriter w, string name, int? value)
    {
        if (value is { } v)
        {
            w.WriteNumber(name, v);
        }
    }

    private static void WriteArray(Utf8JsonWriter w, string name, IReadOnlyList<string> values)
    {
        w.WriteStartArray(name);
        foreach (string value in values)
        {
            w.WriteStringValue(value);
        }

        w.WriteEndArray();
    }

    private static CompanionDecision? ReadDecision(JsonElement state) =>
        Int(state, "decisionTurn") is > 0 and { } turn && turn <= Int(state, "turns")
        && Enum.TryParse(Str(state, "decisionKind"), out CompanionDecisionKind kind) && Enum.IsDefined(kind)
            ? new(kind, turn, Bool(state, "decisionFirstUnavailable"), Bool(state, "decisionSecondUnavailable"))
            : null;

    private static int[] ReadPendingEpisodeTurns(JsonElement state) =>
        state.TryGetProperty("pendingEpisodes", out JsonElement pending) && pending.ValueKind == JsonValueKind.Array
            ? pending.EnumerateArray().Take(MaxContextNotes)
                .Where(item => item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out int turn) && turn > 0)
                .Select(item => item.GetInt32()).Distinct().ToArray()
            : [];

    private static void WriteContextNotes(Utf8JsonWriter w, IReadOnlyList<CompanionContextNote> notes)
    {
        w.WriteStartArray("contextNotes");
        foreach (CompanionContextNote note in notes.TakeLast(MaxContextNotes))
        {
            w.WriteStartObject();
            w.WriteNumber("turn", note.Turn);
            w.WriteNumber("activeTurn", note.LastActiveTurn);
            w.WriteString("text", note.Text);
            WriteOptional(w, "theme", note.Theme);
            WriteOptional(w, "person", note.Person);
            WriteOptional(w, "event", note.Event);
            if (note.EpisodeTurn is { } episode && note.EpisodeDate is { } date)
            {
                w.WriteNumber("episode", episode);
                w.WriteString("episodeDate", date.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
                WriteOptional(w, "episodeGoal", note.Goal);
                WriteOptional(w, "episodePractice", note.LastPractice);
                WriteOptional(w, "episodeUnhelpfulPractice", note.LastUnhelpfulPractice);
                WriteOptional(w, "episodeQuestion", note.PendingQuestion);
                CompanionUserDecision.Write(w, note.UserDecision);
                if (note.AskedQuestions is { Count: > 0 } asked)
                {
                    WriteArray(w, "episodeAsked", asked);
                }
            }
            w.WriteEndObject();
        }

        w.WriteEndArray();
    }

    private static CompanionContextNote[] ReadContextNotes(JsonElement e, int stateTurn)
    {
        if (!e.TryGetProperty("contextNotes", out JsonElement notes) || notes.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        List<CompanionContextNote> result = [];
        foreach (JsonElement item in notes.EnumerateArray().TakeLast(MaxContextNotes))
        {
            if (item.ValueKind != JsonValueKind.Object || Int(item, "turn") is not { } turn || turn <= 0 || turn > stateTurn)
            {
                continue;
            }

            int lastActiveTurn = Int(item, "activeTurn") is { } activeTurn
                && activeTurn >= turn && activeTurn <= stateTurn ? activeTurn : turn;
            string? storedText = Str(item, "text");
            if (string.IsNullOrWhiteSpace(storedText))
            {
                continue;
            }

            string excerpt = storedText.Trim();
            if (excerpt.Length >= 8)
            {
                bool dated = DateOnly.TryParseExact(Str(item, "episodeDate"), "O", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out DateOnly date)
                    && Int(item, "episode") == turn;
                result.Add(new CompanionContextNote(
                    turn,
                    excerpt[..Math.Min(excerpt.Length, 110)],
                    EnumName<CompanionTheme>(item, "theme"),
                    EnumName<CompanionPerson>(item, "person"),
                    EnumName<CompanionEvent>(item, "event"),
                    lastActiveTurn,
                    dated ? turn : null,
                    dated ? date : null,
                    dated ? Str(item, "episodeGoal") : null,
                    dated ? EnumName<TechniqueId>(item, "episodePractice") : null,
                    dated ? Array(item, "episodeAsked").Distinct(StringComparer.Ordinal).TakeLast(MaxAsked).ToArray() : null,
                    dated ? Str(item, "episodeQuestion") : null,
                    dated ? CompanionUserDecision.Read(item) : null,
                    dated ? EnumName<TechniqueId>(item, "episodeUnhelpfulPractice") : null));
            }
        }

        return result.ToArray();
    }

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out JsonElement p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

    private static DateTime? ReadUtc(JsonElement e, string name) =>
        DateTime.TryParse(Str(e, name), null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime result)
            ? result.ToUniversalTime()
            : null;

    private static string? EnumName<TEnum>(JsonElement e, string name) where TEnum : struct, Enum =>
        Str(e, name) is { } text && Enum.TryParse(text, out TEnum value) && Enum.IsDefined(value) ? value.ToString() : null;

    private static int? Int(JsonElement e, string name) =>
        e.TryGetProperty(name, out JsonElement p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out int v) ? v : null;

    private static bool Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out JsonElement p) && p.ValueKind == JsonValueKind.True;

    internal static bool HasValidProtocolState(string? protocol, int step, int? belief) => protocol switch
    {
        CompanionProtocolContent.Think => step is >= 0 and <= CompanionProtocolContent.ThinkBeliefAfter
            && (step <= CompanionProtocolContent.ThinkBeliefBefore || belief is >= 0 and <= 10),
        CompanionProtocolContent.Deeper => step is >= 0 and < CompanionProtocolContent.DeeperSteps && belief is null,
        CompanionProtocolContent.Solve => step is >= 0 and < CompanionProtocolContent.SolveSteps && belief is null,
        CompanionProtocolContent.NextStep => step == 0 && belief is null,
        CompanionProtocolContent.Experiment => step is 0 or 1 ? belief is null : step == 2 && belief is >= 0 and <= 10,
        CompanionProtocolContent.Review => step is 0 or 1 && belief is null,
        CompanionTraumaContent.Impact => step is >= CompanionTraumaContent.ImpactDistress and <= CompanionTraumaContent.ImpactBeliefAfter
            && (step <= CompanionTraumaContent.ImpactBeliefBefore || belief is >= 0 and <= 10),
        CompanionTraumaContent.Triggers => step is >= 0 and < CompanionTraumaContent.TriggerSteps && belief is null,
        null => true,
        _ => false
    };

    private static string[] Array(JsonElement e, string name) =>
        e.TryGetProperty(name, out JsonElement p) && p.ValueKind == JsonValueKind.Array
            ? p.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToArray()
            : [];
}

internal sealed record CompanionContextNote(
    int Turn, string Text, string? Theme, string? Person, string? Event, int LastActiveTurn,
    int? EpisodeTurn = null, DateOnly? EpisodeDate = null, string? Goal = null,
    string? LastPractice = null, IReadOnlyList<string>? AskedQuestions = null, string? PendingQuestion = null,
    CompanionUserDecision? UserDecision = null, string? LastUnhelpfulPractice = null);
