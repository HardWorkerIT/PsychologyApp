namespace PsychologyApp.Application.Articles;

public static partial class ArticleContent
{
    private static readonly Article[] AdditionalArticlesEn =
    [
        new(
            ArticleIds.CallNerves,
            "Nerves before a call",
            "Prepare for one conversation, not a perfect performance",
            "TipsAndUpdates",
            2,
            [
                P("You need to call a repair shop to find out if your item is ready. You enter the number, clear it and start wondering again what to say. Pick one result for the call. Here, you just need to find out when you can collect your item, or agree who will let you know and when."),
                H("Keep a short note in front of you"),
                P("Write down the order number, the question and your opening line. For example: “Hello, I’m calling about a repair. When can I collect my item?” If it is hard to take notes while listening, open a note on your phone or have paper ready. Capture what you need later: the day, time and address."),
                H("Have a line ready for a pause"),
                P("If the answer comes too quickly, ask for the part you missed: “Could you say your closing time again?” If they ask you to pick a time and you do not have your schedule, say, “One moment, I’ll check my calendar.” At the end, confirm the arrangement in your own words. You can still get the information while feeling nervous."),
                H("Decide what to do after the call"),
                P("Note the outcome in one line. If nobody answered, decide when to try again or whether you can get an answer in writing. If a call is inaccessible or too tiring, use chat, email or help from someone you trust. If anxiety regularly keeps you from dealing with important tasks, consider discussing it with a professional.")
            ]),
        new(
            ArticleIds.WaitingForReply,
            "Waiting for a reply",
            "Live with uncertainty and choose a useful next step",
            "TipsAndUpdates",
            2,
            [
                P("Waiting for a reply can quickly fill with guesses: “I said something wrong,” “They are ignoring me,” or “This is urgent.” But silence alone does not explain why someone has not replied. They may be busy, away from their phone, thinking about what to say, or not ready to respond. Until you know more, try not to treat one explanation as a fact."),
                H("Separate the fact from the story"),
                P("For example, a message has been read but there is no reply. The facts are the read receipt and the time. “The relationship is over” is one possible explanation, not proof. You could name two other possibilities, including a neutral one. You do not have to convince yourself that everything is fine; it is enough to notice that you do not have much information yet."),
                H("Check whether action is needed now"),
                P("Is there a deadline, a safety concern, or a consequence that cannot wait? If so, do not rely only on a chat reply: use another appropriate channel, contact someone who can help, or reach local emergency services if there is immediate danger. If it is not urgent, choose a reasonable time to check again. There is no universal waiting period; use the situation and any agreements you have made."),
                H("Make a plan instead of checking repeatedly"),
                List(
                    "State what you know without adding a conclusion: “There is no reply yet.”",
                    "Ask what information you actually need and whether it is available another way.",
                    "Choose when you will check next, then move the chat out of sight.",
                    "Do a short task that does not depend on a notification."),
                P("If the reply matters and the agreed time has passed, you can send one brief, non-accusing follow-up: “Could you let me know whether you can reply today? If not, I’ll make another plan.” This makes your need clear while leaving room for an honest answer."),
                H("When this happens often"),
                P("Look at the wider pattern, not just one pause. At a calm time, discuss what response times matter to each of you and what to do when one person is unavailable. You can make a decision based on the information you have. Someone else’s silence does not measure your worth, and a neutral explanation does not require you to wait indefinitely.")
            ]),
        new(
            ArticleIds.AfterSocialEvent,
            "After a gathering: stop replaying every line",
            "Reflect without turning the conversation into self-criticism",
            "TipsAndUpdates",
            2,
            [
                P("After an important meeting or social event, the conversation may keep replaying in your mind. It is easy to focus on pauses, awkward phrases, or someone’s expression and conclude that everything went badly. But memory is not a complete recording: fatigue, anxiety, and what feels important now can shape what stands out."),
                H("Separate what you noticed from what you concluded"),
                P("Write down one specific moment: what did you actually say or do? Then note the judgment about yourself separately, such as “I am boring” or “They were disappointed.” That is an interpretation. What else could explain the moment? Perhaps the conversation ended quickly, the other person was in a hurry, or the topic was difficult. You do not have to choose the most positive explanation; simply avoid treating the anxious one as proven."),
                H("Does the conversation need a next step?"),
                P("Check whether there is a clear promise, question, or mistake that genuinely needs attention. If so, write down the action and when you will return to it, such as clarifying a detail tomorrow. If there is no such step, replaying the scene is unlikely to add information. You might tell yourself: “I have checked what I can; there are no new facts yet.”"),
                H("A brief way to close the event"),
                List(
                    "Name one neutral or pleasant moment without judging yourself as a whole.",
                    "If you have a question, save it for a calm follow-up.",
                    "Choose a transition to the present: water, quiet, a walk, or one small task.",
                    "If the thought returns, notice it and leave the review until the time you chose."),
                P("The aim is not to prove that the event went perfectly. It is enough to decide whether a useful action remains and allow the rest to stay uncertain. If these worries often interfere with connection or rest, consider discussing them with a professional."),
            ]),
        new(
            ArticleIds.FearOfMistakes,
            "A mistake is not a verdict",
            "Set a clear standard for good enough",
            "TipsAndUpdates",
            2,
            [
                P("Fear of getting something wrong can turn an ordinary task into an exam: you may recheck everything, wait for complete confidence, or put the task off. The aim is not to dismiss mistakes. It is to decide in advance what matters, what risk needs checking, and where a reasonable stopping point is."),
                H("Define what is sufficient before you begin"),
                P("Describe the result in observable terms: send a message with the required facts, prepare a draft, or meet the essential requirements. Then ask what a mistake could realistically affect and which check would reduce that risk. Safety, health, money, and important documents may require formal rules and careful review; “good enough” does not replace them."),
                H("When a mistake has already happened"),
                P("Separate the event from a judgment about yourself. Instead of “I ruined everything,” name the fact: “The file has the wrong date.” Work out who is affected, whether it can be corrected, and who needs to know. Responsibility means taking a useful corrective step, not punishing yourself indefinitely."),
                H("A brief review without self-attack"),
                List(
                    "What happened, stated as facts?",
                    "What is the actual impact, and what am I still guessing?",
                    "What step could correct or limit the impact?",
                    "What can I adjust next time without demanding perfection?"),
                P("If fear of mistakes regularly gets in the way of work, study, or relationships, consider discussing it with a professional. That does not mean something is wrong with you; it can help you find support that fits."),
            ]),
        new(
            ArticleIds.ChangeAnxiety,
            "When change feels worrying",
            "Separate what is known, unknown, and within your influence",
            "TipsAndUpdates",
            2,
            [
                P("Change can feel unsettling even when it is wanted: familiar routines shift while the outcome is unclear. Trying to plan every possibility can be exhausting without making the future predictable. Separate what you can do now from questions that do not have answers yet."),
                H("Use three columns"),
                P("Write what is known, unknown, and within your influence. For example, a move date may be set, the route may be unclear, and you can gather documents today. Look into an unknown first only if its answer could change your next decision."),
                H("Choose the nearest useful step"),
                P("What small action could help in the next day: confirm a deadline, prepare one item, speak with someone involved, or protect time to rest? If nothing can be done now, choose a specific time to revisit the question. This does not promise a good outcome; it keeps the task from occupying your mind all day."),
                List(
                    "Name what has actually changed.",
                    "Choose one open question that affects a decision.",
                    "Pick an action or a time to check again.",
                    "Leave the rest open until new information arrives."),
                P("If the change involves danger or serious consequences, confirm the facts and contact people or services that can help."),
            ]),
        new(
            ArticleIds.WorryBeforeTask,
            "Before a difficult task",
            "Start with a safe, bounded step",
            "TipsAndUpdates",
            2,
            [
                P("Before an important task, anxiety may tell you to wait until you feel completely sure or have a perfect plan. Readiness does not always come before starting. First identify what makes the task difficult: an unclear outcome, too much work, missing information, the possibility of a mistake, or a conversation with someone."),
                H("Choose the first piece"),
                P("Pick a 5–15 minute step that is safe to do: open the document, gather materials, read the instructions, or ask one clarifying question. Decide in advance where you will stop. If you need permission, expertise, or someone’s agreement, do not guess—write down who can clarify it."),
                H("Review the plan, not yourself"),
                P("After the first step, check what is clearer and what is still unknown. You can continue, pause, or change the plan. Stopping at the point you chose is part of keeping your agreement with yourself. If the task still feels too large, break it down further or ask for support instead of treating the difficulty as a lack of willpower.")
            ]),
        new(
            ArticleIds.AvoidedFirstStep,
            "Take only the first step",
            "Starting can take two minutes",
            "TipsAndUpdates",
            2,
            [
                P("When a task feels large or unclear, it is easy to avoid the whole thing. That is not always laziness: you may not know where to begin, have little energy, or feel that a mistake would cost too much. You do not need to promise yourself you will finish. Make the beginning visible and limited."),
                H("Turn the goal into an action"),
                P("“Work on the report” does not tell you what to do with your hands. “Open the file and write down three questions” does. A useful first step is brief, specific, and possible now. If it still feels stuck, make it smaller: open the document, find the right page, or write one heading."),
                H("Remove one obstacle"),
                P("Notice the main barrier: a missing file, too many materials, an unclear definition of done, or phone distractions. Remove just one. Organizing the entire process can become another way of postponing it."),
                H("A trial, not a promise"),
                P("Set a timer for five or ten minutes and allow yourself to stop when it ends. Then check what changed: is the task clearer, do you have energy to continue, or do you need information or help? Stopping as planned is a completed step too."),
                H("A plan for the next few minutes"),
                List(
                    "Write the desired result in one sentence.",
                    "Choose an action you can see or verify.",
                    "Prepare one useful item and remove one barrier.",
                    "After the short start, choose whether to continue, simplify, or ask for help."),
                P("If even small tasks remain unmanageable for a long time and this affects daily life, consider talking with someone you trust or a professional about your workload and available support."),
            ]),
        new(
            ArticleIds.CheckingLoop,
            "Check, then stop",
            "Set a clear purpose while keeping necessary safety checks",
            "TipsAndUpdates",
            2,
            [
                P("Repeated checking may ease worry briefly, then doubt returns: “What if I missed something?” Some checks are required. The aim is not to stop checking everything, but to distinguish a needed check from repetition without new reasons."),
                H("Before checking"),
                P("Before checking, name what you need to confirm, which source is reliable, and what will count as done. For a ticket, that might mean comparing the date and destination with the official document. Follow any rule that requires a second check; a personal limit does not replace a required process."),
                H("When doubt returns"),
                P("If doubt returns, ask whether circumstances, information, or requirements have changed. If so, check the changed part. If not, note that you completed the check using your chosen rule and move on. You do not need to wait until you feel completely calm."),
                H("A check with clear limits"),
                List(
                    "Name the purpose of the check.",
                    "Choose a reliable source and the required number of checks.",
                    "Mark it complete.",
                    "Return if new facts or safety requirements arise."),
                P("If repeated checking takes a lot of time or restricts daily life, consider professional support. Do not skip checks needed for safety.")
            ]),
        new(
            ArticleIds.PublicPlaceAnxiety,
            "Anxiety in a crowded place",
            "Reduce the load and keep room to choose",
            "TipsAndUpdates",
            2,
            [
                P("Noise, close crowds, waiting, or feeling unable to leave can increase anxiety. You do not have to force yourself to endure it or treat leaving as failure. First check the situation and choose a step that supports safety and choice."),
                H("Find an available anchor"),
                P("If possible, move somewhere quieter and notice the exit. You might name a few objects or feel your feet on the floor. These are options, not a ritual; skip body-focused attention if it feels uncomfortable."),
                H("Decide what comes next"),
                P("Ask whether changing your place or pace would help you stay. Would a pause, rescheduling, or calling someone you trust be better? Choose a step instead of demanding immediate calm. If there is danger, ask someone nearby to help you reach safety."),
                H("A brief plan"),
                List(
                    "Find a safe spot and locate the exit.",
                    "Reduce one trigger if possible.",
                    "Choose to stay, pause, leave, or ask for support.",
                    "Stop an exercise if it increases discomfort."),
                P("If these situations regularly interfere with life, discuss them with a professional. For immediate danger, contact local emergency services.")
            ]),
        new(
            ArticleIds.MorningWorry,
            "A morning without a list of worries",
            "Choose today’s priority and give the rest a time",
            "TipsAndUpdates",
            2,
            [
                P("In the morning, unfinished tasks can all feel urgent. Mentally planning the whole week can add strain and hide what truly needs attention today. A short plan helps choose the nearest action instead of trying to control everything at once."),
                H("Separate urgent from important"),
                P("Write down what worries you, then mark one item with a real deadline or consequence today. Choose its first step and a time. If it depends on someone else, note whom to contact or what help to request. Give the rest a specific time."),
                H("Check basic needs"),
                P("Before expecting high productivity, ask what would support your start: water, food, prescribed medication, quiet, or comfortable clothes. Scale the plan down if your health or circumstances change."),
                H("A plan for a few minutes"),
                List(
                    "What truly needs action today?",
                    "What is the smallest next step?",
                    "When will I return to the other questions?",
                    "What would support me physically right now?"),
                P("If morning worry often disrupts daily activities or sleep, consider discussing it with a professional.")
            ]),
        new(
            ArticleIds.SensoryOverload,
            "When there is too much noise and activity",
            "Reduce input and restore a sense of choice",
            "TipsAndUpdates",
            2,
            [
                P("Conversations, alerts, bright screens, and requests arriving together can overload attention. It may become harder to follow speech, make choices, or continue a familiar task. This signals strain, not a lack of effort. Start with one available change."),
                H("Reduce one source of strain"),
                P("Move somewhere quieter, mute a nonessential alert, dim the screen, or ask people to speak one at a time. If you cannot leave, reduce the number of tasks and ask for one instruction to be repeated. Choose changes that are safe and realistic."),
                H("Keep the option to stop"),
                P("If breathing exercises, closing your eyes, or body focus increase discomfort, stop and choose an external focus or a pause. You can say, “I need it a little quieter; I’ll answer later.” You do not have to explain more than you want."),
                H("A plan to reduce input"),
                List(
                    "Notice the strongest trigger.",
                    "Change one factor: sound, light, pace, or distance.",
                    "Postpone one nonessential decision.",
                    "Ask for help if you cannot leave or pause on your own."),
                P("If overload begins suddenly with severe symptoms or you cannot stay safe, seek help.")
            ]),
        new(
            ArticleIds.EveningTension,
            "End the day gently",
            "Carry unfinished tasks forward without planning all night",
            "TipsAndUpdates",
            2,
            [
                P("In the evening, unfinished tasks can feel like proof that the day was not good enough. Trying to solve everything in your head before bed can extend the workday. A brief note and a clear transition may help you set the tasks down for now."),
                H("Close the open loops"),
                P("Write what is done, what truly needs a next action, and what can wait. For an important task, note one concrete starting step for tomorrow and an approximate time. If you need to discuss a deadline or ask for help, write down whom to contact and when. You do not need to plan the whole week."),
                H("Choose a stopping signal"),
                P("Save the note and close the list. Then choose a simple action that marks the end of tasks for today: dim the lights, put materials away, wash up, or sit quietly. It cannot guarantee sleep, but it can help you stop working through tasks in bed."),
                H("Three evening notes"),
                List(
                    "What have I already done today?",
                    "Which task needs one next step?",
                    "What can wait until its planned time?"),
                P("If worry regularly interferes with sleep, discuss it with a healthcare professional.")
            ]),
        new(
            ArticleIds.AnxietyComedown,
            "After a wave of anxiety",
            "Regain a sense of safety before deciding whether to reflect",
            "TipsAndUpdates",
            2,
            [
                P("After intense anxiety, you may want to understand the cause immediately and make sure it never happens again. But analysing while exhausted can add strain. First check safety and give yourself time to return to a familiar pace."),
                H("Return to simple conditions"),
                P("If you are safe, choose a familiar, low-demand action: sit down, drink water, eat, get warm, or move somewhere quieter. You do not have to use a breathing technique or close your eyes. Stop anything that increases discomfort and choose another option."),
                H("Review only what could help"),
                P("Later, when it is easier to focus, note what was happening, what helped even a little, and whether there is a practical question for next time. You do not need to find one definitive cause or blame yourself. If action is needed, write the next step or whom you could discuss it with."),
                H("A gentle reset"),
                List(
                    "Check that you are in a safe place.",
                    "Choose one simple need or familiar activity.",
                    "Postpone analysis if it adds strain.",
                    "Return to usual tasks gradually."),
                P("If episodes recur, strongly affect daily life, or involve severe symptoms, seek professional help.")
            ]),
        new(
            ArticleIds.SafePractice,
            "Practice is not a test",
            "You can adapt an exercise or stop while staying in control",
            "TipsAndUpdates",
            2,
            [
                P("A practice is useful only when it fits you in the moment. Completing every step at any cost is not the goal. You can change the pace, skip part of an exercise, or end it."),
                H("Keep your options before you start"),
                P("Decide how you will stop and where you will turn your attention. You can keep your eyes open, shorten the time, change position, or choose an external focus. Breathing and body-awareness exercises do not suit everyone; choose an option that does not increase discomfort."),
                H("If discomfort appears"),
                P("Stop, return to your natural breathing, and look around. If it is safe, change position or move to a familiar simple activity. You do not need to push through to finish. If discomfort continues or grows, seek support."),
                H("Check before you begin"),
                List(
                    "Does this exercise fit me right now?",
                    "How will I know when to stop?",
                    "What will I choose instead if it feels uncomfortable?"),
                P("A practice does not replace professional care and should not replace urgent help when there is immediate danger.")
            ]),

        new(
            ArticleIds.ThoughtLabel,
            "Give a thought a name",
            "Notice it without arguing with it",
            "TipsAndUpdates",
            2,
            [
                P("A thought can sound convincing, especially when you are tired or anxious. Try adding: “I am noticing the thought that…” This does not prove the thought wrong. It separates a mental event from an established fact and can create a little room to choose what to do next."),
                H("Check what is known"),
                P("Briefly write what happened and what you inferred. Ask: “What did I directly observe? What is still an interpretation?” You do not need to analyse every thought or persuade yourself of the opposite. If it concerns an important decision, look for information that could genuinely change your next step."),
                H("Return to a chosen action"),
                P("Choose one small action connected to your task or values: open the document, ask a question, or take a pause. The thought may remain; you do not have to eliminate it first. If this exercise increases distress, stop and choose a form of support that feels more suitable."),
                H("When a thought gets in the way of a conversation"),
                P("You are about to show a colleague your draft and catch yourself thinking, “It’ll be embarrassing to show this.” Name it once: “I’m noticing the thought that I’ll be embarrassed.” Then choose an action that suits you. You could show the first paragraph and ask whether the main idea is clear. Start by deciding what you are comfortable sharing now."),
                P("If the thought returns, there is no need to repeat the exercise every time. You can leave the thought unanswered and bring your attention back to the draft or what your colleague is saying. If you have a specific doubt to check, ask something they can answer: “What’s still unclear in this paragraph?”")
            ]),
        new(
            ArticleIds.MindReading,
            "Do not guess what others think",
            "Separate what you observed from what you inferred",
            "TipsAndUpdates",
            2,
            [
                P("When someone is quiet or replies briefly, the mind may quickly supply an explanation: “They are angry” or “I ruined it.” Those are possibilities, but not the only ones. It helps to separate what you actually saw or heard from the meaning you gave it."),
                H("Check when it is appropriate"),
                P("If the relationship and question matter, ask calmly and specifically: “Have I understood correctly that…?” or “When would be a good time to talk?” Do not demand an immediate answer from someone who is busy. If clarification is not useful now, acknowledge the uncertainty and wait for more information."),
                H("Do not turn a guess into a verdict"),
                P("Hold more than one explanation in mind: the person may be busy, tired, or may not have seen the message. None has to be correct. The aim is not to replace one certainty with another, but to avoid treating an assumption as proof. Then decide whether a real next step is needed or whether you can return to your own plans.")
            ]),
        new(
            ArticleIds.WorstVsLikely,
            "The worst outcome is not the most likely",
            "Prepare without living through it in advance",
            "TipsAndUpdates",
            2,
            [
                P("Anxiety can present the hardest outcome as if it has nearly happened. Instead of arguing with yourself, consider three possibilities: a difficult outcome, a favourable one, and the most plausible one given what you know. This is neither a prediction nor a promise that things will go well; it is a way to make room for more than one possibility."),
                H("Separate preparation from replaying"),
                P("Choose one useful step for the most plausible outcome. If the worst outcome would have serious consequences, make a brief, reasonable plan for what you would do and whom you would contact. You do not need detailed plans for every imagined scenario. Ask what new information would change your view, and seek only that information."),
                H("Leave uncertainty open"),
                P("If useful, note one fact for and one against each possibility. If there is no information yet, label it “unknown.” Then return to something you can do now. If there is an actual threat, respond to the facts and seek practical help; this exercise is not a substitute.")
            ]),
        new(
            ArticleIds.EvidenceAndUnknown,
            "What I know and what I do not",
            "Do not fill a gap with an anxious guess",
            "TipsAndUpdates",
            2,
            [
                P("You sent a colleague a file for approval and there is still no reply by the evening. “They must be unhappy with my work” can feel like the obvious explanation. Waiting is uncomfortable when tomorrow’s deadline depends on that approval. Start with a short note about what you know and what you need to decide."),
                H("Write three short lines"),
                P("Start with a fact you can verify: “I sent the file at 3 pm yesterday. It is now 5 pm and I have no reply.” Then note your assumption: “Maybe they were unhappy with the file.” Finally, name the open question: “Have they seen it, and can they review it by noon tomorrow?” If you are going round in circles, one fact and one open question are enough. There is no need to list every possible explanation."),
                H("Ask about what would change your decision"),
                P("Think about what you would do differently if you had an answer. If you need to plan tomorrow’s work, send one specific message: “Can you review the file by noon? If that timing is tight, I’ll let the team know approval will take longer.” When the timing is what matters, asking about it is usually more useful than asking whether everything is all right."),
                H("Make a plan if there is no reply"),
                P("Decide in advance what you can do without an answer. If approval has not come by noon, you could tell the team the deadline is uncertain and work on a part that can go ahead. If timing is flexible, check your messages at your usual time. When you feel the urge to check again, recall when you will actually need new information."),
                P("Before setting the question aside, check whether a real deadline or risk calls for earlier action. If it does, contact someone who can help resolve it through the appropriate channel.")
            ]),
        new(
            ArticleIds.NegativityFilter,
            "See the whole situation",
            "Add a missing fact without dismissing the hard part",
            "TipsAndUpdates",
            2,
            [
                P("After a mistake, attention can shrink the whole day to one moment. You do not have to find a “positive” or tell yourself everything is fine. Separate what you observed from what you conclude about yourself: “I was late to a meeting” is a fact; “I always let everyone down” is a generalisation."),
                H("Check what else you know"),
                P("Write down what happened, what you are concluding, and what fact could check that conclusion. For example: “I was late to a meeting and told them I was delayed. The other person still had to wait; I can acknowledge the inconvenience and leave more time next time.” Include only what actually happened; a neutral detail is enough."),
                H("Respond to the situation"),
                P("Choose what is needed: repair the impact, ask for support, learn for next time, or let the episode end. Extra context does not remove responsibility or excuse harm. If the issue is real danger or repeated mistreatment, do not look for a balancing detail; focus on safety and support. The goal is not to force yourself to feel better, but to make a more accurate decision about what to do next.")
            ]),
        new(
            ArticleIds.ConversationReplay,
            "Stop replaying the conversation endlessly",
            "Check whether there is new information or an action",
            "TipsAndUpdates",
            2,
            [
                P("After a conversation, it is easy to revisit every phrase and guess what the other person thought. A brief review can help if it leads to clarity or repair. Repeating it without new information often only drains you."),
                H("Separate a conclusion from a next step"),
                P("Try a brief three-line note: what you could actually see or hear; what you are inferring and still do not know; and whether a specific question, commitment, or action needs attention. “They replied with one sentence” is observable; “they are angry with me” is an inference. If a step is needed, choose one: clarify in a short message, follow through on a commitment, or apologize for a specific action. Avoid sending several messages in a row just to feel certain."),
                H("If nothing is new, pause"),
                P("Then ask yourself: is there new information or a concrete next step? If not, notice that and return to what you were doing; you do not have to force the thought away. If you are waiting for a reply, note when you will check back instead of checking repeatedly. If replaying the conversation takes up a lot of time or disrupts sleep or daily life, consider discussing it with a mental health professional.")
            ]),
        new(
            ArticleIds.DecisionFatigue,
            "Simplify a small choice",
            "Decide in advance what is good enough",
            "TipsAndUpdates",
            2,
            [
                P("It is lunchtime, and you have already spent ten minutes scrolling through a menu. If this keeps happening, make part of the choice in advance. Ask yourself how easy the choice is to reverse and what would happen if it went badly. A simple rule may be enough for an ordinary lunch. A major purchase or a decision that affects someone’s safety needs its own checks."),
                H("Decide what works for you today"),
                P("Pick two conditions that matter today. Perhaps you have half an hour for lunch and want to stay within your usual budget. Look at two available options. If both fit, pick the one you can get sooner. If neither fits, try the café next door or make something with food you already have."),
                H("Have a fallback"),
                P("Make a rule you can actually follow for a recurring choice. For example: “On workdays, I choose one of two familiar lunches. If they’re both unavailable or the wait is too long, I go to the shop nearby.” Save the rule in a note if that makes it easier to remember. It can help on a busy day. When there is time, you can choose more freely."),
                H("Review the rule after trying it a few times"),
                P("Check whether it helps you stay within your time and budget. If the trip to the shop leaves you hungry or there is seldom something suitable there, change your fallback. If the circumstances are the same and the choice does its job, you can keep the rule for another week.")
            ]),
        new(
            ArticleIds.GoodEnough,
            "Good enough is still a result",
            "Limit unnecessary polishing",
            "TipsAndUpdates",
            2,
            [
                P("The email is ready, but you are rewriting the first sentence for the third time. Each version is clear and sending it still feels awkward. To know when you are done, set a few requirements you can check. For a routine meeting email, that might mean a clear request, the right date and the intended recipient."),
                H("Separate requirements from preferences"),
                P("Read the message from the recipient’s point of view. Can they tell what you need from them and by when? Does the date match the calendar? That review serves a purpose. If you spot a wrong date or a missing attachment, fix it and check the correction. If you only want to switch “Does that work for you?” to “Is that convenient for you?”, you can leave the wording as it is."),
                H("Try it where the stakes are low"),
                P("Pick a message that would be easy to clarify later, such as inviting a colleague for coffee. Write down what you expect to go wrong: “They won’t realise I’m asking them to suggest a time.” Check your requirements and send it. When the reply comes, see what happened. If there is a question, clarify that detail. If there is no reply yet, leave the outcome open."),
                H("Decide when to reopen the work"),
                P("Return to the task if you find an error, the circumstances change or someone asks a specific question. For work with serious consequences or safety implications, make the required checks and approvals part of the finish criteria from the start. In ordinary tasks, you can stop once the result serves its purpose, even if you still feel like improving it.")
            ]),
        new(
            ArticleIds.ControlInfluence,
            "What I can influence and what I cannot",
            "Focus on an action available to you",
            "TipsAndUpdates",
            2,
            [
                P("When a situation depends on other people or circumstances, trying to control every part can be exhausting. Separating what you can do from what you cannot does not make the situation fair or remove real constraints. It helps you decide where to place your effort."),
                H("Find your circle of action"),
                P("Ask: what can I say, prepare, request, or decide? Choose one specific step. For what is outside your influence, consider a boundary, support, or a time to check again. Sometimes the available action is to say no, ask for help, or report a problem."),
                H("Separate your action from someone else’s decision"),
                P("Suppose you need a quiet desk in a shared office. You can describe the problem and suggest an option: “There are calls next to me in the afternoon. Could I use a free meeting room for an hour when I write the report?” The team decides whether the room is available. While you wait, you can ask when to expect a reply and plan work that is easier to do with background noise."),
                P("If the meeting room is unavailable, ask about another space or time. If the problem keeps coming up, discuss working conditions with someone who can change them. Asking for support is also within your reach."),
                H("Do not take responsibility for someone else"),
                P("You can make a clear request, but you cannot guarantee the response. Notice where your part ends, and do not turn another person’s decision into a measure of your worth. If the issue involves actual danger or a rights violation, seek practical support instead of relying only on a change in perspective.")
            ]),
        new(
            ArticleIds.SelfTalkReset,
            "Change the tone of your self-talk",
            "Be respectful and specific with yourself",
            "TipsAndUpdates",
            2,
            [
                P("Self-criticism can sound like motivation: “If I’m hard on myself, I’ll get it together.” But insults do not explain what to do next. A respectful tone does not mean excusing an action or ignoring its impact. It helps you describe the situation accurately and keep room to respond."),
                H("Replace a label with an observable fact"),
                P("Try replacing “I’m irresponsible” with “I missed the deadline and have not told the team yet.” The first is a judgment about your whole character; the second names an event and an action you can address. The more specific the description, the easier it is to choose a next step."),
                H("A sentence for a difficult moment"),
                P("Use three parts: what happened, what it affected, and what you will do now. For example: “I answered sharply, the conversation became tense, so I’ll return to it and clarify what I meant.” If you caused harm, acknowledging it and trying to repair it matters more than making the wording sound positive."),
                H("Check for honesty and respect"),
                List(
                    "Name the fact without “always” or “never.”",
                    "Notice a feeling or consequence without treating it as proof that you are a failure.",
                    "Choose one manageable step: repair, clarify, apologize, or ask for support.",
                    "Use the tone you would use with someone you care about, while staying honest."),
                P("You do not have to believe a new phrase right away. It is enough for it to be more accurate and useful. If self-criticism becomes constant or painful, professional support may help."),
            ]),
        new(
            ArticleIds.WorryAboutWorry,
            "Worrying about being worried",
            "Do not demand that you calm down at once",
            "TipsAndUpdates",
            2,
            [
                P("When you notice anxiety, a second thought may appear: “I should not react this way.” That can add pressure. The first reaction has already happened; you do not have to criticise yourself for it. The aim is not to force calm, but to choose a manageable action while anxiety is present."),
                H("Name both reactions"),
                P("Try noticing: “I feel anxious, and now I am worried about feeling anxious.” You do not need to argue with it or find perfect words. Then ask whether there is a practical reason to act: prepare, ask for support, or address a specific issue."),
                H("When you worry that people will notice"),
                P("You are about to meet up with some people you know. First comes “I feel awkward arriving on my own,” then “What if everyone sees how nervous I am?” The first describes how you feel. The second is about what other people might notice. Notice both briefly and recall why you wanted to go. Perhaps you hoped to see someone you have not spoken to in a while."),
                P("If the gathering suits you, choose a step you feel ready to take. You might message someone beforehand: “Are you there yet? Could we meet by the entrance?” You can say hello and then decide whether you feel comfortable staying. If you still feel anxious, you do not need to examine every pause in the conversation. Focus on the next choice: keep talking, take a break or leave."),
                H("Measure success by the chosen step"),
                P("Ask what you wanted to do before anxiety appeared, and choose a smaller version of that step. Afterwards, notice the action or pause, not how calm you became. If anxiety often limits daily life, consider discussing it with a mental health professional.")
            ]),
        new(
            ArticleIds.CompareHighlightReel,
            "Do not compare your life with someone else's showcase",
            "A feed shows selected moments, not a whole life",
            "TipsAndUpdates",
            2,
            [
                P("You scroll after work and see photographs from someone else’s trip. A minute later, you are thinking, “Everyone has a more interesting life than mine.” Pause and ask what caught you. Perhaps it has been a while since you had a break, or you miss spending time with people."),
                H("Keep the picture separate from the conclusion about yourself"),
                P("Describe what you can see: “People I know posted pictures from the coast.” A photograph tells you little about their ordinary days. You know your own day in full, including everything outside the frame. If the comparison brings up envy or sadness, name the feeling and ask what you would like for yourself right now."),
                H("Check what is within reach"),
                P("If you miss company, ask someone to take a short walk. If you want a trip and money or time is tight, recognise that limit. You can decide whether to talk about a holiday later or leave the wish for another time. You do not have to find an immediate substitute for something that is out of reach."),
                H("Try changing one part of your feed"),
                P("If posts from one account often set off comparison, mute its updates for a few days or stop scrolling when you first notice the comparison. See how your evening goes with that small change. Keep whatever gives you more time for the activities and contact you choose.")
            ]),
        new(
            ArticleIds.IntrusiveThoughts,
            "An unwanted thought is not an intention",
            "Consider actions, context, and safety",
            "TipsAndUpdates",
            2,
            [
                P("Thoughts can sometimes be disturbing, frightening, or contrary to your values. Having a thought does not by itself prove that you want to act on it. You do not have to test whether you are a “good person” through endless checking or searches for complete certainty."),
                H("Avoid feeding a checking loop"),
                P("If you are safe, try briefly labelling it “an unwanted thought” without analysing it again and again. Return to an ordinary activity or an external point of focus. If the thought is connected to an actual intention, plan, or immediate risk to you or someone else, treat that as a safety issue: move away from means of harm and contact a trusted person, professional, or emergency service urgently."),
                H("Seek support if it is disrupting life"),
                P("If these thoughts are frightening, time-consuming, or interfering with daily life, tell a mental health professional. You can describe how often they occur, how they affect you, and what helps without trying to diagnose yourself.")
            ]),
        new(
            ArticleIds.OneThingAtATime,
            "One task at a time",
            "Make your focus specific and finite",
            "TipsAndUpdates",
            2,
            [
                P("Switching between messages, tabs, and tasks can feel busy while making it harder to notice when anything is done. You do not need to focus all day. Try one short block with a visible result: check three lines, answer one email, or read a few pages."),
                H("Make it easier to return"),
                P("Before starting, silence only the alerts and close only the windows that tend to pull you away, when that is practical. Keep a “later” note nearby: write down new tasks rather than acting on each immediately. If interruptions are unavoidable, leave yourself a quick marker: where you stopped and what comes next."),
                H("Leave yourself a cue if you are interrupted"),
                P("Suppose you are checking a spreadsheet with the work chat open beside it. Pick one result for the next ten minutes: check the first five rows against the source document. If an urgent call comes in, leave a short note before switching: “First two rows checked. Start at row three and check the date.” It tells you exactly where to resume."),
                P("If interruptions keep coming, shorten the period to one row or try a different window when possible. If you need to be reachable, keep the urgent channel open. At the end, note what is done and where to start next time."),
                H("End the block deliberately"),
                P("When the timer ends or you reach your chosen result, pause and decide whether to continue, switch tasks, or rest. If focus did not come, make the step smaller or check whether fatigue, hunger, or an uncomfortable setting is getting in the way. This is not a productivity contest; it is a way to reduce mental clutter and choose your next action more clearly.")
            ]),

        new(
            ArticleIds.MoodMovement,
            "A little movement when energy is low",
            "Try a gentle step without needing to feel energized",
            "TipsAndUpdates",
            2,
            [
                P("When energy is low, even ordinary movement can feel like another task. You do not have to convince yourself that a short walk will improve your mood. You can simply check what action feels possible and how it feels. The aim is not a workout, but a considerate check-in with your body."),
                H("Choose what feels manageable"),
                P("You might stretch while seated, walk to a window, change position, or spend a few minutes outside. Choose the duration and leave yourself room to stop. If you have health limitations, follow your clinician’s advice; movement should not cause pain or require pushing through discomfort."),
                H("Notice without grading yourself"),
                P("Afterward, ask: is anything more comfortable, unchanged, or more tiring? Any answer is useful and does not mean you did something wrong. If rest is what you need, choose rest. If low energy is persistent or sudden, consider discussing it with a health professional.")
            ]),
        new(
            ArticleIds.PleasureMastery,
            "Enjoyment and a sense of completion",
            "Notice different ways an activity can support you",
            "TipsAndUpdates",
            2,
            [
                P("Some activities feel pleasant in the moment; others bring a sense of completion or connection to what matters. These are different experiences, and none has to follow every task. When you are tired, it may help to notice an activity’s actual effect instead of expecting instant enjoyment."),
                H("Plan without overloading yourself"),
                P("Choose one small option from any category that fits: enjoyment—listen to one song or make tea; completion—clear one surface or answer one email; connection—send a brief message to someone you trust. You can choose just one. Consider time, energy, access, and whether you actually want to do it."),
                H("Review the experience gently"),
                P("Afterward, note separately whether it felt pleasant and whether you felt “I finished something.” If neither changed, that is not failure and not a reason to force a repeat. You may need rest, a different format, or a smaller step. These observations can make future plans more realistic, not become a score of your worth.")
            ]),
        new(
            ArticleIds.EnergyBudget,
            "Budget energy as well as time",
            "Plan for recovery along with demands",
            "TipsAndUpdates",
            2,
            [
                P("Two tasks that take the same amount of time can require very different effort. When planning, count travel, preparation, concentration, and emotional load as well as hours. A schedule with no room for transitions or pauses can be too crowded even when the calendar looks open."),
                H("Leave some margin"),
                P("Choose one essential task and, if there is capacity, one small one. Put a simple break or lighter activity between demanding tasks. You do not need to fill every free space. If the schedule depends on other people, keep a possible alternative or ask which tasks take priority."),
                H("Look at what one item on the list involves"),
                P("Suppose you have an appointment in town and chores at home. The appointment takes half an hour on the calendar, and travel, waiting and getting back take most of the morning. Think about how you are likely to feel when you return. You could make the appointment the day’s main task, leave time for lunch and decide in the evening whether you have enough energy for laundry."),
                P("Decide ahead of time what you would cut first. If the appointment runs long, make a simple dinner with what you have and move the laundry. If someone depends on a task getting done at home, tell them and check what can move. On a day that goes well, you can add one task if you want to. The break can stay in the plan too."),
                H("Adjust using what you learn"),
                P("At the end of the day, notice which items took more energy than expected and whether you had enough recovery. Treat that as information for the next plan, not a reason to criticize yourself. On an unpredictable day, reduce the list to what matters most and move the rest.")
            ]),
        new(
            ArticleIds.RestBreak,
            "Take a break without guilt",
            "Rest can help with the next choice",
            "TipsAndUpdates",
            2,
            [
                P("When there is a lot to do, rest can feel like a reward you must earn first. A pause can instead be an ordinary part of managing effort, not proof of weakness. It does not have to make you more productive; it can simply give you a chance to notice how you are doing and decide what comes next."),
                H("Match the break to the kind of tiredness"),
                P("If your eyes and attention are tired, a few quiet minutes away from a screen may help. If your body feels stiff, change position or stretch gently if that is comfortable. If noise is overwhelming, move somewhere calmer. Water, food, fresh air, or a conversation with someone you trust may fit better. There is no universal method; choose what is safe and available."),
                H("Do not turn the pause into another task"),
                P("Choose an approximate length and one simple activity: sit by a window for five minutes or take a short walk. You do not need to judge whether you are resting correctly. When the pause ends, you can take one next step, reschedule something, ask for help, or stop for today."),
                H("When rest never fits"),
                P("Ongoing exhaustion is not always solved by stricter planning. Look at whether some work can be reduced, moved, or divided; which deadlines can be discussed; and what support you could request. Not every task depends only on personal discipline."),
                H("A gentle break plan"),
                List(
                    "Notice what is tired: attention, body, or emotions.",
                    "Choose a short pause that fits right now.",
                    "Set aside one demand of yourself while resting.",
                    "Afterward, decide what truly needs to continue."),
                P("If fatigue lasts, disrupts daily activities, or raises health concerns, speak with a medical professional. This article is not a substitute for individual care."),
            ]),
        new(
            ArticleIds.StartFriction,
            "Remove one obstacle before you start",
            "Prepare the next step, not the whole process",
            "TipsAndUpdates",
            2,
            [
                P("When starting feels hard, “just get organized” may not explain what is in the way. The task may be unclear, the file hard to find, materials unavailable, or the first step too large. Pick one specific barrier you can check instead of redesigning your whole day."),
                H("Make the entry point easier"),
                P("If the task is unclear, write down a question or ask what outcome is expected. If setup is the problem, open the document or put materials where you can see them. If your phone pulls you away, set it aside for one short block when practical. Avoid turning preparation into another large task."),
                H("Find the point where you stop"),
                P("You want to sew on a button. Last time you took out the shirt and set it aside because you could not find matching thread. Try putting a spool next to the shirt in advance and keeping the needle somewhere safe. See whether it is easier to start next time. If you still get stuck, find the new sticking point. It might be threading the needle."),
                P("You could use a needle threader or ask someone to help with that part. If you find you are missing the button itself, make finding a replacement a separate step. Change one thing at a time so you can see what helps."),
                H("See whether it helped"),
                P("Try starting after changing just one condition and notice whether it feels easier. If not, undo what did not help and check another possible cause. The barrier may depend on someone else—for example, you may need access, a decision, or assistance. Then the next step is a clear request, not trying to overcome everything alone.")
            ]),
        new(
            ArticleIds.TransitionRitual,
            "Pause when moving between tasks",
            "Leave a note for unfinished work and name what comes next",
            "TipsAndUpdates",
            2,
            [
                P("After an interruption, it can be hard to remember where you stopped, while unfinished work keeps taking up attention. A brief transition can capture that and make the next start calmer. This is not a required ritual or a way to work without breaks—just a prompt if it helps you."),
                H("Close the previous task"),
                P("Write one line about what is done and what remains. Save the file or put materials somewhere easy to find. If you are waiting for a reply, note who you are waiting for and when you will check. You do not need to tidy your entire workspace."),
                H("Choose what to do next"),
                P("Name the first visible action for the next task, then set the previous one aside. The transition can take less than a minute: save, note, name. If pausing increases tension or you need rest, do not force the routine. After trying it a few times, keep only the parts that actually help.")
            ]),
        new(
            ArticleIds.TaskActivation,
            "When starting feels hard",
            "Attach one tiny action to a familiar cue",
            "TipsAndUpdates",
            2,
            [
                P("You have meant to start a class assignment for days. Your list says “do the presentation,” but there are several decisions hidden inside that line. Choose one action that will make the next step clearer. For example, open the instructions and write down one question the presentation needs to answer."),
                H("Link the step to something that already happens"),
                P("Pick an event you usually notice. For example: “After I put my breakfast cup away, I’ll open the instructions and read the first paragraph.” Leave the link somewhere visible the night before so you do not have to search for it. If the morning goes differently, pick another convenient moment, such as after lunch. A missed start does not create extra work to make up."),
                H("Check where you actually got stuck"),
                P("You might open the instructions and still be unsure what you are expected to make. Your next step could be to note the unclear requirement and ask about it. If a file or permission is missing, request it first. If you are too tired, try another time or make the step smaller."),
                H("Choose how much to do after the first step"),
                P("You can take another five minutes, pause or stop and leave a brief note: “Read the instructions. Next: choose an example.” This gives you a place to start when you come back. If it is regularly hard to start even familiar tasks and this disrupts daily life, consider speaking to a professional about what support would suit you.")
            ]),
        new(
            ArticleIds.GentleRoutine,
            "A flexible routine instead of a perfect one",
            "Keep one steady point, not a rigid schedule",
            "TipsAndUpdates",
            2,
            [
                P("You want to wind down after work, but your shifts end at different times. A strict timetable can fall apart on the first day. Start with one action that makes a particular transition easier. If it is hard to put work aside when you get home, take a minute to note where you will pick up tomorrow."),
                H("Find a moment that recurs"),
                P("Link the action to something that happens even when your hours change. “When I put my bag down, I’ll write one task for tomorrow.” Leave a notebook nearby or pin a note somewhere easy to open. If you work at home, closing your work laptop could be the cue."),
                H("Prepare a version for a tiring day"),
                P("On an ordinary evening, you might note the task and what you need for it. After a hard shift, one word that will remind you where to begin may be enough. If you have nothing to note or need to rest straight away, skip the step that day. Pick it up at the next opportunity without making a double list."),
                H("Check whether it made things easier"),
                P("After a few days, ask whether it is easier to switch out of work mode. If you keep forgetting the step, link it to a moment you notice more readily. If taking notes pulls you back into work, try another way of ending the shift, such as putting work things out of sight. Keep what helps in your day.")
            ]),
        new(
            ArticleIds.WakeAtNight,
            "If you wake during the night",
            "Lower the pressure and let sleep return in its own time",
            "TipsAndUpdates",
            2,
            [
                P("Waking at night does not mean the rest of the night is lost. Repeated clock-checking and counting the hours can add pressure. If you can, avoid looking at the time and do not demand that you fall asleep immediately. Make the setting as calm and safe as you reasonably can."),
                H("Choose a quiet activity"),
                P("If lying in bed becomes uncomfortable and sleep is not returning, you might get up briefly and do something quiet in dim light. Return to bed when you feel sleepy again. You do not have to follow advice that feels uncomfortable; consider your safety, how you feel, and your clinician’s guidance."),
                H("Set tomorrow’s worries aside"),
                P("If thoughts about tasks keep repeating, write down one task or question and leave it for the morning. In the morning, keep your usual routine as much as possible without demanding too much to compensate for the night. If sleep problems persistently affect your wellbeing or daily life, discuss them with a health professional.")
            ]),
        new(
            ArticleIds.SmallDayPlan,
            "A day plan with some breathing room",
            "Choose what matters and leave space for life",
            "TipsAndUpdates",
            2,
            [
                P("A plan can provide direction when it reflects your actual energy and allows for surprises. A long list rarely shows how much time travel, transitions, and rest take. Start by asking: what truly matters today, and what can move without serious consequences?"),
                H("Keep the plan short"),
                P("Write down one main task, one small everyday step, and a pause for food or recovery. Leave an open block between them. If a task is vague, define a visible result: not “deal with paperwork,” but “find the form I need.” Keep remaining tasks on a separate list."),
                H("Decide what to do if the buffer runs out"),
                P("Suppose you plan to submit an application in the morning, collect a parcel at midday and leave time free after lunch. The application asks for a document you did not expect. Check the deadline and find out whether you can get the document today. If you can, use the spare time to get it and move the parcel pickup after checking how long it will be held."),
                P("If the document will only be ready tomorrow, note when to collect it and save the application draft. Then see what still makes sense to do today. At the end of the day, leave one line for tomorrow: “Collect document after ten, then submit application.” That gives you a place to pick up in the morning."),
                H("Revise as the day unfolds"),
                P("If circumstances change or your energy drops, adjust the plan: shrink a step, move an item, or ask for help. At the end of the day, consider whether the plan helped you find your way—not how many boxes you checked. A plan is a working support you can change, not a promise to do everything.")
            ]),
        new(
            ArticleIds.AskForHelpTask,
            "Ask for help with one specific part",
            "Describe the task so it is easy to respond",
            "TipsAndUpdates",
            2,
            [
                P("You need to finish an email, but you are unsure whether the request makes sense on a first read. “Can you help me with this email?” leaves the other person with several questions. Think about exactly where you are stuck and what would let you carry on yourself."),
                H("Name the action, the scope and the timing"),
                P("For example: “I’ve drafted an email. Could you read the first paragraph by five today and tell me if the request is clear? I’ll finish the rest.” If you need to talk through a decision, suggest a short call and name one question in advance. If there are private details in the draft, share only the part you can safely pass on."),
                H("Clarify the help you actually need"),
                P("If they offer to rewrite the whole email and you want to keep your own wording, you could say, “Thanks. For now, could you just tell me which sentence is unclear?” If they can look tomorrow, check whether that still fits your deadline. Once someone has agreed to help, let them know if the task gets resolved or the timing changes."),
                H("Keep a fallback"),
                P("If they decline or do not reply, shrink the task, revisit the deadline or ask someone else. For the email, you could read the paragraph aloud and see whether it tells the recipient what to do. If help is urgent or someone’s safety is at stake, use an appropriate urgent channel and keep seeking help for as long as it is needed.")
            ]),
        new(
            ArticleIds.MeaningfulActivity,
            "Choose a small action that matters to you",
            "Connect one step with something you value",
            "TipsAndUpdates",
            2,
            [
                P("When energy is low, the point of a larger task can disappear. Instead of asking, “What should I get done?”, try, “What matters to me in this situation?” It might be care, connection, curiosity, reliability, or rest. A value is not a checklist item or a measure of productivity; it is a direction that can help you choose an action."),
                H("Make the value concrete"),
                P("Choose a five- or ten-minute action in that direction: send someone a kind message, open the document you need, water a plant, or go to bed earlier. Make the step small enough to begin without waiting to feel motivated. If recovery matters most right now, rest can be a meaningful action too."),
                H("Notice the experience, not just the outcome"),
                P("Afterward, notice what was there: interest, tiredness, relief, or nothing in particular. You do not have to force a sense of satisfaction. If the action was unsuitable or unavailable, adjust it or leave it for later. Meaning does not require a big result, and it does not erase real limits.")
            ]),
        new(
            ArticleIds.FlexibleGoals,
            "Keep the direction; adjust the method",
            "A goal can change shape when circumstances change",
            "TipsAndUpdates",
            2,
            [
                P("Plans are often made under one set of conditions and carried out under another. If a plan has become unmanageable, that is a reason to review it, not to blame yourself. Separate three things: the direction you care about, the specific goal, and the method for reaching it. Sometimes the meaning can stay while the deadline or workload changes."),
                H("Choose a workable level"),
                P("You can set three versions in advance: a minimum for a hard day, a usual step, and an extra amount if you have capacity. For exam preparation, that might mean opening your notes and reading one page, reviewing one topic, or studying the whole section. Choose a minimum that still helps you move forward rather than becoming a punishment."),
                H("Review deadlines and agreements"),
                P("If other people depend on the goal, tell them about a delay early and suggest a realistic new estimate. Look for barriers that keep returning: an unclear next step, too little time, fatigue, or missing resources. Revising a plan is a way to manage conditions; sometimes it is also reasonable to change the goal or ask for help.")
            ]),
        new(
            ArticleIds.CelebrateCompletion,
            "Notice a finished step before rushing on",
            "A brief pause can make effort visible",
            "TipsAndUpdates",
            2,
            [
                P("After finishing something, attention often jumps straight to what remains. The day can then feel like an uninterrupted chain of unfinished tasks. Pause briefly and name a fact without exaggerating it: “I sent the email,” “I asked for help,” or “I rested when I was tired.” This is not a required gratitude ritual or a way to pretend everything is wonderful."),
                H("Notice what helped"),
                P("If useful, add one observation: which step worked, what took effort, or what support made a difference. That turns acknowledgment into information for next time instead of a judgment about your worth. Do not compare your pace with someone else’s or dismiss what you did because more remains."),
                H("Choose the next transition"),
                P("After the pause, decide what fits now: continue, switch tasks, ask for support, or stop for today. Finishing does not always mean doing everything perfectly; sometimes it means stopping at an agreed and safe point. On a hard day, you can recognize the effort without needing to feel happy about it.")
            ]),

        new(
            ArticleIds.NameEmotion,
            "Name the feeling more specifically",
            "It can help you see what kind of support is missing",
            "TipsAndUpdates",
            2,
            [
                P("“I feel bad” communicates that things are hard, but it may not suggest what could help. If you can, add one detail: worried, lonely, irritated, ashamed, hurt, or tired. You do not need the perfect word or an explanation for anyone else."),
                H("Separate the feeling from the situation"),
                P("Ask yourself: what happened, what am I feeling, and what matters to me right now? Anger, for example, can sit alongside exhaustion; anxiety may come with missing information. Write down what you notice without turning it into a judgment about yourself or someone else’s intentions. If you cannot find a word, start with what you notice in your body or surroundings."),
                H("Choose a small response"),
                P("Consider whether you need a pause, more clarity, contact with someone you trust, or a safer place. Naming a feeling does not require acting on it immediately. Sometimes noticing it and postponing a decision until you feel steadier is enough. If the distress feels unbearable or you cannot keep yourself safe, seek urgent help.")
            ]),
        new(
            ArticleIds.MixedFeelings,
            "You can have two different feelings at once",
            "Conflicting reactions can coexist",
            "TipsAndUpdates",
            2,
            [
                P("Changes, close relationships, and decisions rarely bring just one reaction. You can be excited about an opportunity and sad about what you are leaving behind; want connection and also need time alone. Mixed feelings do not prove that you are inconsistent or have made the wrong choice."),
                H("Make room for both sides"),
                P("Try finishing two sentences: “I feel glad because…” and “I feel sad or worried because…”. You do not have to make either side cancel the other or decide which one is the “real” feeling. If your thoughts are tangled, write them separately or talk with someone who will not rush you toward an answer."),
                H("What you can find out while feelings are mixed"),
                P("Imagine you have a job offer. You are keen to try something new and sad about leaving your team. Write down what is behind each feeling. The excitement may come from the chance to learn, and the sadness from leaving people you are used to seeing every day. You can keep both notes while you gather the information you need."),
                P("Pick one question whose answer would matter. For example, ask your future manager what the first week would look like and who would help you settle in. If you have already decided, think about which connections you want to keep. You could arrange lunch with former colleagues or take time to say goodbye. Looking forward to what comes next and missing what came before can both continue after the choice."),
                H("Decide with values and circumstances in mind"),
                P("Feelings offer information, while decisions can also consider safety, facts, commitments, and what matters to you. Choose a next step that does not require denying either side. It may help to wait, gather information, or discuss the choice with someone you trust.")
            ]),
        new(
            ArticleIds.AngerPause,
            "Pause before replying in anger",
            "Reduce risk first, then decide what to say",
            "TipsAndUpdates",
            2,
            [
                P("Notice early signs such as feeling hot, a clenched jaw, tense shoulders, or an urge to send a message immediately. These are cues to slow down, not a diagnosis. If it is safe, pause the conversation and name a time: “I want to discuss this, but I may respond harshly right now. I need 20 minutes. I’ll come back at 7:30 p.m.; if I can’t, I’ll message you.” Choose a time you can realistically keep."),
                H("Make the pause a pause, not a punishment"),
                P("Move to a calmer place and choose one simple, neutral action: drink water, walk somewhere safe, or name a few things around you. You do not have to force the anger away; the aim is to regain some choice over what you say and do. Do not follow up with threats or cutting messages, use alcohol to calm down, or drive if you feel too activated."),
                H("Return to one issue at a time"),
                P("When the intensity has eased, describe one specific event without labels: “When… happened, I felt… What matters to me is… Could we…?” Make one request and try to hear the other person’s response. If the conversation heats up again, agree on a next step or take another pause. Resume only if it is safe."),
                H("Put safety before making up"),
                P("If there are threats, violence, stalking, or you fear you may harm yourself or someone else, stop trying to resolve the argument. If you can do so safely, move somewhere other people are nearby and contact someone you trust. If danger is immediate, contact local emergency services. Do not stay alone together if that is unsafe. If anger repeatedly leads to insults, threats, or destructive behavior, consider discussing it with a professional; noticing situations and early signs beforehand can give you concrete examples to bring.")
            ]),
        new(
            ArticleIds.ShameKindness,
            "Meet shame without humiliating yourself",
            "You can repair a mistake without punishing yourself",
            "TipsAndUpdates",
            2,
            [
                H("Separate the feeling from the facts"),
                P("Shame can turn one action into a verdict on your whole identity: “I made a mistake” becomes “I am a bad person.” Describe the situation specifically and without labels: what did you say or do, what happened next, and who was affected? This does not remove responsibility; it helps identify what can be addressed."),
                H("Acknowledge impact without guessing"),
                P("If your words or actions affected someone, acknowledge that directly and briefly. You might say, “I interrupted you, and I can see that may have felt dismissive.” You do not need to lead with your intentions or ask for forgiveness. Ask whether they are open to discussing what might help repair things, and respect their answer."),
                H("Choose a realistic repair"),
                P("An apology, correcting an error, or changing a specific behavior may be appropriate. Some consequences cannot be undone quickly, and showing change over time may matter more. Choose one real step without promising what you cannot guarantee. Punishing yourself does not rebuild trust or repair harm."),
                H("Keep self-respect in the picture"),
                P("Try speaking to yourself as someone who is accountable and still deserves respect: “I regret what I did. I can acknowledge it and decide what to do next.” Self-kindness is not an excuse. It can keep your attention on responsibility and action instead of an endless stream of self-insults."),
            ]),
        new(
            ArticleIds.GuiltRepair,
            "Guilt: repair something or let it go",
            "Separate responsibility from endless self-blame",
            "TipsAndUpdates",
            2,
            [
                P("Guilt can point to a boundary you crossed or harm you caused. But feeling guilty does not prove that you are responsible for everything. Look at a specific action rather than passing a verdict on your whole self."),
                H("If you caused harm"),
                P("Name what happened and what can realistically be repaired. If appropriate, offer a specific apology without making excuses and ask what the affected person wants. An apology does not require them to forgive you or continue contact. Take a reasonable repair step and change what is within your control."),
                H("If it is not yours to carry, or you have made amends"),
                P("Check whether you are taking responsibility for someone else’s feelings, circumstances, or choices. Once you have made a reasonable repair, endless self-punishment does not help the person who was hurt. You can acknowledge regret, learn from it, and choose what to do next. A complex or painful situation may be worth discussing with a professional.")
            ]),
        new(
            ArticleIds.EnvyInformation,
            "Envy can point to something you want",
            "Turn comparison into a direction of your own",
            "TipsAndUpdates",
            2,
            [
                P("Envy can feel uncomfortable and may tempt you to judge yourself. The feeling does not define whether you are a good person. Sometimes it points to a wish that has not had much attention: more freedom, recognition, closeness, or time for something meaningful."),
                H("Name the need behind the comparison"),
                P("Ask what exactly you envy and which part you genuinely want in your own life. Separate the value you want from the other person’s way of pursuing it. Independence may matter to you even if that person’s route to it would not suit you."),
                H("Choose a manageable step without copying"),
                P("Consider one action for this week: ask for more responsibility, contact someone close, or make time to practise a skill. You may find the wish came from comparison rather than your own values; then you can let it go. The aim is not to become someone else, but to hear your own direction more clearly.")
            ]),
        new(
            ArticleIds.AllowSadness,
            "Sadness does not have to disappear right away",
            "Make room for the feeling and choose support",
            "TipsAndUpdates",
            2,
            [
                P("Loss, a breakup, disappointment, or exhaustion can come with sadness. You do not have to explain it immediately or force yourself to cheer up. You can acknowledge “this is hard right now” even if you do not yet know what to do about it."),
                H("Choose a gentle source of support"),
                P("Ask what is available now: some time alone, a message to someone close, food, rest, or one necessary task. You do not need to do everything at once. When asking for support, be direct: “I do not need a solution; could you stay with me?” or “Could you help with one specific task?”"),
                H("When familiar visits come to an end"),
                P("After a friend moves away, you notice that evenings are especially sad. You used to meet around that time. You might say to yourself, “I miss seeing them.” If you want contact, suggest a short call on a day that suits you both. If you are too tired to talk today, choose something that could support you over the next hour. You could heat up dinner or ask someone to send a voice message."),
                P("You may still be sad afterwards. There is no deadline for feeling better. It may help to notice whether you want one conversation today or would like to arrange more regular contact."),
                H("Care for yourself without demanding a mood change"),
                P("Basic needs still matter when sadness does not lift after one step. If it continues to disrupt daily life or becomes heavier, consider professional support. Asking for help does not mean you have failed; it may be the next available way to be supported.")
            ]),
        new(
            ArticleIds.Numbness,
            "When it is hard to feel anything",
            "Do not force yourself to open up at once",
            "TipsAndUpdates",
            2,
            [
                P("Numbness or a sense of emptiness can feel unsettling. The feeling alone cannot tell you what caused it. You do not have to make yourself cry, revisit memories, or explain everything immediately. Start with a neutral point of reference and what could help you through the next few minutes."),
                H("Check simple needs"),
                P("Notice where you are, what time it is, and what your body may need: water, food, warmth, rest, or a quieter place. Choose only what is available. You might message someone close: “I cannot find the words right now; could you stay in touch for a bit?”"),
                H("Choose a neutral point of reference"),
                P("If it helps, name a few ordinary details around you: the color of an object, a familiar sound, or the next thing you can see from where you are. You can keep your eyes open and skip any detail that feels uncomfortable. There is no need to make the numbness disappear; the aim is simply to make the next few minutes more manageable."),
                H("Seek support if it persists"),
                P("If the numbness frightens you, lasts, or makes self-care and daily tasks difficult, discuss it with a professional. Do not automatically attribute new, severe, or painful symptoms to an emotional state; seek medical assessment when appropriate.")
            ]),
        new(
            ArticleIds.EmotionWave,
            "A feeling can change, even if not right away",
            "Notice it without using a stopwatch",
            "TipsAndUpdates",
            2,
            [
                P("A strong feeling can seem permanent, especially while you are in the middle of it. It may change gradually, in waves, or not yet change at all. You do not have to wait for it to disappear before caring for yourself or choosing a safe next step."),
                H("Notice without demanding a lower number"),
                P("If it helps, name the feeling and rate its intensity from zero to ten. The rating is not a test: you do not have to make the number smaller. You can also notice where you are, what happened beforehand, and what offers a little support now."),
                H("If the feeling grows stronger"),
                P("First check whether you are in immediate danger or need urgent medical help; if so, focus on reaching help. Otherwise, ask what would help you through the next few minutes and choose one small action or one person to contact. Skip the number rating if it adds pressure. If a decision can safely wait, you may return to it when you have more room to think."),
                H("Choose an action for the next few minutes"),
                P("Try one simple support: sit down, drink water, move away from noise, or contact someone you trust. Later, you can check in again and compare only with your own earlier experience. If it has not changed, that is not failure; choose another kind of support or seek help if coping feels difficult.")
            ]),
        new(
            ArticleIds.BodyNoticingChoice,
            "Notice your body at a comfortable pace",
            "An outside anchor is also an option",
            "TipsAndUpdates",
            2,
            [
                P("Attention to breathing and body sensations helps some people and increases discomfort for others. You can stop a body scan at any time. The aim is not to find the correct sensation, but to choose a safe way to orient yourself that suits you now."),
                H("Try a brief check-in"),
                P("If it feels comfortable, notice one neutral detail: your feet on the floor, your back against a support, or the temperature of the air. You do not need to change your breathing or make yourself relax. Stay with the observation only as long as it feels okay."),
                H("Shift focus if discomfort grows"),
                P("If focusing on your body increases anxiety, open your eyes and name a few things around you, such as their colour or shape. You do not have to return to body sensations. Do not automatically attribute new, severe, or painful symptoms to anxiety; discuss them with a clinician. An outside anchor does not have to be visual: you might name a familiar sound, read the time on your phone, or notice an object within reach. Choose only what is accessible and comfortable; if none of these options helps, you can stop without replacing the exercise.")
            ]),
        new(
            ArticleIds.PauseBeforeReact,
            "Pause between an impulse and a reply",
            "First decide whether waiting is safe",
            "TipsAndUpdates",
            2,
            [
                P("A strong feeling can push you to send a message, agree, or refuse immediately. A short pause can help you check whether your response fits your goal. But waiting is not always helpful: if delay creates risk or affects something important, reply briefly and clearly now."),
                H("Save a draft"),
                P("Decide what you want to do: share a fact, ask a question, set a boundary, or agree on a time. If waiting is safe, draft your message and leave it for a few minutes. Then remove blame or phrases that do not serve your goal. A slow breath may help you pause, but it does not have to change how you feel."),
                H("Choose a response for the situation"),
                P("Reread the message and check whether your request or information is clear. You can reply briefly, ask for time, or return to the conversation later. If safety, a deadline, or urgent help is involved, do not use a pause to avoid it; communicate what is needed or seek support."),
                P("For example: “I have read this. I need some time to think and will reply by tomorrow afternoon.” Or: “I cannot agree to that, but I can discuss another option.” Give a time only if you can reasonably keep it; a brief, honest reply is enough.")
            ]),
        new(
            ArticleIds.EmotionalBoundary,
            "Someone else's feelings are not yours to fix",
            "You can care and still keep your boundaries",
            "TipsAndUpdates",
            2,
            [
                P("When someone close is struggling, it is easy to feel responsible for finding a solution or removing their distress. Support does not require taking responsibility for another person’s feelings or choices. Your care can be warm and still have limits."),
                H("Ask what kind of help would be useful"),
                P("Try: “Would it help if I listened, helped with one specific thing, or thought through options with you?” Offer only what you can genuinely do, such as a ten-minute conversation or help with one task. Do not promise constant availability if you cannot provide it."),
                H("State your boundary clearly"),
                P("You might say: “I care and can talk now, but I cannot solve this for you.” If you cannot help, suggest another resource only when appropriate. If there is immediate danger, do not rely on personal support alone; involve a trusted person, professional, or emergency service.")
            ]),
        new(
            ArticleIds.SupportWithoutFixing,
            "Be there without fixing everything",
            "Ask what kind of support is needed",
            "TipsAndUpdates",
            2,
            [
                P("A friend writes, “Everything landed on me today.” You may want to offer a solution straight away. First show that you are available to be there with them. “That sounds like a hard day. Do you want to talk, or would it help to just stay in touch for a bit?” If they want to talk, ask what kind of support would feel right now."),
                H("Listen and check what you heard"),
                P("Let the person finish. You might say, “It sounds like the hardest part was facing that alone. Did I get that right?” If they correct you, take it on board. If they would rather not explain, leave that choice with them. You could sit together, go for a walk or offer to talk later."),
                H("Offer help you can follow through on"),
                P("For example: “I have fifteen minutes for a call now. If you like, I can bring some groceries this evening.” Wait for their answer before acting on their behalf. If you have limited energy, say when you can talk again or ask whether there is someone else they would feel comfortable reaching out to. Promise what you can actually do."),
                H("Get help if there is immediate danger"),
                P("If the person or someone nearby is in immediate danger, contact local emergency services straight away. You can also involve a trusted adult or someone else who can help in person, if safe. Do not promise to keep an immediate threat secret.")
            ]),
        new(
            ArticleIds.AfterCrying,
            "After crying, give yourself time",
            "Start with simple needs, not an explanation",
            "TipsAndUpdates",
            2,
            [
                P("After intense crying, you might feel tired, shaky, numb, or relieved; people respond differently. You do not have to explain the tears or force yourself to calm down. Check the immediate situation: are you somewhere safe? Do you need water, warmth, a comfortable position, or another person nearby? Choose only what feels suitable."),
                H("Make the next step very small"),
                P("You might wash your face, drink some water, wrap up, or simply sit. If those actions do not help or feel unpleasant, there is no need to do them “correctly.” Put off major decisions until you have more capacity. If you want, message someone you trust: “I’m having a hard time. Could you stay in touch for a bit?”"),
                H("Return to activities gradually"),
                P("When you are ready, choose one small task or rest. Crying does not mean you are weak or back at the beginning. If crying often interferes with daily life, your wellbeing is getting worse, or you cannot stay safe, reach out to a professional; seek emergency help if danger is immediate.")
            ]),

        new(
            ArticleIds.SpecificRequest,
            "Make a specific request",
            "Brief context, an action, and a suitable time",
            "TipsAndUpdates",
            2,
            [
                P("Hints and long explanations can hide what you are asking for. Try a simple structure: brief context, a specific action, and a time. For example: “I’d like to talk about the schedule. Do you have ten minutes after dinner today?” This does not guarantee agreement, but it gives the other person something clear to respond to."),
                H("Leave room for choice"),
                P("Ask whether now works and be ready for a no or another time. If it is not urgent, offer two options. Do not add a threat or guilt to get agreement. If you are setting a boundary, also say what you will do yourself."),
                H("Check what the answer means"),
                P("If a yes is vague, clarify the time or next step. If there is no answer yet, agree when to revisit it or decide what you can do independently. In an unsafe situation, an ordinary conversation may not be enough; choose a safer way to get support.")
            ]),
        new(
            ArticleIds.ListenReflect,
            "Understand first, then respond",
            "Check the meaning before offering advice",
            "TipsAndUpdates",
            2,
            [
                P("In a tense conversation, it is easy to prepare your reply while the other person is still speaking. Briefly reflecting what you heard can check your understanding and give them a chance to correct it. This is not a way to win an argument; it helps you avoid responding to something they did not say."),
                H("Summarize one main point"),
                P("Choose one idea: “If I understood, you were upset that the plans changed without warning?” Then pause and let the person clarify. Do not immediately add a defense, diagnosis, or solution. If you are unsure, ask what you missed."),
                H("Give the other person room to correct you"),
                P("A colleague says, “I’m finding this schedule hard.” You ask, “Have I got it right that the early starts are difficult?” They reply, “The start time is fine. I get my shifts too late.” You can say, “I see. You need to know sooner which days you’re working.” You now have a clearer problem to discuss: how much notice they get."),
                P("If you make the schedule, ask how many days’ notice they need before promising a change. If someone else decides the schedule, you can offer to help them put their request into words."),
                H("Ask what would help now"),
                P("You might ask: “Would you like me to listen, or should we think through what to do?” Reflecting a point does not mean agreeing with every judgment or giving up your boundaries. If the conversation becomes unsafe or too intense, pause and return only under suitable conditions.")
            ]),
        new(
            ArticleIds.BoundarySentence,
            "A boundary is clearer when it speaks about you",
            "Say what works for you and what you will do",
            "TipsAndUpdates",
            2,
            [
                P("A boundary is not a way to make someone behave differently. It is a clear statement of what is acceptable to you and what you will do if a situation continues. Choose one specific event instead of explaining the whole relationship. If speaking directly could lead to threats or violence, do not rehearse it alone; consider safety and support first."),
                H("Keep it brief and use “I”"),
                P("Try this structure: “When X happens, Y is difficult for me. I am asking for Z; if it continues, I will do W.” For example: “I can discuss this without insults. If they continue, I will end the call.” Promise only an action you can take yourself. You do not have to prove that your boundary is valid or get the other person to agree."),
                H("Repeat once, then follow through"),
                P("If you are drawn into an argument about whether you are allowed to set a boundary, calmly repeat it without adding new defenses. Then do what you said, if it is safe. Someone may be upset by a boundary, and it can still matter. If circumstances change, you may revise it or ask for help maintaining it.")
            ]),
        new(
            ArticleIds.NoWithoutEssay,
            "You can say no without a long defense",
            "Be clear without proving that your reasons are good enough",
            "TipsAndUpdates",
            2,
            [
                P("Saying no may disappoint someone or invite questions, and you may worry that the relationship will suffer. If refusing is safe, a clear sentence is enough. You can care about the other person and still decline. Decide what you can actually offer before answering; do not promise something you cannot or do not want to do just to relieve pressure."),
                H("Choose words that fit"),
                P("You might say, “Thanks for asking, but I can’t this time,” “I don’t have capacity for this right now,” or “That time does not work for me.” You may offer another option if you want to, but an alternative is not required. You also do not have to share every personal reason. Being kind does not mean being vague."),
                H("Handle follow-up pressure"),
                P("You do not need to invent a new explanation each time the person asks again. You can calmly repeat: “I understand you hoped for a different answer, but my answer is still no.” If needed, end the conversation or reply later. If refusing could bring threats, control, or harm, do not try to hold the boundary alone: choose a safer way to communicate, involve someone you trust, and leave if you can. If danger is immediate, contact local emergency services.")
            ]),
        new(
            ArticleIds.DifficultTalkOpening,
            "Give a difficult conversation a small goal",
            "Start with one event and one request",
            "TipsAndUpdates",
            2,
            [
                P("A difficult topic can quickly turn into a judgment about the whole relationship. Before talking, write down one goal: what do you want to clarify, solve, or simply let the other person know? Then choose one specific event and one request. If you are angry, exhausted, or afraid, it is okay to pause; the conversation does not have to happen immediately."),
                H("Describe the event and its effect"),
                P("Choose a time when you both have some calm and enough time. Say what you observed, how it affected you, and what change you would like to try. For example: “When plans change at short notice, I struggle to arrange childcare. Could we try to let each other know earlier?” Avoid claims about motives such as “You always” or “You don’t care.”"),
                H("Leave room for a response"),
                P("Listen to how the other person understood you, then clarify one misunderstanding or agree on a workable next step. If the conversation gets too heated, arrange a pause and a time to return. If speaking directly could lead to violence or retaliation, do not treat communication skills as protection; seek help from someone you trust or a professional service.")
            ]),
        new(
            ArticleIds.RepairAfterConflict,
            "Return to a conversation after an argument",
            "Check readiness and choose one point to clarify",
            "TipsAndUpdates",
            2,
            [
                P("After an argument, you may want to explain everything immediately or never return to it. Before trying to clarify, ask whether the other person is willing to talk and check whether you feel ready. A modest first conversation can aim to understand one moment, not resolve the whole relationship."),
                H("Stay with one specific event"),
                P("Describe what happened without labels or guesses about motives. Name your part, if there is one, and ask how the other person saw it. Listening to their account does not mean you automatically agree. If your accounts differ, clarify one fact or what a phrase meant instead of arguing about everything at once."),
                H("Start with one moment and a small agreement"),
                P("During a walk, one of you checked work messages several times and you ended up arguing. When you feel ready to return to it, ask: “Could we spend ten minutes this evening talking about what happened on the walk?” If the other person is not ready, give them time. You can ask if they would like to suggest a time themselves."),
                P("In the conversation, name a concrete action: “I answered several work messages while you were telling me about your day. What was that like from your side?” Hear the answer and check anything that matters to you. If it suits both of you, agree to say in advance when one of you needs to be reachable and to choose a time for a walk without work messages. If you have not reached an agreement, you can end with what you have learned about each other so far."),
                H("End the conversation with care"),
                P("Name what is clearer and what might come next: a small agreement, another conversation, or time to think. If tension rises, agree on a pause. If there are threats, intimidation, or fear, do not pursue reconciliation at any cost: end the conversation, move somewhere safe, and seek support.")
            ]),
        new(
            ArticleIds.ApologyResponsibility,
            "Apologize with accountability and boundaries",
            "Name the specific action without excusing its impact",
            "TipsAndUpdates",
            2,
            [
                P("At a meeting, you interrupted a colleague and the discussion moved on. You can name what you did and what followed: “I interrupted you, and we didn’t get to hear your full proposal. I’m sorry.” If you do not know what effect it had, give the person room to tell you when they are ready."),
                H("Repair what is still within reach"),
                P("Offer a step you can take: “If you’d like to bring the proposal back at our next meeting, I’ll ask for time on the agenda.” If people took the interruption to mean your colleague had no objections, you can offer to clarify that with those who were there, with your colleague’s agreement. Ask which option works for them."),
                H("Let the other person choose whether to respond"),
                P("If they want to say how it affected them, hear them out. If they want a pause, give them one. You could say, “I understand. I’ll give you some time.” Explanations and requests for forgiveness can wait. Follow through on what you can change. At the next meeting, for example, wait for the speaker to finish."),
                H("Respect both people’s boundaries"),
                P("If they have asked for no contact, respect that request, including through mutual friends. You can acknowledge your mistake and end a conversation that turns threatening or insulting. Revisit the repair when it is safe and doing so respects the other person’s request for distance.")
            ]),
        new(
            ArticleIds.FeedbackAsInformation,
            "Separate feedback about work from your worth",
            "Look for specific information, not a verdict about you",
            "TipsAndUpdates",
            2,
            [
                P("A comment about one result can sound like a judgment of your whole self, especially when it is unexpected or delivered sharply. Pause and separate three things: the exact words, an observable fact, and the conclusion you drew about yourself. “The report needs an example” describes the work; “I cannot do anything right” is a global judgment."),
                H("Clarify the feedback"),
                P("If the comment is vague, ask for one example and what change would be noticeable. Choose one realistic point to try in your next piece of work. Not every delivery is useful: insults and humiliation do not become constructive just because they are called feedback."),
                H("Turn vague feedback into a change you can check"),
                P("Suppose someone says, “The report looks unfinished.” Ask, “Which section do you mean? What should the finished version include?” If it turns out the table is missing its date range, add it and check whether a reader can tell which month the figures cover. Sometimes one question is enough to give you a clear task."),
                P("If two people ask for opposite edits, ask whoever approves the work which criterion takes priority. If you get another personal remark in place of an example, you can end the conversation and ask for comments on the work in writing. You can consider both whether the feedback is useful and how you are being spoken to."),
                H("Decide what to do next"),
                P("You do not have to respond immediately. You can note the useful part, think it over later, or ask someone who knows the context. If the feedback conflicts with facts or an agreement, clarify that calmly. One task and one evaluation do not define all of your abilities.")
            ]),
        new(
            ArticleIds.ReceiveNo,
            "When someone says no",
            "A refusal of one request is not always a rejection of you",
            "TipsAndUpdates",
            2,
            [
                H("Clarify what the answer applies to"),
                P("“No” may refer to a particular request, the timing, or one option. Avoid drawing a quick conclusion about the relationship or your worth unless the person has said that. If it is appropriate, you can calmly check: “Do you mean this isn’t possible right now?”"),
                H("Respect the boundary"),
                P("When the refusal is clear, do not turn clarification into pressure. The other person may decline or choose not to explain. You can feel disappointed, take a pause, and decide what to do next. Accepting the answer does not mean you must agree that it is fair in every way; it means not trying to obtain agreement through pressure."),
                H("Find another route"),
                P("If the need remains, separate the need from this particular source of help. You might ask once about a different time or option if the person seems open to that. Otherwise, consider whom else to ask, which part you can handle yourself, or whether the task can wait."),
                H("Make room for disappointment"),
                P("Name the feeling plainly: “I’m disappointed; I was counting on help.” You do not have to convince yourself the refusal does not matter or that you should feel calm immediately. When the first reaction settles, review your options and choose one next step. One declined request does not define your worth."),
            ]),
        new(
            ArticleIds.CheckAssumption,
            "Check a guess with a question",
            "Clarify the meaning before building a story",
            "TipsAndUpdates",
            2,
            [
                P("An unclear message leaves room for guesses: a short reply may seem cold, and a pause may feel deliberate. But one signal rarely gives the whole picture. Before drawing a conclusion, separate what you observed from what you inferred."),
                H("Ask one neutral question"),
                P("If the answer matters, ask: “Did I understand correctly that…?” or “Did you mean…?” Leave out accusations and avoid sending a string of messages. If the answer is not urgent, give the person time; choose when you will check again instead of refreshing the chat constantly."),
                H("Decide whether more clarity is needed"),
                P("If clarification would not change what you do, you can leave the question open. If it would, wait for an answer or explain what you need to know and by when. If the conversation is unsafe, choose another route or seek support. The aim is useful clarity, not absolute certainty."),
                H("When a plan is still uncertain"),
                P("You suggest meeting on Saturday and get the reply “We’ll see.” If you need to plan your day, ask about the arrangement: “Are we still keeping Saturday as an option, or shall we each make our own plans for now?” That lets the person clarify the answer without having to explain their mood or why their message was short."),
                P("If you want to discuss how the exchange came across, raise it separately when there is time to talk. You could say, “I wasn’t sure how to take the short reply. What did you mean by it?” If conversations keep circling back to the same guesses, try agreeing on how you will both confirm plans next time.")
            ]),
        new(
            ArticleIds.AskSupport,
            "Ask for support by naming what would help",
            "A clear request can make it easier to begin",
            "TipsAndUpdates",
            2,
            [
                P("Asking can feel difficult when you are already struggling. You may fear rejection, judgment, or becoming a burden. Start by identifying what would help right now: being heard, thinking through options, practical help, or simply not being alone. The request can be small and limited in time."),
                H("Name the support and the time"),
                P("Be specific: “Today has been rough. Could you listen for ten minutes without advice?” or “Could you help me book an appointment? I am finding it hard to start.” Ask whether now works for the other person. They can agree, decline, or suggest another option. You do not have to tell the whole story to justify asking."),
                H("If it does not work this time"),
                P("A no or a busy moment does not always mean that you are not valued. Consider asking another trusted person, choosing a different kind of support, or making the request smaller. If you are in immediate danger or cannot keep yourself safe, do not rely on one loved one alone; involve emergency or professional support.")
            ]),
        new(
            ArticleIds.ConflictNotFailure,
            "Disagreement does not always mean a relationship is over",
            "Notice how you treat each other",
            "TipsAndUpdates",
            2,
            [
                P("Differences of opinion can happen even in close relationships. What matters is not only what is said during a disagreement, but what happens afterwards: whether people listen, take responsibility, and change specific behaviour. One argument alone cannot answer every question about a relationship’s future."),
                H("Discuss one issue at a time"),
                P("If you are both safe and willing to talk, choose one event or request. Describe what happened, how it affected you, and what specific change might help. Ask how the other person saw it. You do not have to agree on everything or solve it all in one conversation."),
                H("Do not put reconciliation above safety"),
                P("Respect and responsibility need to be mutual; they are not yours alone to provide. If there are threats, violence, control, or fear for your safety, focus first on protection and support. A reconciliation conversation is not required and may not be safe.")
            ]),
        new(
            ArticleIds.MakeExpectationsClear,
            "State expectations in advance",
            "Do not wait for someone to guess",
            "TipsAndUpdates",
            2,
            [
                P("You and someone close to you agree to tidy up before guests arrive. By evening they have cleared the table, and you were counting on an empty sink too. “Tidy up” may have meant different things to each of you. If the result matters, say what you need and when you need it."),
                H("Name the result, the time and your own part"),
                P("Explain why the timing matters: “Guests arrive at seven. Can you clear the dishes from the table and empty the sink by half past six? I’ll wipe the table and bring the chairs.” Ask whether they can take on both jobs. If they only have time for the table, you can share out the rest in advance or decide that some dishes can wait."),
                H("Check what you have agreed to"),
                P("Summarise it in your own words: “So you’ll clear the table, and I’ll do the sink and chairs. Can we both be ready by half past six?” In an everyday conversation, a quick check like that is usually enough. If more people are involved or the work spans several days, a short message with the tasks gives everyone something to refer back to."),
                H("Update the plan when things change"),
                P("If the other person tells you they will be late, work out what is still possible. If they keep agreeing and leaving the work to you, bring up the pattern at a calmer time: “I ended up finishing both parts again. Can we agree on a share each of us can manage?” Until you agree on a new plan, count on what you are prepared to do yourself and say in advance what you can take on.")
            ]),
        new(
            ArticleIds.DigitalBoundaries,
            "Boundaries in messaging",
            "Notifications do not have to run your day",
            "TipsAndUpdates",
            2,
            [
                P("You sit down to dinner, the family chat lights up and a message from work appears over it. Before muting everything, consider where a request that needs a quick response might actually come from. The family chat may be able to wait, while a call from someone in your care may need to get through."),
                H("Agree on how people can reach you"),
                P("Set a clear expectation and start with one part of the day. For example: “I rarely check the chat after seven. If we need to sort something out tonight, call me.” For work messages, check your team’s rules and any on-call rota. If you are expected to answer in the evening, agree which requests need a response and who can cover the others. Give people a response time you can realistically keep."),
                H("Adjust one chat and check the urgent route"),
                P("Try muting one busy chat that can wait for a few days. Keep your chosen route open for important messages. If you use Do Not Disturb, ask someone close to make a test call at a convenient time and check that you hear it. Decide when you can catch up on messages and reply in one sitting."),
                H("See what needs adjusting"),
                P("If you missed an important request, work out which channel or timing needs to change. If important messages are getting through but you still open the chat during dinner, try leaving the phone face down and returning to messages afterwards. If someone threatens you or checks your phone, consider whether changing settings is safe. If you can, ask for support in person or use a device they cannot access.")
            ]),
        new(
            ArticleIds.FamilyPressure,
            "When family members pressure you with advice",
            "Thank them and say you will decide",
            "TipsAndUpdates",
            2,
            [
                P("At dinner with family, you mention work and once again hear, “You should have quit ages ago.” Maybe you just wanted someone to listen. Before you reply, decide what you want from the conversation: support, advice on one question or a change of subject."),
                H("Say what you are willing to discuss"),
                P("You could say, “I can see you’re worried. I’ll make the decision about work myself. Could you just hear me out for now?” If there is a specific kind of advice you would welcome, say where it ends: “I’d appreciate your thoughts on my CV. I don’t want to discuss quitting today.” Choose words that sound like you."),
                H("Choose what to do if the pressure continues"),
                P("If they insist again, repeat a brief line: “I’ve said I’m not ready to discuss this.” Then suggest another topic or take a break if you can step away safely. Choose an action within your control, such as ending the call, leaving messages on that topic unanswered or returning to the conversation later."),
                H("If a direct answer could put you at risk"),
                P("If there are threats, violence or a risk of losing housing or essential support, focus on finding a safe way forward. You can put off the conversation and talk in a safe setting with someone you trust or a support service. Start by identifying whom you can reach and where you could speak freely.")
            ]),
        new(
            ArticleIds.FriendshipInvitation,
            "Invite someone without making a big plan",
            "A small invitation is easier to accept or decline",
            "TipsAndUpdates",
            2,
            [
                P("You have been meaning to see a friend, but the conversation always ends with “We should get together sometime.” Try suggesting a short visit that fits into your own day. It gives the other person a clearer idea of whether they have the time, energy and interest."),
                H("Offer one clear option"),
                P("Say when, what and roughly how long. For example: “Fancy a twenty-minute walk after work on Thursday? I can meet at six by the park.” If travel or walking is difficult for either of you, you could suggest a ten-minute call or a cup of tea near home. One workable option is enough. You can add: “We can pick another day if Thursday doesn’t work.”"),
                H("Confirm details once they say yes"),
                P("If they agree, briefly confirm the time and place. If they suggest another day, check that it works for you before committing. If they say “I can’t this week,” you could reply: “Thanks for letting me know. Give me a shout if you’d like to meet another time.” You can accept a clear no without suggesting more options or asking them to explain."),
                H("Keep time for your own plans"),
                P("If there is no confirmation, you do not need to hold the whole evening open. If you need an answer by a certain time, say so in the invitation: “Let me know by Wednesday evening so I can plan Thursday.” If that time passes, make your own plans. Silence leaves it unclear whether they might like to meet later. If several invitations go unanswered, you can leave the next move to them and spend time with people who are available now.")
            ]),
        new(
            ArticleIds.SmallConnection,
            "Start with a small connection",
            "Contact does not have to begin with a deep conversation",
            "TipsAndUpdates",
            2,
            [
                P("Loneliness can make the first step feel unusually hard. You do not have to become sociable overnight or find a close friend right away. Choose a low-pressure contact: send an acquaintance one line, greet a neighbor, spend time near people in a familiar place, or join a conversation about a neutral topic. A small step is an experiment, not a test."),
                H("Match the contact to your capacity"),
                P("Think about what usually feels manageable: a message, a short call, a group activity, or simply being in a familiar public place. You can set a time limit and plan how to leave if you get tired. Choose a person and setting with less pressure. If there is no reply, do not use one moment to judge your worth; try another time or format."),
                H("Notice what suits you"),
                P("Afterward, note what felt comfortable, what took energy, and how long you needed to recover. The goal is not to count conversations or endure an unpleasant setting. If loneliness keeps interfering with daily life or your wellbeing is getting worse, consider reaching out to a trusted person or professional.")
            ]),

        new(
            ArticleIds.OrientNow,
            "Check where you are now",
            "A gentle way to orient to the present",
            "TipsAndUpdates",
            2,
            [
                H("Orient without rushing"),
                P("When attention is pulled into the past or an anxious future, it can sometimes help to notice what is around you. This is not a way to force yourself to calm down or a test of how focused you are. Keep the goal modest: notice a few neutral facts about the present, then choose where to place your attention next."),
                H("Name simple facts"),
                P("Keep your eyes open if that feels more comfortable. Look around and name where you are, roughly what part of the day it is, and one nearby object. You might describe its color, shape, or purpose. Then notice one more neutral cue, such as a sound outside, a line on the wall, or light on a surface. You do not need to find meaning in it."),
                H("Make the exercise your own"),
                P("Choose only observations that do not feel overwhelming. You do not have to list many details, move, touch anything, or focus on breathing. You could repeat one sentence: “I am here; it is morning; there is a table in front of me.” If words do not come, simply looking at an object is enough."),
                H("Check whether it suits you"),
                P("After a few seconds, ask yourself whether things feel a little clearer, unchanged, or more uncomfortable. Any answer is okay. If distress increases, stop and switch to something that feels safer; you can ask someone you trust to stay with you. You do not have to achieve calm or push through."),
            ]),
        new(
            ArticleIds.GroundingChoice,
            "Choose grounding that suits you",
            "Not everyone is comfortable focusing on the body",
            "TipsAndUpdates",
            2,
            [
                H("Grounding is a choice, not a rule"),
                P("Grounding often means a brief exercise for noticing the present, but there is no single version that works for everyone. Some people prefer looking at objects or listening to a sound; attention to breathing or the body can feel uncomfortable for others. You can skip any method and stop at any time."),
                H("Start with something outside you"),
                P("Choose one simple detail nearby: name a color, find an object with straight lines, or describe what an object is used for. Another option is to notice a steady background sound without trying to identify its source. Stay with one cue for a few seconds, then check how you feel."),
                H("Notice body sensations only if you want to"),
                P("If it feels comfortable, notice the support of a chair, the position of your feet, or the fabric of a sleeve. You do not need to scan your whole body, change position, or close your eyes. If body awareness brings pain, numbness, strong tension, or unwanted memories, skip it and choose an outside object instead."),
                H("Keep permission to change course"),
                P("Ask yourself: is this manageable, neutral, or making things harder? If manageable, you can continue briefly. If nothing changes, that is information, not failure. If you feel worse, stop. The aim is not to guarantee relief; it is to find support that suits you without pressure."),
            ]),
        new(
            ArticleIds.AfterNightmare,
            "After a nightmare, return gently to the present",
            "You do not have to interpret or replay the dream",
            "TipsAndUpdates",
            2,
            [
                P("After a nightmare, your body may keep reacting as if danger were still present. Do not demand that you fall asleep immediately or understand what the dream means. If it feels okay, turn on a light, look around, and remind yourself, “That was a dream; I am awake now.” You might name where you are, today's date, or one familiar object. If focusing on your surroundings or body makes you more distressed, stop and choose something else."),
                H("Choose a calm next step"),
                P("Sit comfortably, drink some water, or do a familiar quiet activity. If it helps, message someone you trust; if you do not want to wake anyone, you can leave a light on. You do not have to write the dream down or discuss it in the night. Return to bed when you feel ready rather than following a strict schedule."),
                H("If nightmares keep recurring"),
                P("Notice only details that may help you talk with a professional, such as how often they happen and how they affect sleep and daytime life. You do not need to find a symbolic explanation on your own. If nightmares regularly disrupt rest or connect to a difficult experience, discuss them with a healthcare professional or psychologist. If danger is immediate, focus first on safety and urgent help.")
            ]),
        new(
            ArticleIds.AnniversaryReaction,
            "A difficult date can call for a gentler plan",
            "A reaction may come before, during, or after the date",
            "TipsAndUpdates",
            2,
            [
                P("Dates connected with loss, change, or a painful event can bring different reactions. Distress may appear beforehand, on the day, or afterward; some people notice little or no reaction. None of these responses means you are grieving or coping “wrong.” You do not owe anyone an explanation for why the date matters to you."),
                H("Decide how you want to spend the day"),
                P("If possible, leave fewer commitments and decide in advance whom you could message or call. You may remember the person or event in your own way, spend the day as usual, or skip rituals entirely. Make a backup plan in case the day becomes too difficult: leave early, pause, or ask someone to stay with you."),
                H("Leave room to recover"),
                P("Think about what would help afterward: an easy meal, sleep, an unplanned evening, or talking with someone close. Do not compare your feelings with someone else’s or force yourself to mark the date. If distress keeps disrupting daily life, discuss support with a professional; if your safety is at immediate risk, seek urgent help.")
            ]),
        new(
            ArticleIds.PaceRecovery,
            "Recover at your own pace",
            "Do not turn self-care into a marathon",
            "TipsAndUpdates",
            2,
            [
                H("Rest is not another plan to complete"),
                P("When life feels hard, self-care advice can become a long list of obligations. If your energy is low, even a useful practice may feel like another demand. Recovery does not have to be quick or look the same every day. You can choose one small support, or choose not to add anything today."),
                H("Choose a manageable minimum"),
                P("Ask what feels possible: drink some water, eat, put your phone aside briefly, open a window, or message someone you trust. Choose an action that fits your actual circumstances. You do not need a timer or a quota if that adds pressure; limits are useful only when they help you stop."),
                H("Notice the effect without grading yourself"),
                P("Afterward, notice what changed: a little easier, about the same, or harder? This is not a score for your discipline. If a practice does not suit you, stop or choose a different kind of support. Sometimes the useful discovery is that you need quiet, food, sleep, practical help, or another person nearby."),
                H("Ask for help before you are depleted"),
                P("If daily tasks remain difficult for a while, you do not have to wait until you can manage everything alone. Tell someone close what has become hard, or discuss how you are feeling with a professional. Asking for help is a practical step, like resting; you do not first have to prove you tried everything."),
            ]),
        MiniArticle(ArticleIds.SafetyFirst, "Safety matters more than an exercise", "Self-help does not require staying in danger", "First ask whether there is an immediate threat and what would make you safer right now. If you can do so safely, move toward a staffed public place, a trusted neighbor, or another place with people, then contact someone who can help. If leaving could increase the danger, do not force yourself to go; seek help by phone or ask someone nearby to contact emergency services. Say plainly what is happening, where you are, and what you need. Breathing and grounding do not replace protection, medical care, or emergency services. You can stop any exercise that distracts you from danger or makes it harder to act. Your belongings and completing a practice can wait."),
        new(
            ArticleIds.ChooseTrustedPerson,
            "Choose someone you can ask for support",
            "Ask for specific help that feels manageable",
            "TipsAndUpdates",
            2,
            [
                P("It can be hard to talk about what is happening, especially when you are unsure what help you need. Start with the next hour. Would it help to be heard, to have someone with you or to get help finding a professional? You can share just what the person needs to understand your request."),
                H("Recall how the person has responded before"),
                P("Who let you finish, accepted it when you declined a question and treated personal matters with care? That person may be a good choice, even if you rarely speak. If you need someone in person, think about who is nearby and can get to you now. One friend may listen well over the phone, while someone else can help you get where you need to go."),
                H("Keep the first contact short"),
                P("For example: “I’m having a hard evening. Could you talk for ten minutes today? I’d like to get this off my chest before we talk about advice.” If speaking is hard, send a message without details or suggest meeting somewhere you feel comfortable talking. If they rush you or ask for details you are not ready to share, you can repeat your request or end the conversation."),
                H("Decide who you could contact next"),
                P("If the person is unavailable or the support did not suit you, try someone else, a local professional or a support service. You can pick two contacts ahead of time for different situations. If there is immediate danger, contact local emergency services right away without waiting for a reply.")
            ]),
        new(
            ArticleIds.AfterStressRecovery,
            "After a stressful event",
            "Give yourself time to return to ordinary tasks",
            "TipsAndUpdates",
            2,
            [
                P("After a stressful event, attention and energy may be limited. You do not have to analyse everything immediately or return to your usual pace at once. First check what you need for the next hour and which task truly cannot wait."),
                H("Start with one simple support"),
                P("Choose something available: drink water, eat, change clothes, spend a little time in quiet, or message someone close. If the task list feels heavy, move one non-urgent item to a specific later time. Do not require yourself to feel better after each step."),
                H("Look at the next hour"),
                P("Imagine coming home after a difficult conversation at work. Parts of it are still running through your head, and you had several things planned for the evening. Ask what really needs doing today, what can wait and what someone else could take on. For example, confirm tomorrow’s shift in one message and postpone a shopping trip if you do not need anything before morning."),
                P("Leave some time without fresh demands. You could change clothes and have dinner, or ask someone close to take care of one task. If you keep returning to the conversation, note one question for tomorrow and set the note aside. If something genuinely needs earlier action, such as reporting an issue by an agreed evening deadline, do that one thing separately and decide what to do afterwards."),
                H("Consider whether more support would help"),
                P("If the effects continue to disrupt sleep, work, study, or daily life, talk with a professional or clinician. Do not automatically attribute new or severe physical symptoms to stress. You can ask for help before things become unbearable.")
            ]),
        MiniArticle(ArticleIds.FlashbackGrounding, "When the past feels close again", "Orient to the present and keep your choices", "First check whether something is unsafe around you now. If there is a current threat, focus on reaching safety and getting help rather than doing an exercise. If you are physically safe and it feels helpful, gently name your location and today's date, or look for one familiar object and describe its color or shape. You could also ask a trusted person to remind you where you are and stay nearby. You do not need to close your eyes, change your breathing, touch anything, or explain what happened. Stop if orienting makes things more intense; choose a different, neutral point of attention or contact someone you trust. If these experiences recur or disrupt daily life, consider discussing them with a qualified professional at your pace."),
        new(
            ArticleIds.RecoveryNotLinear,
            "Recovery is not a straight line",
            "A difficult day does not erase your progress",
            "TipsAndUpdates",
            2,
            [
                P("Strong feelings can return after a calmer period because of fatigue, a reminder, or new circumstances. That does not prove your efforts have disappeared or that you are back at the beginning. Instead of judging yourself as a whole, look at what is happening today and what might help you through this stretch."),
                H("Make the next step manageable"),
                P("Ask what you could simplify, postpone, or do with someone else today. Choose one basic need and one manageable task. Use something that helped before only if it still fits; you are allowed to choose another approach."),
                H("Look at what has changed over several days"),
                P("Suppose it has become easier to finish work in the evenings. After a week of urgent tasks, it is hard to switch off again, and you think, “I’m back where I started.” Look at specific days. Is this one hard evening, or have you been sleeping badly and struggling with morning tasks for several days? You may need a break either way. If the difficulty keeps returning or is getting worse, consider adjusting your workload and getting support."),
                P("Choose something that helped before and is still available. If you and a colleague used to agree which tasks could wait until morning, try discussing priorities again. If the old approach no longer fits, change one part of the plan. To talk with a professional, you can note when things got harder, what changed in everyday life and what support has helped so far."),
                H("Reach out again if needed"),
                P("If the strain is growing, disrupting daily life, or becoming difficult to manage alone, contact someone you trust or a professional. Reaching out again is part of caring for yourself, not proof that progress is gone. If you are in immediate danger, seek urgent help.")
            ]),

        new(
            ArticleIds.BreathIsOptional,
            "Breathing practice is optional",
            "Do not force yourself to change your breathing",
            "TipsAndUpdates",
            2,
            [
                H("You do not have to focus on breath"),
                P("Breathing exercises do not suit everyone and are not needed for every difficult moment. Paying attention to each breath can increase tension or uncomfortable sensations for some people. You can skip this practice, let your breathing remain natural, and choose another anchor. That does not mean you are doing anything wrong."),
                H("If you choose to try"),
                P("Get comfortable and simply notice your ordinary breathing for a few seconds, without counting, holding, or trying to breathe more deeply. You might notice fabric moving on your chest only if that feels comfortable. A brief try is enough; there is no required rhythm or duration."),
                H("Stop if it feels uncomfortable"),
                P("If you feel dizzy, more anxious, short of breath, or uncomfortable focusing on breathing, stop the exercise and return to your usual breathing. Shift to an outside cue, such as a color or object. Do not try to “correct” the feeling with deeper breaths or breath-holding."),
                H("When medical assessment matters"),
                P("This practice cannot identify the cause of breathlessness or replace care. New, significant, or quickly worsening shortness of breath needs medical assessment; for sudden severe worsening or immediate danger, contact local emergency services. If a clinician has recommended a breathing technique for a medical reason, follow their individual instructions."),
            ]),
        new(
            ArticleIds.GroundingCanChange,
            "When grounding does not help",
            "Switch methods or stop",
            "TipsAndUpdates",
            2,
            [
                H("No effect is not your fault"),
                P("A grounding exercise may not suit you right now. It is not required to change your mood quickly, and not feeling relief does not mean you did it wrong. Focusing on sensations, breathing, or memories can sometimes increase anxiety. If that happens, pay attention to your response instead of pushing on."),
                H("Pause and choose again"),
                P("Stop if you feel worse, dizzy, detached, or simply want to stop. Open your eyes if they were closed and look at a neutral object, but only if that feels comfortable. You do not need to take deep breaths, count sensations, or repeat steps until you get a “right” result."),
                H("Try a lower-effort option"),
                P("If you want to continue, choose a simpler outside cue: read a sign, name one color, or notice where the door is. You can also set exercises aside and do an ordinary, steady activity. Avoid trying several techniques in a row if that adds pressure."),
                H("When another person may help"),
                P("If it is hard to stay safe on your own, contact someone you trust and say what would help: company, support with a practical task, or help reaching a professional. If there is immediate danger, contact local emergency services. You can decline an exercise and still deserve support."),
            ]),
        new(
            ArticleIds.MovementAnchor,
            "Use movement as an anchor",
            "A small movement can restore a sense of choice",
            "TipsAndUpdates",
            2,
            [
                H("Movement is only one option"),
                P("A small movement can be an anchor if it feels comfortable in your body right now. It does not have to improve your mood or look like exercise. You can choose a very small action, watch movement around you, or use a still object instead; these options are equally valid."),
                H("Choose a stable position"),
                P("First make sure you are sitting or standing safely, with no risk of losing your balance. If comfortable, slowly open and close your fingers, gently turn your wrists, or notice the support under your feet. One movement within a comfortable range is enough; you do not need to stretch, stand up, or repeat a set number."),
                H("Pay attention to your response"),
                P("Notice what happens as you move. If it feels neutral or pleasant, you can continue for a few seconds. Stop if you feel pain, dizziness, weakness, or more anxious. Do not push through a symptom for the sake of a practice; you can switch to a visual anchor or ask for help."),
                H("Finish without judging the result"),
                P("When you are ready, simply stop moving and choose what comes next: sit for a while, return to an ordinary activity, or contact someone. There is no need to compare your movement with how you used to move. If new or significant physical symptoms make movement difficult, discuss them with a healthcare professional."),
            ]),
        new(
            ArticleIds.SensesAnchor,
            "An anchor through the senses",
            "Choose one neutral signal around you",
            "TipsAndUpdates",
            2,
            [
                H("One signal is enough"),
                P("When the environment feels full of input, you can choose just one neutral signal instead of following a long checklist. For example, notice one color, an object’s shape, a steady sound, or the temperature of the air. You do not need to find five things, close your eyes, or use every sense."),
                H("Choose what feels manageable"),
                P("An anchor should feel neutral enough for you. Bright light, noise, smells, and touch can distract or irritate. If a signal feels unpleasant, do not make yourself stay with it. You can move to a quieter spot, look at a familiar object, or skip this practice altogether."),
                H("Adapt for access and comfort"),
                P("If looking around is difficult, you might name a familiar object from memory or notice one quiet sound. If sounds are distracting, choose a shape or color. With vision, hearing, or mobility limitations, use any cue that is accessible; you do not have to rely on sight, sound, or touch specifically."),
                H("Check whether it suits you now"),
                P("Stay with the chosen cue for a few seconds, then ask whether things feel more comfortable, unchanged, or harder. You do not need to reach a particular state. If discomfort increases, switch or stop. Choosing a different cue is not a mistake; it is a way to respect your limits."),
            ]),
        MiniArticle(ArticleIds.EarlyStressSigns, "Notice early signs of overload", "Noticing early gives you more options", "Choose one sign you have noticed more than once, such as tension, irritability, or difficulty concentrating. For a few days, briefly note what was happening beforehand, what the sign felt like, and what helped even a little. Look for patterns without assuming there is one cause; sleep, health, workload, and events around you can all matter. Then choose a response that is actually available: take a pause, clarify what is expected, reduce or postpone one task, or ask someone for specific help. You do not need to track everything or keep notes if that becomes another burden. These observations can help you plan a conversation or adjustment; they are not a diagnosis or a measure of how well you are coping."),
        MiniArticle(ArticleIds.RelaxWithoutForce, "Relax without effort", "You do not have to become completely calm", "Choose one small adjustment that feels available: support your back, loosen your grip, lower the volume, or move to a more comfortable position. Keep your breathing as it is; there is no need to take deep breaths or make yourself calm. Pause for a few moments and notice whether anything feels slightly easier, unchanged, or worse. Any of those answers is useful information, not a score. If attention to your body increases discomfort, stop and look toward a neutral object or choose a practical action instead. Relaxation is optional, and it may not be what you need right now. If tension is persistent or comes with concerning physical symptoms, consider discussing it with a healthcare professional."),
        MiniArticle(ArticleIds.BasicCareWithoutRules, "Basic care without strict rules", "Choose what you need right now", "Pause and ask what would help most in the next hour: food, water, warmth, rest, medication as prescribed, practical help, or company. Choose only what fits your situation; these are options, not a checklist. Make the step small and specific, such as getting a drink within reach or sending one message: “Could you bring me something to eat?” If the step is not possible, identify the barrier without blaming yourself and consider another route or asking someone to help. Notice afterward whether anything changed, even slightly. You do not have to feel better for the step to count. Basic care cannot solve every problem or replace medical care, but a manageable action may make the next moment easier."),
        new(
            ArticleIds.NewSymptomsCare,
            "New or unusual symptoms",
            "Do not diagnose yourself from an article",
            "TipsAndUpdates",
            2,
            [
                H("Consider urgency first"),
                P("A new physical symptom can have many causes, and an article cannot reliably identify yours. If it is severe, worsening quickly, or feels dangerous, do not delay medical care to try an exercise or search online for an explanation. For immediate danger or sudden serious worsening, contact local emergency services."),
                H("Write down observations if it is safe to do so"),
                P("A brief note may help when speaking with a clinician: when it began, what changed, how often it happens, and what else you noticed. Mention medicines and recent changes if relevant. You do not need to diagnose yourself or keep detailed records if that takes too much energy."),
                H("Describe the effect on daily life"),
                P("Notice whether the symptom affects sleep, movement, eating, work, or usual activities. Tell the clinician what worries you most and what you are concerned it might mean. You can prepare questions or ask someone you trust to come with you if that would help."),
                H("Self-help does not replace medical assessment"),
                P("A calming activity may support you while you arrange care if it feels comfortable, but it cannot identify the cause of a symptom. For sudden worsening, severe pain, difficulty breathing, loss of consciousness, or another urgent warning sign, seek urgent help according to local guidance. If you are unsure how urgent it is, contact a medical service and describe what is happening."),
            ]),
        new(
            ArticleIds.FindTherapist,
            "Choosing a professional for a first meeting",
            "Look for a clear and safe way of working",
            "TipsAndUpdates",
            2,
            [
                P("Starting a search can be difficult: profiles may sound alike, and you cannot know in advance whether trust will develop. You do not have to find the perfect person on the first try. Begin with practical checks: relevant training and authorization, experience with your concern, session format, cost, and availability. If your question involves physical health or medication, ask which medical professional can assess it."),
                H("Ask practical questions"),
                P("Before booking or at the first meeting, ask how the work is usually structured, how goals are discussed, and how you can say that the format is not helping. Clarify payment and cancellation policies, contact between sessions, and how confidentiality works, including its limits. You do not need to share personal details by phone just to understand the arrangements."),
                H("Notice how the collaboration feels over time"),
                P("After the meeting, consider whether the process was clear, you could ask questions, and your boundaries were respected. Feeling awkward at a first conversation does not by itself mean the professional is a poor fit; clarity and safety matter too. If the fit does not improve, you can discuss it or look elsewhere. If you are in immediate danger, do not wait for a routine appointment; seek urgent help.")
            ]),
        new(
            ArticleIds.FirstAppointment,
            "A first appointment can start with one example",
            "You do not need to tell the whole story perfectly",
            "TipsAndUpdates",
            2,
            [
                P("Before a first meeting, it is easy to try to prepare a complete history and find exactly the right words. You do not have to. If useful, write down one recent situation that shows what is troubling you and what you would like to change. You can bring the note, read it, or ask the professional to guide you with one question at a time."),
                H("Bring the questions that matter to you"),
                P("You might ask how sessions work, what is confidential and when information may be shared, how goals are set, and what to do if you feel worse between appointments. You can also ask about cost, session length, and cancellations. You do not need to cover everything at once; start with what matters most."),
                H("Keep the option to pause"),
                P("You can say that you are not ready to discuss a topic, ask what a question means, or take a break. A first meeting is a chance to learn about the format, not a test of how well you tell your story. Afterward, consider whether it felt sufficiently safe and clear. You can decide later whether to continue.")
            ]),
        new(
            ArticleIds.DescribeSymptoms,
            "Describe what is happening through real examples",
            "When it began, how it repeats, and how life is affected",
            "TipsAndUpdates",
            2,
            [
                P("You do not need specialist terms or a ready explanation to talk about a difficult experience. Start with one recent example: what was happening, what you noticed, and what became harder to do. It is okay to say “I am not sure” or “I cannot describe it more clearly yet.” The aim is to understand together, not to guess a diagnosis in advance."),
                H("Gather a few useful details"),
                P("If you remember, note when it began, how often it happens, how long it lasts, and what circumstances change it. Describe effects on sleep, study, work, relationships, or caring for yourself. You can add what you have tried and what helped a little or made things worse. You do not need to keep a detailed diary if that feels tiring."),
                H("Prepare questions and relevant information"),
                P("You can write down medication, health changes, or other details that may be related; ask the professional what is useful if you are unsure. Do not change treatment based on an article or questionnaire. New or severe physical symptoms need medical assessment; if there is immediate danger, use urgent support.")
            ]),
        new(
            ArticleIds.SelfHelpLimits,
            "When self-help is not enough",
            "Professional support is a valid next step",
            "TipsAndUpdates",
            2,
            [
                H("Notice when the difficulty is lasting"),
                P("Self-help can support everyday challenges, but it does not have to solve everything. Professional support may be useful if your situation keeps disrupting sleep, work, study, relationships, or self-care; if things are getting worse; or if you are giving up important activities more often. You do not need to wait until it feels unbearable."),
                H("You do not need a diagnosis to reach out"),
                P("It is enough to describe what has changed and how long it has been going on. Depending on what is available to you, you might start with a primary care clinician, psychologist, or another qualified professional. If you are unsure where to begin, ask a healthcare service to suggest a first step."),
                H("Prepare a short summary"),
                P("Before the conversation, note a few points: what concerns you most, when it began, how it affects daily life, and what you have tried. Add questions about possible support. You do not have to explain everything at once; you can ask for unfamiliar terms to be explained and agree on one next step."),
                H("Asking is already an action"),
                P("You do not need to prove that you tried hard enough on your own. If booking an appointment or starting the conversation feels difficult, ask someone close to help find a contact or stay with you. If you or someone else is in immediate danger, contact local emergency services."),
            ]),

        new(
            ArticleIds.ScreeningNotDiagnosis,
            "A questionnaire is not a diagnosis",
            "A result can start a conversation, not label you",
            "TipsAndUpdates",
            2,
            [
                H("What a result can tell you"),
                P("A questionnaire collects answers about experiences during a defined period and in response to particular questions. A score may suggest topics to discuss, but it cannot explain the cause of how you feel by itself. Recent events, health, sleep, and how a question is understood can all affect answers."),
                H("What a score cannot establish"),
                P("A result neither confirms nor rules out a diagnosis, and it does not replace a conversation with a professional. A threshold or color band belongs to that tool; it is not a final judgment about you. A high score does not define what is “wrong” with you, and a low one does not invalidate difficulties affecting your life."),
                H("Use it as a note for a conversation"),
                P("If the result concerns you, save it with the date and consider what was happening during that period. You can note which questions stood out and what you would like to ask a professional. You do not need to repeat the questionnaire many times to get a number you want."),
                H("Do not change care based on one score"),
                P("Do not start, stop, or change treatment based only on an in-app score. Discuss questions with a qualified professional who can consider the answers in context. If your condition has suddenly worsened or you are in immediate danger, do not wait to retake a questionnaire; seek urgent help."),
            ]),
        MiniArticle(ArticleIds.SupportPlan, "Make a short support plan", "Write down signs, steps, and contacts", "Write the plan when you have some space to think. Note a few early signs that things are getting harder, what has helped before, and one small step you could take in the next hour. Add a trusted person and a specific way to reach them, plus relevant professional contacts and local emergency services. Check that the details are current and keep the plan somewhere easy to find. If you choose, share it with someone you trust and agree on what kind of help would be useful. A plan is a reminder for difficult moments, not a test you have to follow perfectly, and it can change as your needs change."),
        MiniArticle(ArticleIds.CrisisSteps, "If you are not safe right now", "Connect with real-time help", "If you are in immediate danger, pause here and try to reach a safer place. Contact local emergency services or ask a specific person to call for you. You can say: “I am not safe alone. I am at … Please call emergency services and stay with me.” If speaking is difficult, show this message to someone nearby or ask them to speak for you. Share your location if possible and avoid moving closer to the source of danger. If there is no immediate threat but you fear things may worsen, contact someone you trust or a medical professional today. You do not have to handle this alone."),
        MiniArticle(ArticleIds.MedicationWithClinician, "Medication questions belong with a professional", "Do not change a prescription on your own", "Before contacting the prescriber or a pharmacist, note the medicine name, strength, how you take it, when the concern began, and what you noticed. Include other medicines or supplements if relevant, and write down the question you most need answered. Ask what to do next, what effects to watch for, and when to seek urgent care. Do not start, stop, change a dose, or double a missed dose based on an article or app; instructions depend on the specific medicine and your health. For a severe or rapidly worsening reaction, contact a medical service; if life may be at risk, call local emergency services. Bring your medicine list or packaging to the conversation."),
        new(
            ArticleIds.DeadlineConversation,
            "If you may miss a deadline, say so early",
            "Share the facts, a realistic estimate, and options",
            "TipsAndUpdates",
            2,
            [
                P("When a deadline is at risk, worry can make you stay silent or promise more than you can deliver. Share the risk as soon as you can see it, even if you cannot yet name a firm new date; an early update gives people time to adjust the plan. Before you contact them, check what is complete, what remains, which people or materials the work depends on, and how the delay affects others. Separate known facts from guesses. If the deadline has already passed, say so plainly and own your part without putting yourself down or writing a long defense."),
                H("Offer workable options"),
                P("Briefly state what is done, what remains, your realistic estimate, and possible options. For example: “Sections 1 and 2 are ready; section 3 still needs review. I expect to need two more working days. I can send the finished part today or the complete version on Thursday. Which would work better?” Offer only options you can actually deliver and agree on with the people involved. If you cannot estimate reliably yet, say so and name the soonest time you can provide a clearer update."),
                H("Confirm the agreement"),
                P("Confirm the chosen option, what the deliverable includes, who needs to know, and when you will check in again. If the date depends on another person’s response or a delivery, agree on an interim update instead of treating that dependency as certain. If a new risk appears, share it promptly with a revised plan rather than waiting until the second date is missed. Do not make up the time by giving up sleep or other essential needs. If this keeps happening, review task size, available resources, and priorities separately; that helps improve the process without turning it into self-blame.")
            ]),
        new(
            ArticleIds.DifficultMessageReply,
            "Pause before replying to a difficult message",
            "Decide what you want your response to accomplish",
            "TipsAndUpdates",
            2,
            [
                P("A sharp or ambiguous message can create an urge to reply immediately. If there is no urgent practical reason, give yourself time. Separate the exact words from your guess about the sender’s intent: a message may sound cold, but text alone may not explain why. Wait until you know what you want the reply to do."),
                H("Choose a purpose and a format"),
                P("Your purpose might be to clarify a fact, state a boundary, share a decision, or postpone the conversation. Draft a reply and remove anything that only escalates the exchange. For example: “I saw your message. I’ll answer the question tomorrow,” or “I can discuss this without insults.” For a complicated topic, a call or in-person conversation may work better than texting, if it is safe."),
                H("Protect yourself and keep useful records"),
                P("If the message includes threats, harassment, or coercion, you do not have to reply or continue contact. Save information you may need, use blocking or reporting tools, and seek support. If there is an immediate threat, move somewhere safer and contact emergency services or someone you trust.")
            ]),
        new(
            ArticleIds.CancelPlans,
            "Cancel plans clearly and with care",
            "Let the other person know early; share only what you want",
            "TipsAndUpdates",
            2,
            [
                P("Plans sometimes need to change because of health, circumstances, or limited energy. Let the other person know as soon as you can, especially if they are already counting on the meeting. Say clearly which plan you are cancelling and when; a vague “I might not make it” leaves them uncertain. For example: “I’m sorry for the late notice, but I can’t make it tonight.” You can keep the reason private; a clear, brief message does not need a long explanation."),
                H("Suggest another plan if you mean it"),
                P("Suggest a new date if you genuinely want to meet and can plan for it. If you are not sure yet, say so plainly: “I’d like to see you, but I can’t promise a day right now. I’ll check my schedule and message you tomorrow.” Acknowledge a specific inconvenience, such as the other person setting aside the evening or buying tickets. If you share costs or a booking, discuss a practical way to handle it. Do not promise a new date or compensation just from guilt; the other person is allowed to feel disappointed or decline to reschedule."),
                H("Put safety and wellbeing first"),
                P("If you are cancelling because a situation feels unsafe, you do not have to go for someone else’s convenience or explain your decision in detail. Choose a way to communicate that does not increase risk; you can ask someone you trust to pass the message on. If you fear pressure or threats, do not meet alone and seek support. If cancellations keep happening and concern you, consider what gets in the way without blaming yourself: shorter plans, an easier location, or agreeing in advance that rescheduling is possible may help.")
            ]),
    ];
}
