using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using TaiWu.Application.CompanionCandidates;
using TaiWu.Domain.CompanionCandidates;

namespace TaiWu.Application.CompanionDevelopment;

public enum CompanionDevelopmentFactSourceKind
{
    CandidateSource = 0,
    SavedBase = 1,
    CurrentSaved = 2,
    LiveModified = 3,
    Derived = 4,
    Observed = 5,
    VerifiedRule = 6,
    Unknown = 7
}

public sealed class CompanionDevelopmentProfileFact
{
    internal CompanionDevelopmentProfileFact(
        CandidateProfileFieldIdentity identity,
        CompanionDevelopmentFactSourceKind sourceKind,
        CandidateProfileFact? sourceFact)
    {
        Identity = identity ?? throw new ArgumentNullException(nameof(identity));
        if (!Enum.IsDefined(sourceKind))
        {
            throw new ArgumentOutOfRangeException(
                nameof(sourceKind),
                sourceKind,
                "Unknown companion-development fact source kind.");
        }

        if (sourceFact is not null && sourceFact.Identity != identity)
        {
            throw new ArgumentException(
                "A projected development fact must retain the exact source identity.",
                nameof(sourceFact));
        }

        SourceKind = sourceKind;
        SourceFact = sourceFact;
    }

    public CandidateProfileFieldIdentity Identity { get; }

    public CompanionDevelopmentFactSourceKind SourceKind { get; }

    public CandidateProfileFact? SourceFact { get; }

    public bool IsMissing => SourceFact is null;

    public CandidateEvidenceState? EvidenceState => SourceFact?.State;

    public bool IsConflicting =>
        SourceFact?.State == CandidateEvidenceState.Conflicting;
}

public sealed class CompanionDevelopmentSnapshotRequest
{
    public const int ProfileScanLimit = 512;

    public CompanionDevelopmentSnapshotRequest(CandidateIdentity selectedCharacter)
    {
        SelectedCharacter = selectedCharacter
            ?? throw new ArgumentNullException(nameof(selectedCharacter));
    }

    public CandidateIdentity SelectedCharacter { get; }
}

public sealed class CompanionDevelopmentSnapshot
{
    public const string ProjectionRuleIdentity =
        "COMPANION_DEVELOPMENT_SNAPSHOT_PROJECTION";

    public const string ProjectionRuleVersion = "1";

    public const string CandidateSourceRuleIdentity =
        "COMPANION_CANDIDATE_SOURCE_UNION";

    public const string CandidateSourceRuleVersion = "1";

    internal CompanionDevelopmentSnapshot(
        CompanionCandidateSnapshot source,
        CandidateProfile selectedProfile)
    {
        ArgumentNullException.ThrowIfNull(source);
        SelectedProfile = selectedProfile
            ?? throw new ArgumentNullException(nameof(selectedProfile));
        if (!source.Profiles.Contains(selectedProfile)
            || selectedProfile.SourceVersions != source.SourceVersions)
        {
            throw new ArgumentException(
                "The selected profile must belong to the exact source snapshot.",
                nameof(selectedProfile));
        }

        CapturedAtUtc = source.CapturedAtUtc;
        SourceVersions = source.SourceVersions;
        CandidateSourceFacts = CompanionDevelopmentSnapshotProjection
            .ProjectCandidateSourceFacts(selectedProfile);
        CurrentFacts = CompanionDevelopmentSnapshotProjection
            .ProjectCurrentFacts(selectedProfile);
        Omissions =
        [
            .. source.Omissions.Where(item =>
                    item.CharacterId is null
                    || item.CharacterId == selectedProfile.Identity.CharacterId)
                .OrderBy(item => item.StableKey, StringComparer.Ordinal)
        ];
        Warnings =
        [
            .. source.Warnings.OrderBy(
                item => $"{(int)item.Kind}|{item.Message}",
                StringComparer.Ordinal)
        ];
        Diagnostics =
        [
            .. source.Diagnostics.Where(item =>
                    item.Candidate is null
                    || item.Candidate == selectedProfile.Identity)
                .OrderBy(item => item.StableKey, StringComparer.Ordinal)
        ];
        Display = source.Displays.SingleOrDefault(item =>
            item.Identity == selectedProfile.Identity);
        Fingerprint = CreateFingerprint();
    }

    public DateTimeOffset CapturedAtUtc { get; }

    public CandidateProfile SelectedProfile { get; }

    public CandidateIdentity SelectedCharacter => SelectedProfile.Identity;

    public CandidateProfileSourceVersions SourceVersions { get; }

    public string SourceFingerprint => SourceVersions.SaveSha256;

    public ImmutableArray<CompanionDevelopmentProfileFact> CandidateSourceFacts
    {
        get;
    }

    public ImmutableArray<CompanionDevelopmentProfileFact> CurrentFacts { get; }

    public ImmutableArray<CompanionCandidateOmission> Omissions { get; }

    public ImmutableArray<CompanionCandidateSnapshotWarning> Warnings { get; }

    public ImmutableArray<CompanionCandidateSnapshotDiagnostic> Diagnostics
    {
        get;
    }

    public CompanionCandidateDisplay? Display { get; }

    public string Fingerprint { get; }

    public CompanionDevelopmentProfileFact? FindCurrentFact(
        CandidateProfileFieldIdentity identity)
    {
        ArgumentNullException.ThrowIfNull(identity);
        return CurrentFacts.SingleOrDefault(item => item.Identity == identity);
    }

    public CompanionDevelopmentProfileFact? FindCandidateSourceFact(
        CandidateProfileFieldIdentity identity)
    {
        ArgumentNullException.ThrowIfNull(identity);
        return CandidateSourceFacts.SingleOrDefault(item => item.Identity == identity);
    }

    private string CreateFingerprint()
    {
        var canonical = new StringBuilder()
            .Append("COMPANION_DEVELOPMENT_SNAPSHOT|")
            .Append(ProjectionRuleVersion)
            .Append('\n')
            .Append(SelectedCharacter.CharacterId)
            .Append('\n')
            .Append(SelectedProfile.Fingerprint)
            .Append('\n')
            .Append(CandidateSourceRuleIdentity)
            .Append('|')
            .Append(CandidateSourceRuleVersion)
            .Append('\n');

        foreach (var fact in CandidateSourceFacts.Concat(CurrentFacts))
        {
            canonical
                .Append("FACT|")
                .Append(CompanionDevelopmentSnapshotProjection.StableKey(
                    fact.Identity))
                .Append('|')
                .Append((int)fact.SourceKind)
                .Append('|')
                .Append(fact.SourceFact is null ? "MISSING" : "PRESENT")
                .Append('\n');
        }

        foreach (var omission in Omissions)
        {
            canonical.Append("OMISSION|").Append(omission.StableKey).Append('\n');
        }

        foreach (var warning in Warnings)
        {
            canonical.Append("WARNING|").Append((int)warning.Kind).Append('\n');
        }

        foreach (var diagnostic in Diagnostics)
        {
            canonical
                .Append("DIAGNOSTIC|")
                .Append(diagnostic.StableKey)
                .Append('\n');
        }

        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(canonical.ToString())));
    }
}

public enum CompanionDevelopmentSnapshotReadStatus
{
    Complete = 0,
    Partial = 1,
    CandidateNotFound = 2,
    ProfileLimitExceeded = 3,
    SaveUnavailable = 4,
    UnsupportedVersion = 5,
    ChangedRevision = 6,
    ReadFailed = 7
}

public sealed class CompanionDevelopmentSnapshotReadResult
{
    private CompanionDevelopmentSnapshotReadResult(
        CompanionDevelopmentSnapshotReadStatus status,
        CompanionCandidateSnapshotReadStatus sourceReadStatus,
        CompanionDevelopmentSnapshot? snapshot,
        string? failureIdentity,
        string? failureMessage)
    {
        if (!Enum.IsDefined(status) || !Enum.IsDefined(sourceReadStatus))
        {
            throw new ArgumentOutOfRangeException(
                nameof(status),
                "Unknown development or source snapshot status.");
        }

        var isSuccess = status is CompanionDevelopmentSnapshotReadStatus.Complete
            or CompanionDevelopmentSnapshotReadStatus.Partial;
        if (isSuccess != (snapshot is not null)
            || isSuccess == (failureIdentity is not null || failureMessage is not null))
        {
            throw new ArgumentException(
                "Development snapshot status and payload are incompatible.");
        }

        Status = status;
        SourceReadStatus = sourceReadStatus;
        Snapshot = snapshot;
        FailureIdentity = failureIdentity;
        FailureMessage = failureMessage;
    }

    public CompanionDevelopmentSnapshotReadStatus Status { get; }

    public CompanionCandidateSnapshotReadStatus SourceReadStatus { get; }

    public CompanionDevelopmentSnapshot? Snapshot { get; }

    public string? FailureIdentity { get; }

    public string? FailureMessage { get; }

    public static CompanionDevelopmentSnapshotReadResult Complete(
        CompanionDevelopmentSnapshot snapshot,
        CompanionCandidateSnapshotReadStatus sourceReadStatus)
    {
        if (sourceReadStatus is not CompanionCandidateSnapshotReadStatus.Complete
            and not CompanionCandidateSnapshotReadStatus.Partial)
        {
            throw new ArgumentException(
                "A development snapshot requires a successful source read.",
                nameof(sourceReadStatus));
        }

        return new(
            sourceReadStatus == CompanionCandidateSnapshotReadStatus.Partial
                ? CompanionDevelopmentSnapshotReadStatus.Partial
                : CompanionDevelopmentSnapshotReadStatus.Complete,
            sourceReadStatus,
            snapshot ?? throw new ArgumentNullException(nameof(snapshot)),
            null,
            null);
    }

    public static CompanionDevelopmentSnapshotReadResult Failed(
        CompanionDevelopmentSnapshotReadStatus status,
        CompanionCandidateSnapshotReadStatus sourceReadStatus,
        string failureIdentity,
        string failureMessage)
    {
        if (status is CompanionDevelopmentSnapshotReadStatus.Complete
            or CompanionDevelopmentSnapshotReadStatus.Partial)
        {
            throw new ArgumentException(
                "A successful status cannot create a failed development snapshot.",
                nameof(status));
        }

        return new CompanionDevelopmentSnapshotReadResult(
            status,
            sourceReadStatus,
            null,
            Stable(failureIdentity, nameof(failureIdentity)),
            Required(failureMessage, nameof(failureMessage)));
    }

    private static string Stable(string value, string parameterName)
    {
        var normalized = Required(value, parameterName);
        return normalized.IndexOfAny(['|', '/', '\\', '\r', '\n']) >= 0
            ? throw new ArgumentException(
                "A development snapshot failure identity cannot contain delimiters or paths.",
                parameterName)
            : normalized;
    }

    private static string Required(string value, string parameterName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException(
                "Development snapshot failure text cannot be blank.",
                parameterName)
            : value.Trim();
}

internal static class CompanionDevelopmentSnapshotProjection
{
    private const int MainAttributeCount = 6;
    private const int MartialDisciplineCount = 14;
    private const int LifeSkillDisciplineCount = 16;

    private static readonly ImmutableArray<CandidateProfileFieldIdentity>
        CandidateSourceFields =
        [
            new(CandidateProfileField.RosterMembership),
            new(CandidateProfileField.DomainGroupMembership),
            new(CandidateProfileField.CharacterGroupMembership),
            new(CandidateProfileField.LivingState),
            new(CandidateProfileField.VillageWorkCandidateMembership)
        ];

    private static readonly ImmutableArray<CandidateProfileFieldIdentity>
        AuthorizedCurrentFields = CreateAuthorizedCurrentFields();

    public static ImmutableArray<CompanionDevelopmentProfileFact>
        ProjectCandidateSourceFacts(CandidateProfile profile) =>
        Project(profile, CandidateSourceFields);

    public static ImmutableArray<CompanionDevelopmentProfileFact>
        ProjectCurrentFacts(CandidateProfile profile) =>
        Project(profile, AuthorizedCurrentFields);

    public static string StableKey(CandidateProfileFieldIdentity identity) =>
        string.Join(':',
            ((int)identity.Field).ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            identity.Discipline is null
                ? "NONE"
                : ((int)identity.Discipline.Domain).ToString(
                    System.Globalization.CultureInfo.InvariantCulture),
            identity.Discipline?.Type.ToString(
                System.Globalization.CultureInfo.InvariantCulture) ?? "NONE",
            identity.MainAttribute.HasValue
                ? ((int)identity.MainAttribute.Value).ToString(
                    System.Globalization.CultureInfo.InvariantCulture)
                : "NONE");

    private static ImmutableArray<CompanionDevelopmentProfileFact> Project(
        CandidateProfile profile,
        ImmutableArray<CandidateProfileFieldIdentity> fields)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return
        [
            .. fields.Select(identity => new CompanionDevelopmentProfileFact(
                identity,
                SourceKind(identity.Field),
                profile.FindFact(identity)))
        ];
    }

    private static ImmutableArray<CandidateProfileFieldIdentity>
        CreateAuthorizedCurrentFields()
    {
        var fields = new List<CandidateProfileFieldIdentity>();
        foreach (var field in Enum.GetValues<CandidateProfileField>())
        {
            switch (field)
            {
                case CandidateProfileField.RosterMembership:
                case CandidateProfileField.DomainGroupMembership:
                case CandidateProfileField.CharacterGroupMembership:
                case CandidateProfileField.LivingState:
                case CandidateProfileField.VillageWorkCandidateMembership:
                case CandidateProfileField.CapabilityBreadthIndex:
                    break;
                case CandidateProfileField.BaseMainAttribute:
                    fields.AddRange(Enumerable.Range(0, MainAttributeCount)
                        .Select(value => new CandidateProfileFieldIdentity(
                            field,
                            (CandidateMainAttribute)value)));
                    break;
                case CandidateProfileField.BaseMartialQualification:
                case CandidateProfileField.CurrentMartialQualification:
                case CandidateProfileField.CurrentMartialAttainment:
                    fields.AddRange(Enumerable.Range(0, MartialDisciplineCount)
                        .Select(value => new CandidateProfileFieldIdentity(
                            field,
                            new CandidateDisciplineIdentity(
                                CandidateDisciplineDomain.Martial,
                                checked((short)value)))));
                    break;
                case CandidateProfileField.BaseLifeSkillQualification:
                case CandidateProfileField.CurrentLifeSkillQualification:
                case CandidateProfileField.CurrentLifeSkillAttainment:
                    fields.AddRange(Enumerable.Range(0, LifeSkillDisciplineCount)
                        .Select(value => new CandidateProfileFieldIdentity(
                            field,
                            new CandidateDisciplineIdentity(
                                CandidateDisciplineDomain.LifeSkill,
                                checked((short)value)))));
                    break;
                default:
                    fields.Add(new CandidateProfileFieldIdentity(field));
                    break;
            }
        }

        return [.. fields];
    }

    private static CompanionDevelopmentFactSourceKind SourceKind(
        CandidateProfileField field) => field switch
        {
            CandidateProfileField.RosterMembership
                or CandidateProfileField.DomainGroupMembership
                or CandidateProfileField.CharacterGroupMembership
                or CandidateProfileField.LivingState
                or CandidateProfileField.VillageWorkCandidateMembership =>
                    CompanionDevelopmentFactSourceKind.CandidateSource,
            CandidateProfileField.BaseMainAttribute
                or CandidateProfileField.BaseMartialQualification
                or CandidateProfileField.BaseLifeSkillQualification =>
                    CompanionDevelopmentFactSourceKind.SavedBase,
            CandidateProfileField.CurrentMartialQualification
                or CandidateProfileField.CurrentMartialAttainment
                or CandidateProfileField.CurrentLifeSkillQualification
                or CandidateProfileField.CurrentLifeSkillAttainment =>
                    CompanionDevelopmentFactSourceKind.LiveModified,
            CandidateProfileField.CapabilityBreadthIndex =>
                CompanionDevelopmentFactSourceKind.Derived,
            _ => CompanionDevelopmentFactSourceKind.CurrentSaved
        };
}
