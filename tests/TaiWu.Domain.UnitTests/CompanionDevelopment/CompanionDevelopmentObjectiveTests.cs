using System.Globalization;
using TaiWu.Domain.CompanionCandidates;
using TaiWu.Domain.CompanionDevelopment;
using Xunit;

namespace TaiWu.Domain.UnitTests.CompanionDevelopment;

public sealed class CompanionDevelopmentObjectiveTests
{
    [Fact]
    public void Verified_objective_is_versioned_explicit_and_gap_only()
    {
        var objective = VerifiedCompanionDevelopmentObjectives
            .CreateMartialBaseAptitudeTarget(Martial(3), 75);

        Assert.Equal(
            "MARTIAL_BASE_APTITUDE_TARGET",
            objective.Identity.Value);
        Assert.Equal("1", objective.SemanticVersion);
        var source = Assert.Single(objective.SupportedSources);
        Assert.Equal(
            VerifiedCompanionDevelopmentObjectives.SupportedGameDataVersion,
            source.GameDataVersion);
        var target = Assert.Single(objective.Targets);
        Assert.Equal(CompanionCapabilityTargetKind.Minimum, target.Kind);
        Assert.Equal((short?)75, target.MinimumValue);
        Assert.Equal(
            CandidateProfileField.BaseMartialQualification,
            target.Capability.Field);
        Assert.Equal(Martial(3), target.Capability.Discipline);
        Assert.Equal(3, objective.HardPrerequisites.Length);
        Assert.Empty(objective.Preferences);
        Assert.Contains(
            objective.Limitations,
            item => item.Kind
                == CompanionDevelopmentLimitationKind.ReachabilityUnknown);
        Assert.Contains(
            objective.Limitations,
            item => item.Kind
                == CompanionDevelopmentLimitationKind.OpportunityUnavailable);
        Assert.Equal(64, objective.Fingerprint.Length);
    }

    [Fact]
    public void Target_contract_distinguishes_every_semantic_shape()
    {
        var evidence = new[] { Evidence() };
        var capability = Capability();
        var exact = CompanionCapabilityTarget.Exact(capability, 40, evidence);
        var minimum = CompanionCapabilityTarget.Minimum(capability, 40, evidence);
        var range = CompanionCapabilityTarget.Range(capability, 30, 60, evidence);
        var categorical = CompanionCapabilityTarget.Categorical(
            capability,
            "CATEGORY_A",
            evidence);
        var unsupported = CompanionCapabilityTarget.Unsupported(
            capability,
            new CompanionDevelopmentLimitation(
                "TARGET_UNSUPPORTED",
                CompanionDevelopmentLimitationKind.NonComparableTarget),
            evidence);

        Assert.Equal((short?)40, exact.ExactValue);
        Assert.Equal((short?)40, minimum.MinimumValue);
        Assert.Equal((short?)30, range.MinimumValue);
        Assert.Equal((short?)60, range.MaximumValue);
        Assert.Equal("CATEGORY_A", categorical.CategoricalValue);
        Assert.NotNull(unsupported.Limitation);
        Assert.Equal(
            [
                CompanionCapabilityTargetKind.Exact,
                CompanionCapabilityTargetKind.Minimum,
                CompanionCapabilityTargetKind.Range,
                CompanionCapabilityTargetKind.Categorical,
                CompanionCapabilityTargetKind.Unsupported
            ],
            new[] { exact, minimum, range, categorical, unsupported }
                .Select(item => item.Kind));
    }

    [Fact]
    public void Objective_canonicalizes_all_semantic_collections()
    {
        var evidenceA = Evidence("EVIDENCE_A");
        var evidenceB = Evidence("EVIDENCE_B");
        var targetA = CompanionCapabilityTarget.Minimum(
            Capability(0),
            50,
            [evidenceA]);
        var targetB = CompanionCapabilityTarget.Minimum(
            Capability(1),
            60,
            [evidenceB]);
        var prerequisiteA = Prerequisite("PREREQUISITE_A", evidenceA);
        var prerequisiteB = Prerequisite("PREREQUISITE_B", evidenceB);
        var preferenceA = Preference("PREFERENCE_A", "SUBJECT_A", "VALUE_A", evidenceA);
        var preferenceB = Preference("PREFERENCE_B", "SUBJECT_B", "VALUE_B", evidenceB);
        var limitationA = Limitation("LIMITATION_A");
        var limitationB = Limitation("LIMITATION_B");
        var first = Objective(
            "OBJECTIVE",
            [targetB, targetA],
            [prerequisiteB, prerequisiteA],
            [preferenceB, preferenceA],
            [evidenceB, evidenceA],
            [limitationB, limitationA]);
        var second = Objective(
            "OBJECTIVE",
            [targetA, targetB],
            [prerequisiteA, prerequisiteB],
            [preferenceA, preferenceB],
            [evidenceA, evidenceB],
            [limitationA, limitationB]);

        Assert.Equal(first.Fingerprint, second.Fingerprint);
        Assert.Equal(
            first.Targets.Select(item => item.Capability),
            second.Targets.Select(item => item.Capability));
        Assert.Equal(
            ["PREREQUISITE_A", "PREREQUISITE_B"],
            first.HardPrerequisites.Select(item => item.Identity));
        Assert.Equal(
            ["PREFERENCE_A", "PREFERENCE_B"],
            first.Preferences.Select(item => item.Identity));
    }

    [Fact]
    public void Fingerprint_is_invariant_across_display_cultures()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-GB");
            var english = VerifiedCompanionDevelopmentObjectives
                .CreateMartialBaseAptitudeTarget(Martial(0), 1234)
                .Fingerprint;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("zh-Hant");
            var chinese = VerifiedCompanionDevelopmentObjectives
                .CreateMartialBaseAptitudeTarget(Martial(0), 1234)
                .Fingerprint;

            Assert.Equal(english, chinese);
            Assert.DoesNotContain(
                typeof(CompanionDevelopmentObjective).GetProperties(),
                property => property.Name.Contains("Label", StringComparison.Ordinal)
                    || property.Name.Contains("Language", StringComparison.Ordinal)
                    || property.Name.Contains("Display", StringComparison.Ordinal));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Invalid_objective_shapes_are_rejected()
    {
        var evidence = Evidence();
        var target = CompanionCapabilityTarget.Minimum(
            Capability(),
            50,
            [evidence]);
        var prerequisite = Prerequisite("PREREQUISITE", evidence);
        var limitation = Limitation("LIMITATION");

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            VerifiedCompanionDevelopmentObjectives
                .CreateMartialBaseAptitudeTarget(
                    new CandidateDisciplineIdentity(
                        CandidateDisciplineDomain.LifeSkill,
                        0),
                    50));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            VerifiedCompanionDevelopmentObjectives
                .CreateMartialBaseAptitudeTarget(Martial(14), 50));
        Assert.Throws<ArgumentException>(() =>
            CompanionCapabilityTarget.Range(Capability(), 60, 50, [evidence]));
        Assert.Throws<ArgumentException>(() =>
            CompanionCapabilityTarget.Minimum(Capability(), 50, []));
        Assert.Throws<ArgumentException>(() =>
            CompanionCapabilityTarget.Minimum(
                Capability(),
                50,
                [
                    evidence,
                    new CompanionDevelopmentEvidenceReference(
                        evidence.Identity,
                        CompanionDevelopmentEvidenceSourceKind.HelperRule,
                        "OTHER_SOURCE",
                        "2",
                        "OTHER_REVISION")
                ]));
        Assert.Throws<ArgumentException>(() => new CompanionDevelopmentObjective(
            new CompanionDevelopmentObjectiveIdentity("OBJECTIVE"),
            "1",
            [SupportedSource()],
            [target, target],
            [prerequisite],
            [],
            [evidence],
            [limitation]));
        Assert.Throws<ArgumentException>(() => new CompanionDevelopmentObjective(
            new CompanionDevelopmentObjectiveIdentity("OBJECTIVE"),
            "1",
            supportedSources: [],
            [target],
            [prerequisite],
            [],
            [evidence],
            [limitation]));
        Assert.Throws<ArgumentException>(() =>
            new CompanionDevelopmentObjectiveIdentity(@"C:\local\objective"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CompanionDevelopmentEvidenceReference(
                "EVIDENCE",
                (CompanionDevelopmentEvidenceSourceKind)99,
                "SOURCE",
                "1",
                "REVISION"));
    }

    internal static CompanionDevelopmentObjective Objective(
        string identity,
        IEnumerable<CompanionCapabilityTarget> targets,
        IEnumerable<CompanionDevelopmentHardPrerequisite>? prerequisites = null,
        IEnumerable<CompanionDevelopmentPreference>? preferences = null,
        IEnumerable<CompanionDevelopmentEvidenceReference>? evidence = null,
        IEnumerable<CompanionDevelopmentLimitation>? limitations = null)
    {
        var defaultEvidence = Evidence();
        return new CompanionDevelopmentObjective(
            new CompanionDevelopmentObjectiveIdentity(identity),
            "1",
            [SupportedSource()],
            targets,
            prerequisites ?? [Prerequisite("PREREQUISITE", defaultEvidence)],
            preferences ?? [],
            evidence ?? [defaultEvidence],
            limitations ?? [Limitation("LIMITATION")]);
    }

    internal static CompanionDevelopmentEvidenceReference Evidence(
        string identity = "E10_000_EVIDENCE") => new(
        identity,
        CompanionDevelopmentEvidenceSourceKind.EvidenceReport,
        "EPIC_10_EVIDENCE_GATE",
        "1",
        "2026_08_25");

    internal static CompanionDevelopmentSupportedSource SupportedSource(
        string gameDataVersion = VerifiedCompanionDevelopmentObjectives
            .SupportedGameDataVersion) => new(
        gameDataVersion,
        "3",
        "1",
        "3");

    internal static CandidateDisciplineIdentity Martial(short type) => new(
        CandidateDisciplineDomain.Martial,
        type);

    internal static CandidateProfileFieldIdentity Capability(short type = 0) =>
        new(
            CandidateProfileField.BaseMartialQualification,
            Martial(type));

    internal static CompanionDevelopmentHardPrerequisite Prerequisite(
        string identity,
        CompanionDevelopmentEvidenceReference evidence) => new(
        identity,
        CompanionDevelopmentHardPrerequisiteKind.SupportedSourceVersion,
        capability: null,
        [evidence],
        "SOURCE_REQUIRED");

    internal static CompanionDevelopmentPreference Preference(
        string identity,
        string subject,
        string value,
        CompanionDevelopmentEvidenceReference evidence,
        CompanionDevelopmentPreferenceKind kind =
            CompanionDevelopmentPreferenceKind.GapPriority) => new(
        identity,
        kind,
        priority: 1,
        subject,
        value,
        [evidence]);

    internal static CompanionDevelopmentLimitation Limitation(string identity) =>
        new(
            identity,
            CompanionDevelopmentLimitationKind.ReachabilityUnknown);
}
