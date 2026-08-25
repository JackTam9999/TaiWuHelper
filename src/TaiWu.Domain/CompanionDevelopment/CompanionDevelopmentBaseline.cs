using System.Collections.Immutable;
using System.Text;
using TaiWu.Domain.CompanionCandidates;

namespace TaiWu.Domain.CompanionDevelopment;

public enum CompanionDevelopmentBaselineFactKind
{
    SavedBase = 0,
    CurrentSaved = 1,
    LiveModified = 2,
    Derived = 3,
    Observed = 4,
    VerifiedRule = 5,
    Unknown = 6
}

public sealed class CompanionDevelopmentBaselineFact
{
    public CompanionDevelopmentBaselineFact(
        CandidateProfileFieldIdentity capability,
        CompanionDevelopmentBaselineFactKind kind,
        CandidateProfileFact? sourceFact)
    {
        Capability = capability
            ?? throw new ArgumentNullException(nameof(capability));
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown development baseline-fact kind.");
        }

        if (sourceFact is not null && sourceFact.Identity != capability)
        {
            throw new ArgumentException(
                "A development baseline fact must retain the exact source capability.",
                nameof(sourceFact));
        }

        Kind = kind;
        SourceFact = sourceFact;
    }

    public CandidateProfileFieldIdentity Capability { get; }

    public CompanionDevelopmentBaselineFactKind Kind { get; }

    public CandidateProfileFact? SourceFact { get; }

    public CandidateEvidenceState? EvidenceState => SourceFact?.State;

    public bool IsMissing => SourceFact is null;

    public short? ConfirmedNumericValue => SourceFact is
    {
        State: CandidateEvidenceState.Confirmed,
        Value.Kind: CandidateFactValueKind.Int16
    }
        ? SourceFact.Value.Int16Value
        : null;

    public short? LastObservedNumericValue => SourceFact is
    {
        State: CandidateEvidenceState.Stale,
        Value.Kind: CandidateFactValueKind.Int16
    }
        ? SourceFact.Value.Int16Value
        : null;

    internal string StableKey => string.Join('|',
        Capability.StableKey,
        CompanionDevelopmentText.EnumKey(Kind),
        SourceFact?.StableKey ?? "MISSING");
}

public sealed class CompanionDevelopmentBaseline
{
    public CompanionDevelopmentBaseline(
        CandidateIdentity selectedCharacter,
        string selectedSnapshotFingerprint,
        CandidateProfileSourceVersions sourceVersions,
        CandidateUniverseState candidateState,
        string candidateSourceRuleIdentity,
        string candidateSourceRuleVersion,
        string projectionRuleVersion,
        IEnumerable<CompanionDevelopmentBaselineFact> facts,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        IEnumerable<CompanionDevelopmentLimitation> limitations)
    {
        SelectedCharacter = selectedCharacter
            ?? throw new ArgumentNullException(nameof(selectedCharacter));
        SelectedSnapshotFingerprint = ValidateFingerprint(
            selectedSnapshotFingerprint,
            nameof(selectedSnapshotFingerprint));
        SourceVersions = sourceVersions
            ?? throw new ArgumentNullException(nameof(sourceVersions));
        if (!Enum.IsDefined(candidateState))
        {
            throw new ArgumentOutOfRangeException(
                nameof(candidateState),
                candidateState,
                "Unknown baseline candidate state.");
        }

        CandidateState = candidateState;
        CandidateSourceRuleIdentity = CompanionDevelopmentText.Stable(
            candidateSourceRuleIdentity,
            nameof(candidateSourceRuleIdentity));
        CandidateSourceRuleVersion = CompanionDevelopmentText.Stable(
            candidateSourceRuleVersion,
            nameof(candidateSourceRuleVersion));
        ProjectionRuleVersion = CompanionDevelopmentText.Stable(
            projectionRuleVersion,
            nameof(projectionRuleVersion));
        Facts = CompanionDevelopmentCollections.CopyUnique(
            facts,
            item => item.Capability.StableKey,
            "baseline fact",
            nameof(facts),
            requireNonEmpty: true);
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "baseline evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitations = CompanionDevelopmentCollections.CopyUnique(
            limitations,
            item => item.Identity,
            "baseline limitation",
            nameof(limitations));
        ValidateSourceCoherence();
        FingerprintValue = CreateFingerprint();
    }

    public CandidateIdentity SelectedCharacter { get; }

    public string SelectedSnapshotFingerprint { get; }

    public CandidateProfileSourceVersions SourceVersions { get; }

    public CandidateUniverseState CandidateState { get; }

    public string CandidateSourceRuleIdentity { get; }

    public string CandidateSourceRuleVersion { get; }

    public string ProjectionRuleVersion { get; }

    public ImmutableArray<CompanionDevelopmentBaselineFact> Facts { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentLimitation> Limitations { get; }

    public string Fingerprint => FingerprintValue;

    private string FingerprintValue { get; }

    public CompanionDevelopmentBaselineFact? FindFact(
        CandidateProfileFieldIdentity capability)
    {
        ArgumentNullException.ThrowIfNull(capability);
        return Facts.SingleOrDefault(item => item.Capability == capability);
    }

    private void ValidateSourceCoherence()
    {
        foreach (var provenance in Facts.SelectMany(EnumerateProvenance))
        {
            if (provenance.SourceKind == CandidateEvidenceSourceKind.ConfiguredSave
                && !string.Equals(
                    provenance.RevisionIdentity,
                    SourceVersions.SaveSha256,
                    StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "Configured-save baseline evidence must match the source revision.");
            }

            if (provenance.SourceKind == CandidateEvidenceSourceKind.InstalledGameData
                && !string.Equals(
                    provenance.SourceVersion,
                    SourceVersions.GameDataVersion,
                    StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "Installed-GameData baseline evidence must match the source version.");
            }
        }
    }

    private string CreateFingerprint()
    {
        var canonical = new StringBuilder()
            .Append("COMPANION_DEVELOPMENT_BASELINE|1\n")
            .Append(SelectedCharacter.CharacterId)
            .Append('\n')
            .Append(SelectedSnapshotFingerprint)
            .Append('\n')
            .Append(SourceVersions.StableKey)
            .Append('\n')
            .Append(CompanionDevelopmentText.EnumKey(CandidateState))
            .Append('|')
            .Append(CandidateSourceRuleIdentity)
            .Append('|')
            .Append(CandidateSourceRuleVersion)
            .Append('|')
            .Append(ProjectionRuleVersion)
            .Append('\n');
        foreach (var fact in Facts)
        {
            canonical.Append("FACT|").Append(fact.StableKey).Append('\n');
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

    private static IEnumerable<CandidateFactProvenance> EnumerateProvenance(
        CompanionDevelopmentBaselineFact fact)
    {
        if (fact.SourceFact?.Provenance is not null)
        {
            yield return fact.SourceFact.Provenance;
        }

        if (fact.SourceFact is null)
        {
            yield break;
        }

        foreach (var conflict in fact.SourceFact.Conflicts)
        {
            yield return conflict.Provenance;
        }

        foreach (var reference in fact.SourceFact.Evidence)
        {
            yield return reference.Provenance;
        }
    }

    private static string ValidateFingerprint(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value)
            || value.Length != 64
            || !value.All(Uri.IsHexDigit))
        {
            throw new ArgumentException(
                "A selected snapshot fingerprint must contain 64 hexadecimal characters.",
                parameterName);
        }

        return value.ToUpperInvariant();
    }
}
