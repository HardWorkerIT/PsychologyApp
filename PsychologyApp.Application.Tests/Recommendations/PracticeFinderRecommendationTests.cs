using PsychologyApp.Application.Models.Practice;
using PsychologyApp.Application.Recommendations;
using PsychologyApp.Domain.Practice;
using Xunit;

namespace PsychologyApp.Application.Tests.Recommendations;

public sealed class PracticeFinderRecommendationTests
{
    [Fact]
    public void ConnectionNeedOffersTheDedicatedConnectionPractice()
    {
        TechniqueListEntry[] entries =
        [
            Entry(TechniqueId.ConnectionStepPlan),
            Entry(TechniqueId.Grounding)
        ];

        IReadOnlyList<TechniqueListEntry> matches = PracticeFinderRecommendation.FindSuitablePractices(
            PracticeFinderNeed.Connection,
            entries);

        Assert.Equal([TechniqueId.ConnectionStepPlan], matches.Select(entry => entry.TechniqueId));
    }

    [Fact]
    public void NoBreathFocusNeedOffersExternalOrientationFirst()
    {
        TechniqueListEntry[] entries =
        [
            Entry(TechniqueId.ExternalOrientation),
            Entry(TechniqueId.BusyMind)
        ];

        IReadOnlyList<TechniqueListEntry> matches = PracticeFinderRecommendation.FindSuitablePractices(
            PracticeFinderNeed.NoBreathFocus,
            entries);

        Assert.Equal(TechniqueId.ExternalOrientation, matches[0].TechniqueId);
        Assert.Contains(matches, entry => entry.TechniqueId == TechniqueId.BusyMind);
    }

    [Fact]
    public void Past_results_only_reorder_allowed_practices_after_two_valid_pairs()
    {
        TechniqueListEntry[] catalog = [Entry(TechniqueId.ExternalOrientation), Entry(TechniqueId.BusyMind), Entry(TechniqueId.Breathing)];
        PsychologyApp.Application.Models.PracticeIntensitySample sample = new()
        {
            ItemKey = nameof(TechniqueId.BusyMind), PreIntensity = 6, PostIntensity = 3
        };
        PsychologyApp.Application.Models.PracticeIntensitySample breathing = new()
        {
            ItemKey = nameof(TechniqueId.Breathing), PreIntensity = 10, PostIntensity = 0
        };
        var once = PracticeFinderRecommendation.FindSuitablePractices(PracticeFinderNeed.NoBreathFocus, catalog,
            [sample, new() { ItemKey = sample.ItemKey, PreIntensity = 11, PostIntensity = 0 }, breathing, breathing]);
        Assert.Equal(TechniqueId.ExternalOrientation, once[0].TechniqueId);
        var twice = PracticeFinderRecommendation.FindSuitablePractices(PracticeFinderNeed.NoBreathFocus, catalog,
            [sample, sample, breathing, breathing]);
        Assert.Equal([TechniqueId.BusyMind, TechniqueId.ExternalOrientation], twice.Select(entry => entry.TechniqueId));
    }

    [Fact]
    public void PersonalKitRequiresRepeatedPairedRatingsAndPositiveAverage()
    {
        var entries = new[] { Entry(TechniqueId.Grounding), Entry(TechniqueId.BusyMind), Entry(TechniqueId.Observer) };
        var matches = PracticeFinderRecommendation.PersonalKit(entries,
        [
            new() { ItemKey = "Grounding", PreIntensity = 6, PostIntensity = 3 },
            new() { ItemKey = "Grounding", PreIntensity = 6, PostIntensity = 5 },
            new() { ItemKey = "BusyMind", PreIntensity = 8, PostIntensity = 1 },
            new() { ItemKey = "BusyMind", PreIntensity = 7 },
            new() { ItemKey = "Observer", PreIntensity = 5, PostIntensity = 6 },
            new() { ItemKey = "Observer", PreIntensity = 6, PostIntensity = 5 }
        ]);
        Assert.Equal(TechniqueId.Grounding, Assert.Single(matches).TechniqueId);
    }

    private static TechniqueListEntry Entry(TechniqueId id) =>
        new(id, "1", string.Empty, id.ToString(), string.Empty, string.Empty, string.Empty, 3, string.Empty);
}
