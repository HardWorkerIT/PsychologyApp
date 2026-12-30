using PsychologyApp.Application.Articles;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;

namespace PsychologyApp.Application.Chat;

public sealed partial class CompanionDialogue
{
    private ChatQuickReply Choice(string payload, string ru, string en) =>
        new(ChatQuickReplyKinds.Act, english ? en : ru, payload);

    private static string ReviewId(PracticeReview review) =>
        "later:" + review.At.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private CompanionReply? HandleGuide(CompanionState previous, string request, string text)
    {
        CompanionEmotion emotion = ParseEmotion(previous.Emotion);
        CompanionTheme? theme = ParseTheme(previous.Theme);
        CompanionState state = previous with { Turns = previous.Turns + 1 };
        if (request is "моя цепочка" or "my pattern")
        {
            return ListeningReply(previous, previous.ConfirmedSequence ?? (english
                ? "No confirmed pattern in this chat." : "В этом чате пока нет подтверждённой цепочки."));
        }
        if (request is "забудь цепочку" or "forget my pattern")
        {
            return ListeningReply(previous with { ConfirmedSequence = null },
                english ? "I won't use that pattern." : "Больше не буду использовать эту цепочку.");
        }
        if (request is "моя неделя" or "итоги недели" or "my week" or "weekly summary")
        {
            return GuideAction(state, "route:week", emotion, theme);
        }
        if (request is "мой маршрут" or "подбери маршрут" or "my route" or "what should i try next")
        {
            return GuideAction(state, "route:menu", emotion, theme);
        }
        if (request is "репетиция разговора" or "хочу отрепетировать разговор" or "practice a conversation" or "rehearse a conversation")
        {
            return GuideAction(state, "route:talk", emotion, theme);
        }
        if (request is "мы помирились" or "конфликт решен" or "эта ситуация разрешилась" or "we made up"
            or "the conflict is resolved" or "that situation is resolved")
        {
            var resolved = StartNewTopic(previous) with
            {
                ContextNotes = previous.ContextNotes.Where(n => previous.ActiveEpisodeTurn is { } turn
                    ? n.EpisodeTurn != turn : n.Person != previous.Person || n.Event != previous.Event || n.Theme != previous.Theme).ToArray(),
                PatternCounted = null, ConfirmedSequence = null, SituationResolved = true
            };
            return ListeningReply(resolved, english ? "Thanks for the update. I'll treat this situation as resolved."
                : "Спасибо, что рассказали. Буду считать эту ситуацию завершённой.");
        }

        if (!previous.QuestionPending || previous.LastQuestionId is not { } prompt || previous.PauseQuestions)
        {
            return null;
        }
        if (prompt == "chain-confirm" && request is "да" or "нет" or "не совсем" or "yes" or "no" or "not quite")
        {
            return GuideAction(state, request is "да" or "yes" ? "route:confirmed" : "route:reject", emotion, theme);
        }
        if (prompt.StartsWith("later:", StringComparison.Ordinal))
        {
            if (request is "пропустить" or "skip")
            {
                return GuideAction(state, "later:skip", emotion, theme);
            }
            if (ReadPracticeFeedback(request, out _) is { } feedback)
            {
                return GuideAction(state, $"later:{feedback}", emotion, theme);
            }
            return null;
        }
        if (!prompt.StartsWith("role:", StringComparison.Ordinal) && !prompt.StartsWith("chain-", StringComparison.Ordinal))
        {
            return null;
        }
        if (request is "стоп" or "хватит" or "закончить" or "stop" or "skip" or "пропустить")
        {
            return ListeningReply(previous, english ? "We can stop here." : "Остановимся здесь.");
        }
        if (TryReadTopicSwitch(text, out _) || UtteranceClassifier.IsUnderstandingCorrection(text)
            || NeedsSpecialCare(analyzer.Analyze(text)) || request.Length == 0)
        {
            return null;
        }
        if (prompt.StartsWith("role:", StringComparison.Ordinal))
        {
            return Rehearse(state, prompt, request, emotion, theme);
        }
        if (UtteranceClassifier.Classify(text, false) != Utterance.Statement)
        {
            return null;
        }

        state = previous.WithText(text);
        if (prompt == "chain-trigger")
        {
            return Reply([english ? "What do you usually do next?" : "Что вы обычно делаете в ответ?"],
                [], state with { LastQuestionId = "chain-response" }, emotion, theme);
        }
        if (prompt == "chain-response")
        {
            return Reply([english ? "What usually happens afterward?" : "Что обычно происходит потом?"],
                [], state with { LastQuestionId = "chain-result" }, emotion, theme);
        }
        if (prompt == "chain-result" && state.RecentTexts is [var trigger, var response, var result])
        {
            string sequence = $"{ClipPlan(trigger)} → {ClipPlan(response)} → {ClipPlan(result)}";
            return Reply([english ? $"{sequence}. Does this sequence fit?" : $"{sequence}. Верно ли получилось?"],
                [Choice("route:confirmed", "Да", "Yes"), Choice("route:reject", "Не совсем", "Not quite")],
                state with { LastQuestionId = "chain-confirm" }, emotion, theme);
        }
        return null;
    }

    private CompanionReply GuideAction(CompanionState state, string key, CompanionEmotion emotion, CompanionTheme? theme)
    {
        if (state.Protocol is not null)
        {
            return CompanionReply.Empty(state);
        }
        var previousPrompt = state.LastQuestionId;
        state = state with { LastQuestionId = null, OfferedPrimary = null, OfferedAlternative = null };
        if (key is "route:confirmed" or "route:reject")
        {
            if (previousPrompt != "chain-confirm" || state.RecentTexts.Count != 3)
            {
                return CompanionReply.Empty(state);
            }
            if (key == "route:reject")
            {
                return Reply([english ? "Let's set that sequence aside." : "Отложим эту версию."], [],
                    state with { ConfirmedSequence = null, RecentTexts = [] }, emotion, theme);
            }
            state = state with { ConfirmedSequence = string.Join(" → ", state.RecentTexts.Select(ClipPlan)) };
        }
        if (key.StartsWith("later:", StringComparison.Ordinal))
        {
            if (state.Reviews.FirstOrDefault() is not { } review || !review.Due(_time.GetUtcNow().UtcDateTime)
                || previousPrompt != ReviewId(review) || !state.QuestionPending)
            {
                return Reply([english ? "That check-in has closed." : "Этот вопрос уже закрыт."], [], state, emotion, theme);
            }
            int value = key switch { "later:1" => 1, "later:0" => 0, "later:-1" => -1, _ => 2 };
            string answer = value switch
            {
                -1 => english ? "I'm sorry it's harder now. We can leave that practice aside."
                    : "Жаль, что сейчас тяжелее. Отложим эту практику.",
                0 => english ? "No change. We can try another approach." : "Без изменений. Можно попробовать другой подход.",
                1 => english ? "I'm glad it feels easier now." : "Хорошо, что сейчас легче.",
                _ => english ? "Skipped." : "Пропустим."
            };
            return Reply([answer], [], state with { LaterEffect = value }, emotion, theme);
        }
        if (key == "route:week")
        {
            return Reply([PracticeReview.Summary(state.Reviews, _time.GetUtcNow().UtcDateTime, english)],
                [Choice("route:menu", "Мой маршрут", "My route")], state, emotion, theme);
        }
        if (key == "route:learn")
        {
            string language = english ? "en" : "ru";
            (string courseId, string articleId) = emotion switch
            {
                CompanionEmotion.Anger => (CourseIds.ConflictRepair, ArticleIds.AngerPause),
                CompanionEmotion.Guilt => (CourseIds.SelfCompassion, ArticleIds.SelfCriticism),
                CompanionEmotion.Anxiety or CompanionEmotion.Overthinking => (CourseIds.Anxiety, ArticleIds.Anxiety),
                _ => (CourseIds.ProblemPlanning, ArticleIds.WorryBeforeTask)
            };
            Course? course = ArticleContent.FindCourse(courseId, language);
            List<ChatQuickReply> materials = [];
            if (ArticleContent.Find(articleId, language) is { } article)
            {
                materials.Add(new(ChatQuickReplyKinds.Act, article.Title, "article:" + articleId));
            }
            if (course is not null)
            {
                materials.Add(new(ChatQuickReplyKinds.Act, course.Title, "route:course:" + courseId));
                if (course.TestId is "gad7" or "phq9" && !_recentlyTakenTests.Contains(course.TestId))
                {
                    materials.Add(new(ChatQuickReplyKinds.Act, course.TestName, "test:" + course.TestId));
                }
            }
            return Reply([english ? "Choose a resource for this topic." : "Выберите материал по теме."],
                materials, state, emotion, theme);
        }
        if (key.StartsWith("route:course:", StringComparison.Ordinal)
            && ArticleContent.FindCourse(key["route:course:".Length..], english ? "en" : "ru") is { } selected)
        {
            return new CompanionReply([selected.Title], [], new DialogueAction(DialogueActionKind.OpenCourse, CourseId: selected.Id),
                state, emotion, theme);
        }
        if (key == "route:talk")
        {
            return Reply([english ? "What would you like to rehearse?" : "Что хотите отрепетировать?"],
                [Choice("role:refuse", "Отказ", "Saying no"), Choice("role:request", "Просьбу", "A request"),
                 Choice("role:criticism", "Ответ на критику", "Handling criticism")],
                state with { LastQuestionId = "role-menu" }, emotion, theme);
        }
        if (key is "role:refuse" or "role:request" or "role:criticism")
        {
            string line = key switch
            {
                "role:refuse" => english ? "Can you cover my shift again?" : "Подменишь меня ещё раз?",
                "role:request" => english ? "I have a minute. What do you need?" : "У меня есть минутка. Что тебе нужно?",
                _ => english ? "This isn't what we agreed on. Why did you do that?" : "Мы договаривались о другом. Почему ты так сделал?"
            };
            return Reply([english ? $"I'll play your colleague. “{line}” How would you reply?"
                : $"Я сыграю коллегу. «{line}» Как ответите?"], [Choice("enough", "Закончить", "Stop")],
                state with { LastQuestionId = key }, emotion, theme);
        }
        if (key is not ("route:menu" or "route:confirmed"))
        {
            return CompanionReply.Empty(state);
        }

        List<ChatQuickReply> options = [];
        string intro = english ? "Where would you like to start?" : "С чего хочется начать?";
        if (state.CheckedConclusion is not null && !state.HasPendingStep && state.OpenPlan is null)
        {
            options.Add(Choice("protocol:experiment", "Проверить прогноз", "Test a prediction"));
            intro = english ? "You have a conclusion. You can test it in a small step." : "У вас есть вывод. Можно проверить его небольшим шагом.";
        }
        else if (state.Reviews.FirstOrDefault(r => emotion == CompanionEmotion.Unknown || r.Emotion == emotion) is { Effect: <= 0 })
        {
            options.Add(Choice("protocol:solve", "Найти другой шаг", "Find another step"));
            intro = english ? "The latest rating showed no relief. Let's consider another approach."
                : "По последней оценке легче не стало. Можно сменить подход.";
        }
        else
        {
            options.Add(CompanionProtocolContent.ThinkChip(english));
        }
        options.Add(Choice("route:talk", "Репетиция разговора", "Practice a conversation"));
        options.Add(Choice("route:learn", "Материалы по теме", "Related resources"));
        return Reply([intro], options, state, emotion, theme);
    }

    private CompanionReply Rehearse(CompanionState state, string prompt, string words, CompanionEmotion emotion, CompanionTheme? theme)
    {
        string role = prompt.Split('/')[0];
        bool second = prompt.EndsWith("/retry", StringComparison.Ordinal);
        bool clear = role switch
        {
            "role:refuse" => words is "нет" or "no" || ContainsMarker(words, "не могу", "не смогу", "не буду",
                "нет спасибо", "no thanks", "cant", "cannot", "wont"),
            "role:request" => ContainsMarker(words, "можешь", "можете", "пожалуйста", "помоги", "could you", "please", "can you"),
            _ => ContainsMarker(words, "что именно", "уточни", "уточните", "пример", "which part", "example", "what exactly")
        };
        string response = (role, clear) switch
        {
            ("role:refuse", true) => english ? "“Even just for an hour?” Try holding the boundary." : "«Даже на час?» Попробуйте сохранить границу.",
            ("role:refuse", false) => english ? "“So can I count on you?” Try a direct answer." : "«Так я могу на тебя рассчитывать?» Попробуйте ответить прямо.",
            ("role:request", true) => english ? "“When do you need it?”" : "«К какому сроку?»",
            ("role:request", false) => english ? "“What exactly could I do?”" : "«Что именно я могу сделать?»",
            (_, true) => english ? "“The deadline changed and I didn't hear about it.”" : "«Срок изменился, а я об этом не узнал».",
            _ => english ? "Try asking for one example." : "Попробуйте попросить один конкретный пример."
        };
        if (!second)
        {
            return Reply([response + (english ? " What would you say?" : " Как ответите?")],
                [Choice("enough", "Закончить", "Stop")], state with { LastQuestionId = role + "/retry" }, emotion, theme);
        }
        string example = role switch
        {
            "role:refuse" => english ? "I can't cover today." : "Сегодня я не смогу тебя подменить.",
            "role:request" => english ? "Could you check the report by Friday?" : "Можешь проверить отчёт до пятницы?",
            _ => english ? "Let's agree on how to share changes." : "Давай договоримся, как сообщать об изменениях."
        };
        string feedback = role switch
        {
            "role:refuse" when clear => english ? "A brief refusal can stand on its own." : "Короткий отказ можно оставить без объяснений.",
            "role:refuse" => english ? "Check whether your colleague could hear this as a yes." : "Проверьте, можно ли принять ответ за согласие.",
            "role:request" => english ? "Check whether the task and deadline are clear." : "Проверьте, понятны ли просьба и срок.",
            _ => english ? "Consider naming one concrete agreement." : "Можно предложить одну конкретную договорённость."
        };
        return Reply([english ? $"{feedback} One possible wording is “{example}”."
            : $"{feedback} Возможная формулировка — «{example}»."],
            [Choice(role, "Ещё раз", "Try again")], state with { LastQuestionId = null }, emotion, theme);
    }
}
