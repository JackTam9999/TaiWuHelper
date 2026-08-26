using System.Text.Json;
using NSubstitute;
using TaiWu.Application.CompanionCandidates;
using TaiWu.Application.CompanionDevelopment;
using TaiWu.Domain.CompanionCandidates;
using TaiWu.Domain.CompanionDevelopment;
using TaiWuAPI.Contracts.CompanionDevelopment;
using Xunit;

namespace TaiWu.API.UnitTests.Controllers;

public sealed class CompanionDevelopmentGoldenVerticalTests
{
    [Fact]
    public void Golden_fixture_pins_the_complete_gap_only_vertical()
    {
        using var fixtureStream = typeof(CompanionDevelopmentGoldenVerticalTests)
            .Assembly.GetManifestResourceStream(
                "TaiWu.API.UnitTests.Fixtures.CompanionDevelopmentGolden.json");
        using var fixture = JsonDocument.Parse(
            Assert.IsAssignableFrom<Stream>(fixtureStream));
        var expected = fixture.RootElement.GetProperty("expected");
        var result = new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>())
            .ExecuteFromSnapshot(
                CompanionDevelopmentPlanningRequest.CurrentGapOnly(
                    new CandidateIdentity(9),
                    Martial(0),
                    50),
                SnapshotRead(Confirmed(40)),
                TestContext.Current.CancellationToken);
        var response = CompanionDevelopmentResponseMapper.Map(
            result,
            CompanionDevelopmentApiLanguage.English);
        var plan = Assert.IsType<CompanionDevelopmentPlan>(result.Plan);

        Assert.Equal(expected.GetProperty("status").GetString(),
            response.Status.ToString());
        Assert.Equal(expected.GetProperty("snapshotStatus").GetString(),
            response.Baseline!.SnapshotStatus.ToString());
        Assert.Equal(expected.GetProperty("candidateState").GetString(),
            response.Baseline.CandidateState.ToString());
        Assert.Equal(
            fixture.RootElement.GetProperty("input")
                .GetProperty("candidateReference").GetString(),
            response.Baseline.CharacterReference);
        Assert.Equal(
            fixture.RootElement.GetProperty("input")
                .GetProperty("objectiveIdentity").GetString(),
            response.Objective!.Identity);
        Assert.Equal(expected.GetProperty("targetKind").GetString(),
            Assert.Single(response.Objective.Targets).Kind.ToString());
        var gap = Assert.Single(response.Gaps);
        Assert.Equal(expected.GetProperty("gapState").GetString(),
            gap.GapState.ToString());
        Assert.Equal(expected.GetProperty("numericGap").GetInt32(),
            gap.NumericGap);
        Assert.Equal(expected.GetProperty("outcome").GetString(),
            response.Readiness!.Outcome.ToString());
        Assert.Equal(expected.GetProperty("hasVerifiedPlan").GetBoolean(),
            response.Readiness.HasVerifiedPlan);

        Assert.Equal(
            fixture.RootElement.GetProperty("input")
                .GetProperty("registryIdentity").GetString(),
            plan.Registry.Identity.Value);
        Assert.Equal(
            fixture.RootElement.GetProperty("input")
                .GetProperty("registryVersion").GetString(),
            plan.Registry.SemanticVersion);
        Assert.Equal(expected.GetProperty("registeredOpportunityCount").GetInt32(),
            plan.Registry.Opportunities.Length);
        Assert.Empty(expected.GetProperty("hardGateEvaluations").EnumerateArray());
        Assert.Equal(JsonValueKind.Null,
            expected.GetProperty("nextPhase").ValueKind);
        Assert.Empty(expected.GetProperty("conditionalPhases").EnumerateArray());
        Assert.Empty(expected.GetProperty("alternatives").EnumerateArray());
        Assert.Equal(JsonValueKind.Null,
            expected.GetProperty("refreshCheckpoint").ValueKind);
        Assert.Empty(response.Opportunities);
        Assert.Empty(response.Phases);
        Assert.Empty(response.Alternatives);
        Assert.Empty(response.Conflicts);
        Assert.Null(plan.OpportunityEnumeration?.Candidates.SingleOrDefault());
        Assert.DoesNotContain(response.Diagnostics,
            item => item.Message.Contains("optimal", StringComparison.OrdinalIgnoreCase));

        AssertCoverage(expected.GetProperty("coverage"), response);
        AssertWorkCounts(expected.GetProperty("workCounts"), response);
        AssertFingerprints(
            expected.GetProperty("fingerprints"),
            Assert.IsType<CompanionDevelopmentApiFingerprintsResponse>(
                response.Fingerprints));
    }

    private static void AssertCoverage(
        JsonElement expected,
        CompanionDevelopmentApiResponse response)
    {
        var actual = Assert.IsType<CompanionDevelopmentApiCoverageResponse>(
            response.Coverage);
        Assert.Equal(expected.GetProperty("examinedOpportunityCount").GetInt32(),
            actual.ExaminedOpportunityCount);
        Assert.Equal(expected.GetProperty("evaluatedOpportunityCount").GetInt32(),
            actual.EvaluatedOpportunityCount);
        Assert.Equal(expected.GetProperty("phaseCount").GetInt32(),
            actual.PhaseCount);
        Assert.Equal(expected.GetProperty("stepCount").GetInt32(),
            actual.StepCount);
        Assert.Equal(expected.GetProperty("exploredCombinationCount").GetInt32(),
            actual.ExploredCombinationCount);
        Assert.Equal(expected.GetProperty("retainedAlternativeCount").GetInt32(),
            actual.RetainedAlternativeCount);
        Assert.Equal(expected.GetProperty("terminator").GetString(),
            actual.Terminator.ToString());
        Assert.Empty(actual.ReachedBounds);
    }

    private static void AssertWorkCounts(
        JsonElement expected,
        CompanionDevelopmentApiResponse response)
    {
        var actual = response.WorkCounts;
        Assert.Equal(expected.GetProperty("snapshotReads").GetInt32(),
            actual.SnapshotReads);
        Assert.Equal(expected.GetProperty("snapshotReuses").GetInt32(),
            actual.SnapshotReuses);
        Assert.Equal(expected.GetProperty("objectiveResolutions").GetInt32(),
            actual.ObjectiveResolutions);
        Assert.Equal(expected.GetProperty("registryResolutions").GetInt32(),
            actual.RegistryResolutions);
        Assert.Equal(expected.GetProperty("baselineConstructions").GetInt32(),
            actual.BaselineConstructions);
        Assert.Equal(expected.GetProperty("gapEvaluations").GetInt32(),
            actual.GapEvaluations);
        Assert.Equal(expected.GetProperty("opportunityEvaluations").GetInt32(),
            actual.OpportunityEvaluations);
        Assert.Equal(expected.GetProperty("searches").GetInt32(),
            actual.Searches);
        Assert.Equal(expected.GetProperty("selections").GetInt32(),
            actual.Selections);
    }

    private static void AssertFingerprints(
        JsonElement expected,
        CompanionDevelopmentApiFingerprintsResponse actual)
    {
        Assert.Equal(expected.GetProperty("result").GetString(), actual.Result);
        Assert.Equal(expected.GetProperty("plan").GetString(), actual.Plan);
        Assert.Equal(expected.GetProperty("baseline").GetString(), actual.Baseline);
        Assert.Equal(expected.GetProperty("objective").GetString(), actual.Objective);
        Assert.Equal(expected.GetProperty("gapAnalysis").GetString(),
            actual.GapAnalysis);
        Assert.Equal(expected.GetProperty("registry").GetString(), actual.Registry);
        Assert.Equal(expected.GetProperty("coverage").GetString(), actual.Coverage);
        Assert.Null(actual.Comparison);
    }

    private const string Sha =
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    private static CompanionDevelopmentSnapshotReadResult SnapshotRead(
        CandidateProfileFact targetFact)
    {
        var versions = Versions();
        var profile = new CandidateProfile(
            new CandidateIdentity(9),
            CandidateUniverseState.Eligible,
            versions,
            [targetFact],
            []);
        var source = new CompanionCandidateSnapshot(
            DateTimeOffset.Parse("2026-08-25T10:00:00Z"),
            versions,
            [profile],
            omissions: [],
            warnings: [],
            diagnostics: [],
            displays: []);
        return new BuildCompanionDevelopmentSnapshot().Execute(
            CompanionCandidateSnapshotReadResult.Complete(source),
            new CompanionDevelopmentSnapshotRequest(profile.Identity),
            TestContext.Current.CancellationToken);
    }

    private static CandidateProfileSourceVersions Versions() => new(
        Sha,
        VerifiedCompanionDevelopmentObjectives.SupportedGameDataVersion,
        VerifiedCompanionDevelopmentObjectives.ProfileMappingVersion,
        VerifiedCompanionDevelopmentObjectives.DisciplineCatalogVersion,
        VerifiedCompanionDevelopmentObjectives.FingerprintSchemaVersion);

    private static CandidateDisciplineIdentity Martial(short type) => new(
        CandidateDisciplineDomain.Martial,
        type);

    private static CandidateProfileFieldIdentity Capability() => new(
        CandidateProfileField.BaseMartialQualification,
        Martial(0));

    private static CandidateProfileFact Confirmed(short value)
    {
        var provenance = new CandidateFactProvenance(
            CandidateEvidenceSourceKind.ConfiguredSave,
            "CONFIGURED_SAVE",
            "1",
            Sha);
        return CandidateProfileFact.Confirmed(
            Capability(),
            CandidateFactValue.Int16(value),
            provenance,
            [new CandidateEvidenceReference("CURRENT_FACT", provenance)]);
    }
}
