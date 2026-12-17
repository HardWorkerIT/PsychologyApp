using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Entities.Test;
using PsychologyApp.Presentation.Features.RunTests;

namespace PsychologyApp.Presentation.Pages.RunTests.Question;

public partial class QuestionViewModel
{
    private int _questionReloadVersion;

    private async Task ReloadQuestionsAsync()
    {
        if (_session is null || string.IsNullOrWhiteSpace(_session.TestId))
        {
            return;
        }

        int reloadVersion = Interlocked.Increment(ref _questionReloadVersion);
        string language = AppStrings.Language;
        TestDefinition? definition = await _testCatalogService.GetByIdAsync(_session.TestId);
        if (definition?.Questions is null)
        {
            return;
        }

        List<TestQuestion> reloaded = CloneQuestions(definition.Questions);

        await Dispatcher.RunAsync(() =>
        {
            if (reloadVersion != Volatile.Read(ref _questionReloadVersion) || language != AppStrings.Language)
            {
                return;
            }

            Dictionary<int, HashSet<int>> selectedAnswers = Questions.ToDictionary(
                question => question.Number,
                question => question.Answers
                    .Where(answer => answer.Selected)
                    .Select(answer => answer.Number)
                    .ToHashSet());
            foreach (TestQuestion question in reloaded)
            {
                if (selectedAnswers.TryGetValue(question.Number, out HashSet<int>? selected))
                {
                    foreach (Answer answer in question.Answers)
                    {
                        answer.Selected = selected.Contains(answer.Number);
                    }
                }
            }

            Questions.ReplaceRange(reloaded);
            _wizard.ClampIndex(Questions.Count);
            RefreshCurrentAnswers();
            NotifyWizardState();
        });
    }

    private static List<TestQuestion> CloneQuestions(IReadOnlyList<TestQuestion> source) =>
        source.Select(question => new TestQuestion
        {
            Number = question.Number,
            Context = question.Context,
            Answers = question.Answers
                .Select(answer => new Answer
                {
                    Number = answer.Number,
                    Ball = answer.Ball,
                    Text = answer.Text,
                    Selected = false
                })
                .ToList()
        }).ToList();
}
