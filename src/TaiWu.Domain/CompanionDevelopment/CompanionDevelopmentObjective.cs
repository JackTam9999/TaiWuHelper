using System.Collections.Immutable;
using System.Text;
using TaiWu.Domain.CompanionCandidates;

namespace TaiWu.Domain.CompanionDevelopment;

public sealed record CompanionDevelopmentObjectiveIdentity
{
    public CompanionDevelopmentObjectiveIdentity(string value)
    {
        Value = CompanionDevelopmentText.Stable(value, nameof(value));
    }

    public string Value { get; }

    internal string StableKey => Value;
}

public sealed record CompanionDevelopmentSupportedSource
{
    public CompanionDevelopmentSupportedSource(
        string gameDataVersion,
        string profileMappingVersion,
        string disciplineCatalogVersion,
        string fingerprintSchemaVersion)
    {
        GameDataVersion = CompanionDevelopmentText.Stable(
            gameDataVersion,
            nameof(gameDataVersion));
        ProfileMappingVersion = CompanionDevelopmentText.Stable(
            profileMappingVersion,
            nameof(profileMappingVersion));
        DisciplineCatalogVersion = CompanionDevelopmentText.Stable(
            disciplineCatalogVersion,
            nameof(disciplineCatalogVersion));
        FingerprintSchemaVersion = CompanionDevelopmentText.Stable(
            fingerprintSchemaVersion,
            nameof(fingerprintSchemaVersion));
    }

    public string GameDataVersion { get; }

    public string ProfileMappingVersion { get; }

    public string DisciplineCatalogVersion { get; }

    public string FingerprintSchemaVersion { get; }

    public bool Supports(CandidateProfileSourceVersions versions)
    {
        ArgumentNullException.ThrowIfNull(versions);
        return string.Equals(
                GameDataVersion,
                versions.GameDataVersion,
                StringComparison.Ordinal)
            && string.Equals(
                ProfileMappingVersion,
                versions.ProfileMappingVersion,
                StringComparison.Ordinal)
            && string.Equals(
                DisciplineCatalogVersion,
                versions.DisciplineCatalogVersion,
                StringComparison.Ordinal)
            && string.Equals(
                FingerprintSchemaVersion,
                versions.FingerprintSchemaVersion,
                StringComparison.Ordinal);
    }

    internal string StableKey => string.Join('|',
        GameDataVersion,
        ProfileMappingVersion,
        DisciplineCatalogVersion,
        FingerprintSchemaVersion);
}

public enum CompanionCapabilityTargetKind
{
    Exact = 0,
    Minimum = 1,
    Range = 2,
    Categorical = 3,
    Unsupported = 4
}

public sealed class CompanionCapabilityTarget
{
    private CompanionCapabilityTarget(
        CandidateProfileFieldIdentity capability,
        CompanionCapabilityTargetKind kind,
        short? exactValue,
        short? minimumValue,
        short? maximumValue,
        string? categoricalValue,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        CompanionDevelopmentLimitation? limitation)
    {
        Capability = capability
            ?? throw new ArgumentNullException(nameof(capability));
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown capability-target kind.");
        }

        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "target evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Kind = kind;
        ExactValue = exactValue;
        MinimumValue = minimumValue;
        MaximumValue = maximumValue;
        CategoricalValue = categoricalValue;
        Limitation = limitation;
        ValidateShape();
    }

    public CandidateProfileFieldIdentity Capability { get; }

    public CompanionCapabilityTargetKind Kind { get; }

    public short? ExactValue { get; }

    public short? MinimumValue { get; }

    public short? MaximumValue { get; }

    public string? CategoricalValue { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public CompanionDevelopmentLimitation? Limitation { get; }

    internal string StableKey => string.Join('|',
        Capability.StableKey,
        CompanionDevelopmentText.EnumKey(Kind),
        ExactValue.HasValue
            ? CompanionDevelopmentText.Number(ExactValue.Value)
            : "NONE",
        MinimumValue.HasValue
            ? CompanionDevelopmentText.Number(MinimumValue.Value)
            : "NONE",
        MaximumValue.HasValue
            ? CompanionDevelopmentText.Number(MaximumValue.Value)
            : "NONE",
        CategoricalValue ?? "NONE",
        Limitation?.StableKey ?? "NONE",
        string.Join("||", Evidence.Select(item => item.StableKey)));

    public static CompanionCapabilityTarget Exact(
        CandidateProfileFieldIdentity capability,
        short value,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence) =>
        new(
            capability,
            CompanionCapabilityTargetKind.Exact,
            value,
            null,
            null,
            null,
            evidence,
            null);

    public static CompanionCapabilityTarget Minimum(
        CandidateProfileFieldIdentity capability,
        short value,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence) =>
        new(
            capability,
            CompanionCapabilityTargetKind.Minimum,
            null,
            value,
            null,
            null,
            evidence,
            null);

    public static CompanionCapabilityTarget Range(
        CandidateProfileFieldIdentity capability,
        short minimum,
        short maximum,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence) =>
        new(
            capability,
            CompanionCapabilityTargetKind.Range,
            null,
            minimum,
            maximum,
            null,
            evidence,
            null);

    public static CompanionCapabilityTarget Categorical(
        CandidateProfileFieldIdentity capability,
        string valueIdentity,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence) =>
        new(
            capability,
            CompanionCapabilityTargetKind.Categorical,
            null,
            null,
            null,
            CompanionDevelopmentText.Stable(
                valueIdentity,
                nameof(valueIdentity)),
            evidence,
            null);

    public static CompanionCapabilityTarget Unsupported(
        CandidateProfileFieldIdentity capability,
        CompanionDevelopmentLimitation limitation,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence) =>
        new(
            capability,
            CompanionCapabilityTargetKind.Unsupported,
            null,
            null,
            null,
            null,
            evidence,
            limitation ?? throw new ArgumentNullException(nameof(limitation)));

    private void ValidateShape()
    {
        var valid = Kind switch
        {
            CompanionCapabilityTargetKind.Exact =>
                ExactValue.HasValue
                && !MinimumValue.HasValue
                && !MaximumValue.HasValue
                && CategoricalValue is null
                && Limitation is null,
            CompanionCapabilityTargetKind.Minimum =>
                !ExactValue.HasValue
                && MinimumValue.HasValue
                && !MaximumValue.HasValue
                && CategoricalValue is null
                && Limitation is null,
            CompanionCapabilityTargetKind.Range =>
                !ExactValue.HasValue
                && MinimumValue.HasValue
                && MaximumValue.HasValue
                && MinimumValue <= MaximumValue
                && CategoricalValue is null
                && Limitation is null,
            CompanionCapabilityTargetKind.Categorical =>
                !ExactValue.HasValue
                && !MinimumValue.HasValue
                && !MaximumValue.HasValue
                && CategoricalValue is not null
                && Limitation is null,
            CompanionCapabilityTargetKind.Unsupported =>
                !ExactValue.HasValue
                && !MinimumValue.HasValue
                && !MaximumValue.HasValue
                && CategoricalValue is null
                && Limitation is not null,
            _ => false
        };
        if (!valid)
        {
            throw new ArgumentException(
                "Capability-target kind and values are contradictory.");
        }
    }
}

public enum CompanionDevelopmentHardPrerequisiteKind
{
    SupportedSourceVersion = 0,
    ApprovedCandidateSource = 1,
    CurrentFactAvailable = 2
}

public sealed record CompanionDevelopmentHardPrerequisite
{
    public CompanionDevelopmentHardPrerequisite(
        string identity,
        CompanionDevelopmentHardPrerequisiteKind kind,
        CandidateProfileFieldIdentity? capability,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        string limitationIdentity)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown development hard-prerequisite kind.");
        }

        if ((kind == CompanionDevelopmentHardPrerequisiteKind.CurrentFactAvailable)
            != (capability is not null))
        {
            throw new ArgumentException(
                "Only a current-fact prerequisite identifies a capability.",
                nameof(capability));
        }

        Identity = CompanionDevelopmentText.Stable(identity, nameof(identity));
        Kind = kind;
        Capability = capability;
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "prerequisite evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        LimitationIdentity = CompanionDevelopmentText.Stable(
            limitationIdentity,
            nameof(limitationIdentity));
    }

    public string Identity { get; }

    public CompanionDevelopmentHardPrerequisiteKind Kind { get; }

    public CandidateProfileFieldIdentity? Capability { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public string LimitationIdentity { get; }

    internal string StableKey => string.Join('|',
        Identity,
        CompanionDevelopmentText.EnumKey(Kind),
        Capability?.StableKey ?? "NONE",
        LimitationIdentity,
        string.Join("||", Evidence.Select(item => item.StableKey)));
}

public enum CompanionDevelopmentPreferenceKind
{
    GapPriority = 0,
    ResourcePreference = 1,
    PhasePreference = 2
}

public sealed record CompanionDevelopmentPreference
{
    public CompanionDevelopmentPreference(
        string identity,
        CompanionDevelopmentPreferenceKind kind,
        int priority,
        string subjectIdentity,
        string preferredValueIdentity,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Unknown development preference kind.");
        }

        if (priority is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(priority),
                priority,
                "A development preference priority must be between 1 and 100.");
        }

        Identity = CompanionDevelopmentText.Stable(identity, nameof(identity));
        Kind = kind;
        Priority = priority;
        SubjectIdentity = CompanionDevelopmentText.Stable(
            subjectIdentity,
            nameof(subjectIdentity));
        PreferredValueIdentity = CompanionDevelopmentText.Stable(
            preferredValueIdentity,
            nameof(preferredValueIdentity));
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "preference evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
    }

    public string Identity { get; }

    public CompanionDevelopmentPreferenceKind Kind { get; }

    public int Priority { get; }

    public string SubjectIdentity { get; }

    public string PreferredValueIdentity { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    internal string StableKey => string.Join('|',
        Identity,
        CompanionDevelopmentText.EnumKey(Kind),
        CompanionDevelopmentText.Number(Priority),
        SubjectIdentity,
        PreferredValueIdentity,
        string.Join("||", Evidence.Select(item => item.StableKey)));
}

public sealed class CompanionDevelopmentObjective
{
    public CompanionDevelopmentObjective(
        CompanionDevelopmentObjectiveIdentity identity,
        string semanticVersion,
        IEnumerable<CompanionDevelopmentSupportedSource> supportedSources,
        IEnumerable<CompanionCapabilityTarget> targets,
        IEnumerable<CompanionDevelopmentHardPrerequisite> hardPrerequisites,
        IEnumerable<CompanionDevelopmentPreference> preferences,
        IEnumerable<CompanionDevelopmentEvidenceReference> evidence,
        IEnumerable<CompanionDevelopmentLimitation> limitations)
    {
        Identity = identity ?? throw new ArgumentNullException(nameof(identity));
        SemanticVersion = CompanionDevelopmentText.Stable(
            semanticVersion,
            nameof(semanticVersion));
        SupportedSources = CompanionDevelopmentCollections.CopyUnique(
            supportedSources,
            item => item.StableKey,
            "supported source",
            nameof(supportedSources),
            requireNonEmpty: true);
        Targets = CompanionDevelopmentCollections.CopyUnique(
            targets,
            item => item.Capability.StableKey,
            "target capability",
            nameof(targets),
            requireNonEmpty: true);
        HardPrerequisites = CompanionDevelopmentCollections.CopyUnique(
            hardPrerequisites,
            item => item.Identity,
            "hard prerequisite",
            nameof(hardPrerequisites),
            requireNonEmpty: true);
        Preferences = CompanionDevelopmentCollections.CopyUnique(
            preferences,
            item => item.Identity,
            "preference",
            nameof(preferences));
        Evidence = CompanionDevelopmentCollections.CopyUnique(
            evidence,
            item => item.StableKey,
            "objective evidence",
            nameof(evidence),
            requireNonEmpty: true,
            uniqueKey: item => item.Identity);
        Limitations = CompanionDevelopmentCollections.CopyUnique(
            limitations,
            item => item.Identity,
            "limitation",
            nameof(limitations),
            requireNonEmpty: true);
        Fingerprint = CreateFingerprint();
    }

    public CompanionDevelopmentObjectiveIdentity Identity { get; }

    public string SemanticVersion { get; }

    public ImmutableArray<CompanionDevelopmentSupportedSource> SupportedSources
    {
        get;
    }

    public ImmutableArray<CompanionCapabilityTarget> Targets { get; }

    public ImmutableArray<CompanionDevelopmentHardPrerequisite> HardPrerequisites
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentPreference> Preferences { get; }

    public ImmutableArray<CompanionDevelopmentEvidenceReference> Evidence
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentLimitation> Limitations { get; }

    public string Fingerprint { get; }

    public bool Supports(CandidateProfileSourceVersions versions) =>
        SupportedSources.Any(item => item.Supports(versions));

    private string CreateFingerprint()
    {
        var canonical = new StringBuilder()
            .Append("COMPANION_DEVELOPMENT_OBJECTIVE|1\n")
            .Append(Identity.StableKey)
            .Append('|')
            .Append(SemanticVersion)
            .Append('\n');
        foreach (var source in SupportedSources)
        {
            canonical.Append("SOURCE|").Append(source.StableKey).Append('\n');
        }

        foreach (var target in Targets)
        {
            canonical.Append("TARGET|").Append(target.StableKey).Append('\n');
        }

        foreach (var prerequisite in HardPrerequisites)
        {
            canonical
                .Append("PREREQUISITE|")
                .Append(prerequisite.StableKey)
                .Append('\n');
        }

        foreach (var preference in Preferences)
        {
            canonical
                .Append("PREFERENCE|")
                .Append(preference.StableKey)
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

public static class VerifiedCompanionDevelopmentObjectives
{
    public const string MartialBaseAptitudeTargetIdentity =
        "MARTIAL_BASE_APTITUDE_TARGET";

    public const string SemanticVersion = "1";

    public const string SupportedGameDataVersion =
        "1.0.0+3918df411fc7c67fdc7f0094ca8619eacfe9da20";

    public const string ProfileMappingVersion = "3";

    public const string DisciplineCatalogVersion = "1";

    public const string FingerprintSchemaVersion = "3";

    public static CompanionDevelopmentObjective CreateMartialBaseAptitudeTarget(
        CandidateDisciplineIdentity discipline,
        short minimumValue)
    {
        ArgumentNullException.ThrowIfNull(discipline);
        if (discipline.Domain != CandidateDisciplineDomain.Martial
            || discipline.Type is < 0 or > 13)
        {
            throw new ArgumentOutOfRangeException(
                nameof(discipline),
                "The verified objective requires a martial discipline from 0 through 13.");
        }

        var evidence = new CompanionDevelopmentEvidenceReference(
            "E10_000_GAP_ONLY_DECISION",
            CompanionDevelopmentEvidenceSourceKind.EvidenceReport,
            "EPIC_10_EVIDENCE_GATE",
            "1",
            "2026_08_25");
        var capability = new CandidateProfileFieldIdentity(
            CandidateProfileField.BaseMartialQualification,
            discipline);
        return new CompanionDevelopmentObjective(
            new CompanionDevelopmentObjectiveIdentity(
                MartialBaseAptitudeTargetIdentity),
            SemanticVersion,
            [new CompanionDevelopmentSupportedSource(
                SupportedGameDataVersion,
                ProfileMappingVersion,
                DisciplineCatalogVersion,
                FingerprintSchemaVersion)],
            [CompanionCapabilityTarget.Minimum(
                capability,
                minimumValue,
                [evidence])],
            [
                new CompanionDevelopmentHardPrerequisite(
                    "SUPPORTED_SOURCE_VERSION",
                    CompanionDevelopmentHardPrerequisiteKind.SupportedSourceVersion,
                    capability: null,
                    [evidence],
                    "SOURCE_VERSION_MUST_MATCH"),
                new CompanionDevelopmentHardPrerequisite(
                    "APPROVED_CANDIDATE_SOURCE",
                    CompanionDevelopmentHardPrerequisiteKind.ApprovedCandidateSource,
                    capability: null,
                    [evidence],
                    "SELECTED_CHARACTER_MUST_BE_APPROVED"),
                new CompanionDevelopmentHardPrerequisite(
                    "CURRENT_BASE_APTITUDE_AVAILABLE",
                    CompanionDevelopmentHardPrerequisiteKind.CurrentFactAvailable,
                    capability,
                    [evidence],
                    "CURRENT_FACT_MUST_BE_CONFIRMED")
            ],
            preferences: [],
            [evidence],
            [
                new CompanionDevelopmentLimitation(
                    "TARGET_DOES_NOT_PROVE_REACHABILITY",
                    CompanionDevelopmentLimitationKind.ReachabilityUnknown),
                new CompanionDevelopmentLimitation(
                    "NO_VERIFIED_DEVELOPMENT_OPPORTUNITY",
                    CompanionDevelopmentLimitationKind.OpportunityUnavailable),
                new CompanionDevelopmentLimitation(
                    "LIVE_MODIFIERS_NOT_AVAILABLE",
                    CompanionDevelopmentLimitationKind.LiveModifierUnavailable)
            ]);
    }
}
