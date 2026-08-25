using TaiWu.Domain.CompanionCandidates;
using TaiWu.Domain.CompanionDevelopment;
using Xunit;

namespace TaiWu.Domain.UnitTests.CompanionDevelopment;

public sealed class CompanionDevelopmentOpportunityRegistryTests
{
    [Fact]
    public void Current_registry_is_exact_source_empty_and_explicit()
    {
        var resolution = VerifiedCompanionDevelopmentOpportunityRegistry
            .ResolveCurrent(
                Versions(),
                TestContext.Current.CancellationToken);

        Assert.Equal(
            CompanionDevelopmentOpportunityRegistryResolutionState.Resolved,
            resolution.State);
        Assert.Empty(resolution.Limitations);
        var registry = Assert.IsType<CompanionDevelopmentOpportunityRegistry>(
            resolution.Registry);
        Assert.Equal(
            VerifiedCompanionDevelopmentOpportunityRegistry.Identity,
            registry.Identity.Value);
        Assert.Equal("1", registry.SemanticVersion);
        Assert.Empty(registry.Opportunities);
        Assert.Equal(0, registry.CandidateLimit);
        Assert.Contains(
            registry.Limitations,
            item => item.Kind
                == CompanionDevelopmentLimitationKind.OpportunityUnavailable);

        var enumeration = registry.EnumerateCandidates(
            Objective(),
            TestContext.Current.CancellationToken);

        Assert.Equal(
            CompanionDevelopmentOpportunityEnumerationState.CompleteEmpty,
            enumeration.State);
        Assert.Equal(0, enumeration.ExaminedCount);
        Assert.Equal(0, enumeration.CandidateLimit);
        Assert.Empty(enumeration.Candidates);
        Assert.Equal(
            CompanionDevelopmentOpportunityOmissionKind.NoAuthorizedOpportunity,
            Assert.Single(enumeration.Omissions).Kind);
        Assert.Equal(64, registry.Fingerprint.Length);
        Assert.Equal(64, enumeration.Fingerprint.Length);
    }

    [Fact]
    public void Every_unverified_production_kind_resolves_as_unsupported()
    {
        var registry = VerifiedCompanionDevelopmentOpportunityRegistry
            .ResolveCurrent(
                Versions(),
                TestContext.Current.CancellationToken)
            .Registry!;

        foreach (var kind in Enum.GetValues<CompanionDevelopmentOpportunityKind>())
        {
            var lookup = registry.Lookup(kind);

            Assert.Equal(
                CompanionDevelopmentOpportunityLookupState.Unsupported,
                lookup.State);
            Assert.Empty(lookup.Definitions);
            Assert.Contains(
                lookup.Limitations,
                item => item.Kind
                    == CompanionDevelopmentLimitationKind
                        .OpportunityUnsupported);
        }
    }

    [Fact]
    public void Registry_and_source_version_failures_are_typed()
    {
        var currentIdentity = new CompanionDevelopmentOpportunityRegistryIdentity(
            VerifiedCompanionDevelopmentOpportunityRegistry.Identity);
        var stale = VerifiedCompanionDevelopmentOpportunityRegistry.Resolve(
            currentIdentity,
            "0",
            Versions(),
            TestContext.Current.CancellationToken);
        var foreign = VerifiedCompanionDevelopmentOpportunityRegistry.Resolve(
            new CompanionDevelopmentOpportunityRegistryIdentity("FOREIGN_REGISTRY"),
            "1",
            Versions(),
            TestContext.Current.CancellationToken);
        var unsupportedSource =
            VerifiedCompanionDevelopmentOpportunityRegistry.Resolve(
                currentIdentity,
                "1",
                Versions(gameDataVersion: "UNSUPPORTED_VERSION"),
                TestContext.Current.CancellationToken);

        Assert.Equal(
            CompanionDevelopmentOpportunityRegistryResolutionState
                .RegistryVersionUnsupported,
            stale.State);
        Assert.Equal(stale.State, foreign.State);
        Assert.Equal(
            CompanionDevelopmentOpportunityRegistryResolutionState
                .SourceVersionUnsupported,
            unsupportedSource.State);
        Assert.Null(stale.Registry);
        Assert.Null(foreign.Registry);
        Assert.Null(unsupportedSource.Registry);
        Assert.All(
            new[] { stale, foreign, unsupportedSource },
            result => Assert.NotEmpty(result.Limitations));
    }

    [Fact]
    public void Immutable_snapshot_revision_participates_in_registry_identity()
    {
        var first = VerifiedCompanionDevelopmentOpportunityRegistry
            .ResolveCurrent(
                Versions(saveSha256: new string('A', 64)),
                TestContext.Current.CancellationToken);
        var second = VerifiedCompanionDevelopmentOpportunityRegistry
            .ResolveCurrent(
                Versions(saveSha256: new string('B', 64)),
                TestContext.Current.CancellationToken);

        Assert.NotEqual(first.Fingerprint, second.Fingerprint);
        Assert.NotEqual(
            first.Registry!.Fingerprint,
            second.Registry!.Fingerprint);
    }

    [Fact]
    public void Registry_resolution_and_enumeration_are_cancellable()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            VerifiedCompanionDevelopmentOpportunityRegistry.ResolveCurrent(
                Versions(),
                cancellation.Token));

        var registry = VerifiedCompanionDevelopmentOpportunityRegistry
            .ResolveCurrent(
                Versions(),
                TestContext.Current.CancellationToken)
            .Registry!;
        Assert.Throws<OperationCanceledException>(() =>
            registry.EnumerateCandidates(Objective(), cancellation.Token));
    }

    internal static CandidateProfileSourceVersions Versions(
        string? saveSha256 = null,
        string gameDataVersion = VerifiedCompanionDevelopmentObjectives
            .SupportedGameDataVersion) => new(
        saveSha256 ?? new string('A', 64),
        gameDataVersion,
        VerifiedCompanionDevelopmentObjectives.ProfileMappingVersion,
        VerifiedCompanionDevelopmentObjectives.DisciplineCatalogVersion,
        VerifiedCompanionDevelopmentObjectives.FingerprintSchemaVersion);

    internal static CompanionDevelopmentObjective Objective(
        CandidateProfileFieldIdentity? capability = null)
    {
        var evidence = CompanionDevelopmentObjectiveTests.Evidence();
        return CompanionDevelopmentObjectiveTests.Objective(
            "REGISTRY_TEST_OBJECTIVE",
            [CompanionCapabilityTarget.Minimum(
                capability ?? CompanionDevelopmentObjectiveTests.Capability(),
                50,
                [evidence])]);
    }
}
