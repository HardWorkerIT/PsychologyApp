using PsychologyApp.Domain.Practice;
using PsychologyApp.Domain.Tests;
using PsychologyApp.Application.Models.Tests;

namespace PsychologyApp.Application.Tests;

public static class TestScoreRecommendation
{
    public static TechniqueId? RecommendTechnique(string? analyzerId, int score) => analyzerId switch
    {
        BigFiveProfile.AnalyzerId => TechniqueId.SmallStep,
        Asrs6Screening.AnalyzerId => null,
        "heck_hess" or "haer" or "hads_a" or "hads_d" or TestIds.Pochebut => null,
        SelfReflectionProfile.Coping => TechniqueId.Grounding,
        SelfReflectionProfile.Boundaries => TechniqueId.FeedbackReview,
        SelfReflectionProfile.Values => TechniqueId.SmallStep,
        SelfReflectionProfile.Conflict => TechniqueId.CheckTheFacts,
        SelfReflectionProfile.Recovery => TechniqueId.Breathing,
        SelfReflectionProfile.Support => TechniqueId.ConnectionStepPlan,
        SelfReflectionProfile.Strengths => TechniqueId.SelfCompassion,
        SelfReflectionProfile.Focus => TechniqueId.ImplementationIntention,
        TestIds.IpipAttention or TestIds.IpipVariety or TestIds.IpipSelfEfficacy or TestIds.IpipAssertiveness => null,
        "beck" when score >= 10 => TechniqueId.ThoughtDefusion,
        "beck" => TechniqueId.ThoughtRecord,
        TestIds.PochebutKeyedAnalyzer when score >= 25 => TechniqueId.Grounding,
        TestIds.PochebutKeyedAnalyzer => TechniqueId.ThoughtDefusion,
        "gad7" when score >= 10 => TechniqueId.CheckTheFacts,
        "gad7" => TechniqueId.Breathing,
        "k10" when score >= 22 => TechniqueId.Grounding,
        "k10" when score >= 16 => TechniqueId.Breathing,
        "k10" => TechniqueId.ThoughtDefusion,
        "who5" when score <= 12 => TechniqueId.SmallStep,
        "who5" => TechniqueId.SmallStep,
        "phq9" when score >= 10 => TechniqueId.Grounding,
        "phq9" => TechniqueId.SmallStep,
        "isi" when score >= 22 => TechniqueId.Grounding,
        "isi" when score >= 15 => TechniqueId.Breathing,
        "isi" => TechniqueId.WorryTime,
        "ess" when score >= 16 => TechniqueId.Grounding,
        "ess" when score >= 11 => TechniqueId.Breathing,
        "ess" => TechniqueId.Grounding,
        "phq15" when score >= 15 => TechniqueId.Grounding,
        "phq15" when score >= 10 => TechniqueId.Breathing,
        "phq15" => TechniqueId.Grounding,
        "scoff" when score >= 2 => TechniqueId.SelfCompassion,
        "scoff" => TechniqueId.SelfCompassion,
        "swls" when score <= 20 => TechniqueId.SmallStep,
        "swls" => TechniqueId.SelfCompassion,
        "pss10" when score >= 27 => TechniqueId.Grounding,
        "pss10" when score >= 14 => TechniqueId.Breathing,
        "pss10" => TechniqueId.ProblemSolving,
        "phq2" when score >= 3 => TechniqueId.SmallStep,
        "phq2" => TechniqueId.ThoughtRecord,
        "gad2" when score >= 3 => TechniqueId.Breathing,
        "gad2" => TechniqueId.Grounding,
        TestIds.PcPtsd5 when score > 0 => TechniqueId.Grounding,
        TestIds.PcPtsd5 or TestIds.PcPtsd5NotAdministered => null,
        "pcl5" when score >= 33 => TechniqueId.Grounding,
        "pcl5" when score >= 21 => TechniqueId.Grounding,
        "pcl5" => TechniqueId.Grounding,
        "rses" when score <= 14 => TechniqueId.SelfCompassion,
        "rses" when score <= 25 => TechniqueId.SmallStep,
        "rses" => TechniqueId.SelfCompassion,
        _ => TechniqueId.Grounding
    };
}
