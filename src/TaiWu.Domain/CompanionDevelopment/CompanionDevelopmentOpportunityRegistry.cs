using System.Collections.Immutable;
using System.Text;
using TaiWu.Domain.CompanionCandidates;

namespace TaiWu.Domain.CompanionDevelopment;

public sealed record CompanionDevelopmentOpportunityRegistryIdentity
{
    public CompanionDevelopmentOpportunityRegistryIdentity(string value)
    {
        Value = CompanionDevelopmentText.Token(value, nameof(value));
    }

    public string Value { get; }

    internal string StableKey => Value;
}

public enum CompanionDevelopmentOpportunityOmissionKind
{
    NoAuthorizedOpportunity = 0,
    ObjectiveCapabilityMismatch = 1,
    CandidateBoundReached = 2
}

public sealed record CompanionDevelopmentOpportunityOmission
{
    public CompanionDevelopmentOpportunityOmission(
        CompanionDevelopmentOpportunityOmissionKind kind,
        string subjectIdentity,
        CompanionDevelopmentLimitation limitation)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown opportunity-omission kind.");
        }

        Kind = kind;
        SubjectIdentity = CompanionDevelopmentText.Token(
            subjectIdentity,
            nameof(subjectIdentity));
        Limitation = limitation
            ?? throw new ArgumentNullException(nameof(limitation));
    }

    public CompanionDevelopmentOpportunityOmissionKind Kind { get; }

    public string SubjectIdentity { get; }

    public CompanionDevelopmentLimitation Limitation { get; }

    internal string StableKey => string.Join('|',
        CompanionDevelopmentText.EnumKey(Kind),
        SubjectIdentity,
        Limitation.StableKey);
}

public enum CompanionDevelopmentOpportunityEnumerationState
{
    Complete = 0,
    CompleteEmpty = 1,
    BoundReached = 2
}

public sealed class CompanionDevelopmentOpportunityEnumeration
{
    internal CompanionDevelopmentOpportunityEnumeration(
        CompanionDevelopmentOpportunityEnumerationState state,
        int examinedCount,
        int candidateLimit,
        IEnumerable<CompanionDevelopmentOpportunityDefinition> candidates,
        IEnumerable<CompanionDevelopmentOpportunityOmission> omissions,
        string registryFingerprint,
        string objectiveFingerprint)
    {
        if (!Enum.IsDefined(state))
        {
            throw new ArgumentOutOfRangeException(
                nameof(state),
                state,
                "Unknown opportunity-enumeration state.");
        }

        if (examinedCount < 0 || candidateLimit < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(examinedCount),
                "Opportunity enumeration counts cannot be negative.");
        }

        State = state;
        ExaminedCount = examinedCount;
        CandidateLimit = candidateLimit;
        Candidates = CompanionDevelopmentCollections.CopyUnique(
            candidates,
            item => item.StableKey,
            "enumerated opportunity",
            nameof(candidates),
            uniqueKey: item => item.Identity.Value);
        Omissions = CompanionDevelopmentCollections.CopyUnique(
            omissions,
            item => item.StableKey,
            "opportunity omission",
            nameof(omissions));
        if (Candidates.Length > candidateLimit)
        {
            throw new ArgumentException(
                "Enumerated opportunities cannot exceed the declared bound.",
                nameof(candidates));
        }

        if (state == CompanionDevelopmentOpportunityEnumerationState.CompleteEmpty
                && !Candidates.IsEmpty
            || state == CompanionDevelopmentOpportunityEnumerationState.Complete
                && Candidates.IsEmpty)
        {
            throw new ArgumentException(
                "Only a complete-empty enumeration has no candidates.",
                nameof(state));
        }

        if ((state == CompanionDevelopmentOpportunityEnumerationState.BoundReached)
            != Omissions.Any(item =>
                item.Kind == CompanionDevelopmentOpportunityOmissionKind
                    .CandidateBoundReached))
        {
            throw new ArgumentException(
                "A bound-reached enumeration must retain a bound omission.",
                nameof(omissions));
        }

        Fingerprint = CreateFingerprint(
            registryFingerprint,
            objectiveFingerprint);
    }

    public CompanionDevelopmentOpportunityEnumerationState State { get; }

    public int ExaminedCount { get; }

    public int CandidateLimit { get; }

    public ImmutableArray<CompanionDevelopmentOpportunityDefinition> Candidates
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentOpportunityOmission> Omissions
    {
        get;
    }

    public string Fingerprint { get; }

    private string CreateFingerprint(
        string registryFingerprint,
        string objectiveFingerprint)
    {
        var canonical = new StringBuilder()
            .Append("COMPANION_DEVELOPMENT_OPPORTUNITY_ENUMERATION|1\n")
            .Append(registryFingerprint)
            .Append('\n')
            .Append(objectiveFingerprint)
            .Append('\n')
            .Append(CompanionDevelopmentText.EnumKey(State))
            .Append('|')
            .Append(CompanionDevelopmentText.Number(ExaminedCount))
            .Append('|')
            .Append(CompanionDevelopmentText.Number(CandidateLimit))
            .Append('\n');
        foreach (var candidate in Candidates)
        {
            canonical
                .Append("CANDIDATE|")
                .Append(candidate.StableKey)
                .Append('\n');
        }

        foreach (var omission in Omissions)
        {
            canonical.Append("OMISSION|").Append(omission.StableKey).Append('\n');
        }

        return CompanionDevelopmentText.Fingerprint(canonical.ToString());
    }
}

public enum CompanionDevelopmentOpportunityLookupState
{
    DefinitionKnown = 0,
    Unsupported = 1
}

public sealed class CompanionDevelopmentOpportunityLookup
{
    internal CompanionDevelopmentOpportunityLookup(
        CompanionDevelopmentOpportunityKind kind,
        IEnumerable<CompanionDevelopmentOpportunityDefinition> definitions,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        IEnumerable<CompanionDevelopmentLimitation> limitations,
        string registryFingerprint)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown opportunity lookup kind.");
        }

        Kind = kind;
        Definitions = CompanionDevelopmentCollections.CopyUnique(
            definitions,
            item => item.StableKey,
            "opportunity lookup definition",
            nameof(definitions),
            uniqueKey: item => item.Identity.Value);
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "opportunity lookup evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitations = CompanionDevelopmentCollections.CopyUnique(
            limitations,
            item => item.StableKey,
            "opportunity lookup limitation",
            nameof(limitations),
            uniqueKey: item => item.Identity);
        State = Definitions.IsEmpty
            ? CompanionDevelopmentOpportunityLookupState.Unsupported
            : CompanionDevelopmentOpportunityLookupState.DefinitionKnown;
        if ((State == CompanionDevelopmentOpportunityLookupState.Unsupported)
            != !Limitations.IsEmpty)
        {
            throw new ArgumentException(
                "An unsupported opportunity lookup must retain its limitation.",
                nameof(limitations));
        }

        Fingerprint = CompanionDevelopmentText.Fingerprint(string.Join('\n',
            "COMPANION_DEVELOPMENT_OPPORTUNITY_LOOKUP|1",
            registryFingerprint,
            CompanionDevelopmentText.EnumKey(Kind),
            CompanionDevelopmentText.EnumKey(State),
            string.Join("||", Definitions.Select(item => item.StableKey)),
            string.Join("||", Evidence.Select(item => item.StableKey)),
            string.Join("||", Limitations.Select(item => item.StableKey))));
    }

    public CompanionDevelopmentOpportunityKind Kind { get; }

    public CompanionDevelopmentOpportunityLookupState State { get; }

    public ImmutableArray<CompanionDevelopmentOpportunityDefinition> Definitions
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentLimitation> Limitations { get; }

    public string Fingerprint { get; }
}

public sealed class CompanionDevelopmentOpportunityRegistry
{
    public const int AbsoluteCandidateLimit = 256;

    public CompanionDevelopmentOpportunityRegistry(
        CompanionDevelopmentOpportunityRegistryIdentity identity,
        string semanticVersion,
        CandidateProfileSourceVersions resolvedSourceVersions,
        IEnumerable<CompanionDevelopmentSupportedSource> supportedSources,
        IEnumerable<CompanionDevelopmentOpportunityDefinition> opportunities,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        IEnumerable<CompanionDevelopmentLimitation> limitations,
        int candidateLimit)
    {
        Identity = identity ?? throw new ArgumentNullException(nameof(identity));
        SemanticVersion = CompanionDevelopmentText.Token(
            semanticVersion,
            nameof(semanticVersion));
        ResolvedSourceVersions = resolvedSourceVersions
            ?? throw new ArgumentNullException(nameof(resolvedSourceVersions));
        SupportedSources = CompanionDevelopmentCollections.CopyUnique(
            supportedSources,
            item => item.StableKey,
            "opportunity-registry supported source",
            nameof(supportedSources),
            requireNonEmpty: true);
        if (!SupportedSources.Any(item => item.Supports(resolvedSourceVersions)))
        {
            throw new ArgumentException(
                "The opportunity registry must support its resolved snapshot versions.",
                nameof(resolvedSourceVersions));
        }

        Opportunities = CompanionDevelopmentCollections.CopyUnique(
            opportunities,
            item => item.StableKey,
            "registered opportunity",
            nameof(opportunities),
            uniqueKey: item => item.Identity.Value);
        if (Opportunities.Any(item => !item.Supports(resolvedSourceVersions)))
        {
            throw new ArgumentException(
                "Every registered opportunity must support the resolved snapshot versions.",
                nameof(opportunities));
        }

        if (Opportunities.GroupBy(item => item.AmbiguityKey, StringComparer.Ordinal)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Registered opportunities cannot be ambiguous for one kind and capability.",
                nameof(opportunities));
        }

        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "opportunity-registry evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitations = CompanionDevelopmentCollections.CopyUnique(
            limitations,
            item => item.StableKey,
            "opportunity-registry limitation",
            nameof(limitations),
            uniqueKey: item => item.Identity);
        if (candidateLimit is < 0 or > AbsoluteCandidateLimit)
        {
            throw new ArgumentOutOfRangeException(
                nameof(candidateLimit),
                candidateLimit,
                $"The opportunity candidate limit must be from 0 through {AbsoluteCandidateLimit}.");
        }

        CandidateLimit = candidateLimit;
        Fingerprint = CreateFingerprint();
    }

    public CompanionDevelopmentOpportunityRegistryIdentity Identity { get; }

    public string SemanticVersion { get; }

    public CandidateProfileSourceVersions ResolvedSourceVersions { get; }

    public ImmutableArray<CompanionDevelopmentSupportedSource> SupportedSources
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentOpportunityDefinition> Opportunities
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentLimitation> Limitations { get; }

    public int CandidateLimit { get; }

    public string Fingerprint { get; }

    public CompanionDevelopmentOpportunityLookup Lookup(
        CompanionDevelopmentOpportunityKind kind)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown opportunity lookup kind.");
        }

        var definitions = Opportunities.Where(item => item.Kind == kind);
        var limitations = definitions.Any()
            ? []
            : new[]
            {
                new CompanionDevelopmentLimitation(
                    "OPPORTUNITY_KIND_NOT_AUTHORIZED",
                    CompanionDevelopmentLimitationKind.OpportunityUnsupported)
            };
        return new CompanionDevelopmentOpportunityLookup(
            kind,
            definitions,
            Evidence,
            limitations,
            Fingerprint);
    }

    public CompanionDevelopmentOpportunityEnumeration EnumerateCandidates(
        CompanionDevelopmentObjective objective,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(objective);
        cancellationToken.ThrowIfCancellationRequested();
        var candidates = new List<CompanionDevelopmentOpportunityDefinition>();
        var omissions = new List<CompanionDevelopmentOpportunityOmission>();
        var examined = 0;
        var boundReached = false;
        foreach (var opportunity in Opportunities)
        {
            if (examined % 32 == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            examined++;
            if (objective.Targets.All(target =>
                    target.Capability != opportunity.Contribution.Capability))
            {
                omissions.Add(new CompanionDevelopmentOpportunityOmission(
                    CompanionDevelopmentOpportunityOmissionKind
                        .ObjectiveCapabilityMismatch,
                    opportunity.Identity.Value,
                    new CompanionDevelopmentLimitation(
                        "OPPORTUNITY_TARGET_NOT_REQUESTED",
                        CompanionDevelopmentLimitationKind
                            .OpportunityUnsupported)));
                continue;
            }

            if (candidates.Count >= CandidateLimit)
            {
                boundReached = true;
                omissions.Add(new CompanionDevelopmentOpportunityOmission(
                    CompanionDevelopmentOpportunityOmissionKind
                        .CandidateBoundReached,
                    opportunity.Identity.Value,
                    new CompanionDevelopmentLimitation(
                        "OPPORTUNITY_CANDIDATE_LIMIT_REACHED",
                        CompanionDevelopmentLimitationKind.CandidateBoundReached)));
                continue;
            }

            candidates.Add(opportunity);
        }

        if (Opportunities.IsEmpty)
        {
            omissions.Add(new CompanionDevelopmentOpportunityOmission(
                CompanionDevelopmentOpportunityOmissionKind.NoAuthorizedOpportunity,
                Identity.Value,
                new CompanionDevelopmentLimitation(
                    "NO_VERIFIED_DEVELOPMENT_OPPORTUNITY",
                    CompanionDevelopmentLimitationKind.OpportunityUnavailable)));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var state = boundReached
            ? CompanionDevelopmentOpportunityEnumerationState.BoundReached
            : candidates.Count == 0
                ? CompanionDevelopmentOpportunityEnumerationState.CompleteEmpty
                : CompanionDevelopmentOpportunityEnumerationState.Complete;
        return new CompanionDevelopmentOpportunityEnumeration(
            state,
            examined,
            CandidateLimit,
            candidates,
            omissions,
            Fingerprint,
            objective.Fingerprint);
    }

    private string CreateFingerprint()
    {
        var canonical = new StringBuilder()
            .Append("COMPANION_DEVELOPMENT_OPPORTUNITY_REGISTRY|1\n")
            .Append(Identity.StableKey)
            .Append('|')
            .Append(SemanticVersion)
            .Append('|')
            .Append(CompanionDevelopmentText.Number(CandidateLimit))
            .Append('\n')
            .Append(ResolvedSourceVersions.StableKey)
            .Append('\n');
        foreach (var source in SupportedSources)
        {
            canonical.Append("SOURCE|").Append(source.StableKey).Append('\n');
        }

        foreach (var opportunity in Opportunities)
        {
            canonical
                .Append("OPPORTUNITY|")
                .Append(opportunity.StableKey)
                .Append('\n');
        }

        foreach (var reference in Evidence)
        {
            canonical.Append("EVIDENCE|").Append(reference.StableKey).Append('\n');
        }

        foreach (var limitation in Limitations)
        {
            canonical
                .Append("LIMITATION|")
                .Append(limitation.StableKey)
                .Append('\n');
        }

        return CompanionDevelopmentText.Fingerprint(canonical.ToString());
    }
}

public enum CompanionDevelopmentOpportunityRegistryResolutionState
{
    Resolved = 0,
    RegistryVersionUnsupported = 1,
    SourceVersionUnsupported = 2
}

public sealed class CompanionDevelopmentOpportunityRegistryResolution
{
    internal CompanionDevelopmentOpportunityRegistryResolution(
        CompanionDevelopmentOpportunityRegistryIdentity requestedIdentity,
        string requestedSemanticVersion,
        CandidateProfileSourceVersions sourceVersions,
        CompanionDevelopmentOpportunityRegistryResolutionState state,
        CompanionDevelopmentOpportunityRegistry? registry,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        IEnumerable<CompanionDevelopmentLimitation> limitations)
    {
        RequestedIdentity = requestedIdentity
            ?? throw new ArgumentNullException(nameof(requestedIdentity));
        RequestedSemanticVersion = CompanionDevelopmentText.Token(
            requestedSemanticVersion,
            nameof(requestedSemanticVersion));
        SourceVersions = sourceVersions
            ?? throw new ArgumentNullException(nameof(sourceVersions));
        if (!Enum.IsDefined(state))
        {
            throw new ArgumentOutOfRangeException(
                nameof(state),
                state,
                "Unknown opportunity-registry resolution state.");
        }

        if ((state == CompanionDevelopmentOpportunityRegistryResolutionState.Resolved)
            != (registry is not null))
        {
            throw new ArgumentException(
                "Only a resolved registry result can carry a registry.",
                nameof(registry));
        }

        State = state;
        Registry = registry;
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "opportunity-registry resolution evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitations = CompanionDevelopmentCollections.CopyUnique(
            limitations,
            item => item.StableKey,
            "opportunity-registry resolution limitation",
            nameof(limitations),
            uniqueKey: item => item.Identity);
        if ((state == CompanionDevelopmentOpportunityRegistryResolutionState.Resolved)
            != Limitations.IsEmpty)
        {
            throw new ArgumentException(
                "Unsupported registry resolutions require a typed limitation.",
                nameof(limitations));
        }

        Fingerprint = CompanionDevelopmentText.Fingerprint(string.Join('\n',
            "COMPANION_DEVELOPMENT_OPPORTUNITY_REGISTRY_RESOLUTION|1",
            RequestedIdentity.StableKey,
            RequestedSemanticVersion,
            SourceVersions.StableKey,
            CompanionDevelopmentText.EnumKey(State),
            Registry?.Fingerprint ?? "NONE",
            string.Join("||", Evidence.Select(item => item.StableKey)),
            string.Join("||", Limitations.Select(item => item.StableKey))));
    }

    public CompanionDevelopmentOpportunityRegistryIdentity RequestedIdentity
    {
        get;
    }

    public string RequestedSemanticVersion { get; }

    public CandidateProfileSourceVersions SourceVersions { get; }

    public CompanionDevelopmentOpportunityRegistryResolutionState State
    {
        get;
    }

    public CompanionDevelopmentOpportunityRegistry? Registry { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentLimitation> Limitations { get; }

    public string Fingerprint { get; }
}

public static class VerifiedCompanionDevelopmentOpportunityRegistry
{
    public const string Identity = "COMPANION_DEVELOPMENT_OPPORTUNITIES";

    public const string SemanticVersion = "1";

    public static CompanionDevelopmentOpportunityRegistryResolution Resolve(
        CompanionDevelopmentOpportunityRegistryIdentity requestedIdentity,
        string requestedSemanticVersion,
        CandidateProfileSourceVersions sourceVersions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestedIdentity);
        ArgumentNullException.ThrowIfNull(sourceVersions);
        var version = CompanionDevelopmentText.Token(
            requestedSemanticVersion,
            nameof(requestedSemanticVersion));
        cancellationToken.ThrowIfCancellationRequested();
        var evidence = Evidence();
        if (!string.Equals(requestedIdentity.Value, Identity, StringComparison.Ordinal)
            || !string.Equals(version, SemanticVersion, StringComparison.Ordinal))
        {
            return Unsupported(
                requestedIdentity,
                version,
                sourceVersions,
                CompanionDevelopmentOpportunityRegistryResolutionState
                    .RegistryVersionUnsupported,
                evidence,
                new CompanionDevelopmentLimitation(
                    "OPPORTUNITY_REGISTRY_VERSION_UNSUPPORTED",
                    CompanionDevelopmentLimitationKind
                        .RegistryVersionUnsupported));
        }

        var supportedSource = new CompanionDevelopmentSupportedSource(
            VerifiedCompanionDevelopmentObjectives.SupportedGameDataVersion,
            VerifiedCompanionDevelopmentObjectives.ProfileMappingVersion,
            VerifiedCompanionDevelopmentObjectives.DisciplineCatalogVersion,
            VerifiedCompanionDevelopmentObjectives.FingerprintSchemaVersion);
        if (!supportedSource.Supports(sourceVersions))
        {
            return Unsupported(
                requestedIdentity,
                version,
                sourceVersions,
                CompanionDevelopmentOpportunityRegistryResolutionState
                    .SourceVersionUnsupported,
                evidence,
                new CompanionDevelopmentLimitation(
                    "OPPORTUNITY_SOURCE_VERSION_UNSUPPORTED",
                    CompanionDevelopmentLimitationKind.SourceVersionUnsupported));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var registry = new CompanionDevelopmentOpportunityRegistry(
            requestedIdentity,
            version,
            sourceVersions,
            [supportedSource],
            opportunities: [],
            [evidence],
            [new CompanionDevelopmentLimitation(
                "NO_VERIFIED_DEVELOPMENT_OPPORTUNITY",
                CompanionDevelopmentLimitationKind.OpportunityUnavailable)],
            candidateLimit: 0);
        return new CompanionDevelopmentOpportunityRegistryResolution(
            requestedIdentity,
            version,
            sourceVersions,
            CompanionDevelopmentOpportunityRegistryResolutionState.Resolved,
            registry,
            [evidence],
            limitations: []);
    }

    public static CompanionDevelopmentOpportunityRegistryResolution ResolveCurrent(
        CandidateProfileSourceVersions sourceVersions,
        CancellationToken cancellationToken = default) => Resolve(
        new CompanionDevelopmentOpportunityRegistryIdentity(Identity),
        SemanticVersion,
        sourceVersions,
        cancellationToken);

    private static CompanionDevelopmentOpportunityRegistryResolution Unsupported(
        CompanionDevelopmentOpportunityRegistryIdentity requestedIdentity,
        string requestedSemanticVersion,
        CandidateProfileSourceVersions sourceVersions,
        CompanionDevelopmentOpportunityRegistryResolutionState state,
        CompanionDevelopmentEvidenceReference evidence,
        CompanionDevelopmentLimitation limitation) => new(
        requestedIdentity,
        requestedSemanticVersion,
        sourceVersions,
        state,
        registry: null,
        [evidence],
        [limitation]);

    private static CompanionDevelopmentEvidenceReference Evidence() => new(
        "E10_000_EMPTY_OPPORTUNITY_REGISTRY",
        CompanionDevelopmentEvidenceSourceKind.EvidenceReport,
        "EPIC_10_EVIDENCE_GATE",
        "1",
        "2026_08_25");
}
