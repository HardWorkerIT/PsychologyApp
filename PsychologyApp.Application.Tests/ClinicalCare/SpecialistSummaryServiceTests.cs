using Moq;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.ClinicalCare;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Domain.ClinicalCare;
using Xunit;

namespace PsychologyApp.Application.Tests.ClinicalCare;

public sealed class SpecialistSummaryServiceTests
{
    private static SpecialistSummaryService Create(params TestResultDTO[] tests)
    {
        DateTime recent = DateTime.UtcNow.AddDays(-2);
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.GetMoodsAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MoodEntryDTO { MoodLevel = 2, RecordedAt = recent }, new MoodEntryDTO { MoodLevel = 4, RecordedAt = recent }]);
        progress.Setup(p => p.CountTechniqueCompletionsBetweenAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        progress.Setup(p => p.GetTestResultsBetweenAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(tests.Length == 0
                ? [new TestResultDTO { TestId = "phq9", Score = 14, Summary = "moderate", CompletedAt = recent }]
                : tests);

        Mock<IClinicalCareService> care = new();
        care.Setup(c => c.GetLatestRiskAssessmentAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RiskAssessmentDTO { RiskLevel = RiskLevel.Amber, AssessedAt = recent });
        care.Setup(c => c.GetSafetyPlanAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SafetyPlanDTO { WarningSigns = ["sign"], CopingStrategies = ["walk"] });

        Mock<IChatRepository> chats = new();
        chats.Setup(c => c.GetMemoryAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<string, string>());

        return new SpecialistSummaryService(progress.Object, care.Object, chats.Object);
    }

    // A placeholder that does not exist in one language's wording would crash the export the person needs for an appointment.
    [Fact]
    public async Task The_summary_is_built_in_every_language_with_its_numbers()
    {
        SpecialistSummaryService service = Create();
        List<string> summaries = [];
        foreach (string language in new[] { "ru", "en", "fr", "de", "es", "pt", "zh" })
        {
            string summary = await service.BuildSummaryAsync(language);

            Assert.Contains("phq9", summary);
            Assert.Contains("14", summary);
            Assert.Contains("moderate", summary);
            Assert.DoesNotContain("{", summary);
            summaries.Add(summary);
        }

        Assert.Equal(summaries.Count, summaries.Distinct().Count());
        Assert.Equal(await service.BuildSummaryAsync("en"), await service.BuildSummaryAsync("it"));
    }

    [Fact]
    public async Task The_export_excludes_unsuitable_scores_and_keeps_the_latest_completed_measurement()
    {
        DateTime recent = DateTime.UtcNow.AddDays(-1);
        SpecialistSummaryService service = Create(
            new() { TestId = "hads_a", Score = 13, Summary = "obsolete clinical label", CompletedAt = recent },
            new() { TestId = "pochebut", Score = 24, Summary = "obsolete key", CompletedAt = recent },
            new() { TestId = "pcptsd5", Score = 0, Summary = "skipped symptoms", CompletedAt = recent,
                DetailJson = """{"Questions":[{"QuestionNumber":0}]}""" },
            new() { TestId = "pcptsd5", Score = 3, Summary = "completed symptom screen", CompletedAt = recent.AddDays(-1) });

        string summary = await service.BuildSummaryAsync("en");

        Assert.DoesNotContain("obsolete", summary);
        Assert.DoesNotContain("skipped symptoms", summary);
        Assert.Contains("completed symptom screen", summary);
    }
}
