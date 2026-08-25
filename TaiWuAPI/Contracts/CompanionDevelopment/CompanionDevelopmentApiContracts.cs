using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TaiWu.Application.CompanionDevelopment;
using TaiWu.Domain.CompanionCandidates;
using TaiWu.Domain.CompanionDevelopment;

namespace TaiWuAPI.Contracts.CompanionDevelopment;

public enum CompanionDevelopmentApiLanguage
{
    English = 0,
    TraditionalChinese = 1
}

public enum CompanionDevelopmentApiStatus
{
    Complete = 0,
    InvalidRequest = 1,
    CandidateNotFound = 2,
    ProfileLimitExceeded = 3,
    SaveUnavailable = 4,
    UnsupportedObjective = 5,
    UnsupportedSourceVersion = 6,
    StaleRegistry = 7,
    ChangedRevision = 8,
    SourceFailure = 9,
    EvidenceIncomplete = 10,
    Blocked = 11,
    StaleEvidence = 12,
    UnsupportedPlan = 13,
    Conflict = 14,
    Bounded = 15,
    Cancelled = 16
}

public enum CompanionDevelopmentApiSnapshotStatus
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

public enum CompanionDevelopmentApiDisciplineDomain
{
    Martial = 0
}

public enum CompanionDevelopmentApiCandidateState
{
    Eligible = 0,
    Ineligible = 1,
    Incomplete = 2,
    Unsupported = 3,
    Conflicting = 4
}

public enum CompanionDevelopmentApiCapabilityField
{
    BaseMartialQualification = 0
}

public enum CompanionDevelopmentApiTargetKind
{
    Exact = 0,
    Minimum = 1,
    Range = 2,
    Categorical = 3,
    Unsupported = 4
}

public enum CompanionDevelopmentApiCurrentEvidenceState
{
    Missing = 0,
    Confirmed = 1,
    Incomplete = 2,
    Unsupported = 3,
    Stale = 4,
    Conflicting = 5,
    NonNumeric = 6
}

public enum CompanionDevelopmentApiGapState
{
    Satisfied = 0,
    PositiveGap = 1,
    CurrentUnavailable = 2,
    CurrentStale = 3,
    CurrentConflicting = 4,
    UnsupportedTarget = 5,
    NonComparable = 6
}

public enum CompanionDevelopmentApiPlanOutcome
{
    AlreadySatisfied = 0,
    GapReported = 1,
    PlanAvailable = 2,
    ManualConfirmationRequired = 3,
    EvidenceIncomplete = 4,
    Blocked = 5,
    Stale = 6,
    Unsupported = 7,
    Conflict = 8,
    Bounded = 9,
    Cancelled = 10
}

public enum CompanionDevelopmentApiRequirementKind
{
    SupportedSourceVersion = 0,
    ApprovedCandidateSource = 1,
    CurrentFactAvailable = 2,
    Ownership = 3,
    Eligibility = 4,
    Access = 5,
    Relationship = 6,
    BookOrPage = 7,
    Resource = 8,
    Equipment = 9,
    Qualification = 10,
    CurrentState = 11,
    ManualConfirmation = 12,
    FuturePrerequisite = 13,
    UnsupportedMechanic = 14
}

public enum CompanionDevelopmentApiPreferenceKind
{
    GapPriority = 0,
    ResourcePreference = 1,
    PhasePreference = 2
}

public enum CompanionDevelopmentApiGateState
{
    Satisfied = 0,
    Unsatisfied = 1,
    Unknown = 2,
    Conflicting = 3,
    Unsupported = 4,
    FuturePrerequisite = 5
}

public enum CompanionDevelopmentApiOpportunityKind
{
    Training = 0,
    Study = 1,
    Equipment = 2,
    Teaching = 3,
    VillageRoleLearning = 4,
    BuildingBookTeaching = 5,
    FeatureChange = 6,
    Transfer = 7,
    Inheritance = 8,
    Other = 9
}

public enum CompanionDevelopmentApiContributionKind
{
    ExactNumericIncrease = 0,
    MinimumNumericIncrease = 1,
    CategoricalChange = 2
}

public enum CompanionDevelopmentApiConflictKind
{
    Capability = 0,
    Resource = 1,
    Phase = 2,
    Priority = 3
}

public enum CompanionDevelopmentApiEvidenceSourceKind
{
    ConfiguredSave = 0,
    InstalledGameData = 1,
    HelperRule = 2,
    EvidenceReport = 3,
    ManualObservation = 4
}

public enum CompanionDevelopmentApiLimitationKind
{
    ReachabilityUnknown = 0,
    OpportunityUnavailable = 1,
    LiveModifierUnavailable = 2,
    SourceVersionUnsupported = 3,
    CurrentEvidenceUnavailable = 4,
    CurrentEvidenceStale = 5,
    CurrentEvidenceConflicting = 6,
    NonComparableTarget = 7,
    RegistryVersionUnsupported = 8,
    OpportunityUnsupported = 9,
    RequirementUnsatisfied = 10,
    RequirementUnknown = 11,
    RequirementConflicting = 12,
    RequirementUnsupported = 13,
    FuturePrerequisite = 14,
    CandidateBoundReached = 15,
    PlanCancelled = 16,
    PlanBounded = 17,
    PlanBlocked = 18,
    ManualConfirmationRequired = 19,
    PlanUnavailable = 20
}

public enum CompanionDevelopmentApiBoundKind
{
    OpportunityEvaluations = 0,
    Phases = 1,
    Steps = 2,
    ExploredCombinations = 3,
    RetainedAlternatives = 4,
    Elapsed = 5
}

public enum CompanionDevelopmentApiTerminator
{
    Completed = 0,
    BoundReached = 1,
    Cancelled = 2
}

public enum CompanionDevelopmentApiCheckpointKind
{
    ManualConfirmation = 0,
    FreshSnapshot = 1,
    PhaseCompletion = 2
}

public enum CompanionDevelopmentApiDiagnosticSeverity
{
    Information = 0,
    Warning = 1,
    Error = 2
}

public sealed class CompanionDevelopmentApiRequest
{
    [Range(1, int.MaxValue)]
    public int CharacterId { get; init; }

    [Required]
    [StringLength(160, MinimumLength = 1)]
    public string CandidateSourceIdentity { get; init; } = string.Empty;

    [Required]
    [StringLength(40, MinimumLength = 1)]
    public string CandidateSourceVersion { get; init; } = string.Empty;

    [Required]
    [StringLength(160, MinimumLength = 1)]
    public string ObjectiveIdentity { get; init; } = string.Empty;

    [Required]
    [StringLength(40, MinimumLength = 1)]
    public string ObjectiveVersion { get; init; } = string.Empty;

    public CompanionDevelopmentApiDisciplineDomain DisciplineDomain { get; init; }

    [Range(0, 13)]
    public short DisciplineType { get; init; }

    public short MinimumValue { get; init; }

    [Required]
    [StringLength(160, MinimumLength = 1)]
    public string RegistryIdentity { get; init; } = string.Empty;

    [Required]
    [StringLength(40, MinimumLength = 1)]
    public string RegistryVersion { get; init; } = string.Empty;

    [Required]
    public CompanionDevelopmentApiBoundsRequest Bounds { get; init; } = new();

    public CompanionDevelopmentApiObjectiveRequest? ComparisonObjective
    {
        get;
        init;
    }

    public CompanionDevelopmentApiLanguage Language { get; init; } =
        CompanionDevelopmentApiLanguage.English;

    internal CompanionDevelopmentPlanningRequest ToApplication() => new(
        new CandidateIdentity(CharacterId),
        CandidateSourceIdentity,
        CandidateSourceVersion,
        Objective().ToApplication(),
        new CompanionDevelopmentOpportunityRegistryIdentity(RegistryIdentity),
        RegistryVersion,
        Bounds.ToApplication(),
        ComparisonObjective?.ToApplication());

    internal CompanionDevelopmentApiObjectiveRequest Objective() => new()
    {
        Identity = ObjectiveIdentity,
        Version = ObjectiveVersion,
        DisciplineDomain = DisciplineDomain,
        DisciplineType = DisciplineType,
        MinimumValue = MinimumValue
    };
}

public sealed class CompanionDevelopmentApiObjectiveRequest
{
    [Required]
    [StringLength(160, MinimumLength = 1)]
    public string Identity { get; init; } = string.Empty;

    [Required]
    [StringLength(40, MinimumLength = 1)]
    public string Version { get; init; } = string.Empty;

    public CompanionDevelopmentApiDisciplineDomain DisciplineDomain { get; init; }

    [Range(0, 13)]
    public short DisciplineType { get; init; }

    public short MinimumValue { get; init; }

    internal CompanionDevelopmentObjectiveSelection ToApplication() => new(
        new CompanionDevelopmentObjectiveIdentity(Identity),
        Version,
        new CandidateDisciplineIdentity(
            CandidateDisciplineDomain.Martial,
            DisciplineType),
        MinimumValue);
}

public sealed class CompanionDevelopmentApiBoundsRequest
{
    [Range(0, 256)]
    public int MaximumOpportunityEvaluations { get; init; }

    [Range(0, 32)]
    public int MaximumPhases { get; init; }

    [Range(0, 256)]
    public int MaximumSteps { get; init; }

    [Range(0, 65_536)]
    public int MaximumExploredCombinations { get; init; }

    [Range(0, 256)]
    public int MaximumRetainedAlternatives { get; init; }

    [Range(1, 30_000)]
    public int MaximumElapsedMilliseconds { get; init; } = 2_000;

    internal CompanionDevelopmentPlanBounds ToApplication() => new(
        MaximumOpportunityEvaluations,
        MaximumPhases,
        MaximumSteps,
        MaximumExploredCombinations,
        MaximumRetainedAlternatives,
        TimeSpan.FromMilliseconds(MaximumElapsedMilliseconds));
}

public sealed record CompanionDevelopmentApiResponse(
    CompanionDevelopmentApiStatus Status,
    CompanionDevelopmentApiLanguage Language,
    CompanionDevelopmentApiFailureResponse? Failure,
    string? Fingerprint,
    CompanionDevelopmentApiBaselineResponse? Baseline,
    CompanionDevelopmentApiObjectiveResponse? Objective,
    IReadOnlyList<CompanionDevelopmentApiGapResponse> Gaps,
    CompanionDevelopmentApiReadinessResponse? Readiness,
    IReadOnlyList<CompanionDevelopmentApiOpportunityResponse> Opportunities,
    IReadOnlyList<CompanionDevelopmentApiPhaseResponse> Phases,
    IReadOnlyList<CompanionDevelopmentApiAlternativeResponse> Alternatives,
    IReadOnlyList<CompanionDevelopmentApiConflictResponse> Conflicts,
    IReadOnlyList<CompanionDevelopmentApiEvidenceResponse> Evidence,
    IReadOnlyList<CompanionDevelopmentApiLimitationResponse> Limitations,
    CompanionDevelopmentApiBoundsResponse? Bounds,
    CompanionDevelopmentApiCoverageResponse? Coverage,
    CompanionDevelopmentApiWorkCountsResponse WorkCounts,
    IReadOnlyList<CompanionDevelopmentApiDiagnosticResponse> Diagnostics,
    CompanionDevelopmentApiFingerprintsResponse? Fingerprints);

public sealed record CompanionDevelopmentApiFailureResponse(
    string Identity,
    string Message);

public sealed record CompanionDevelopmentApiBaselineResponse(
    string CharacterReference,
    int CharacterId,
    CompanionDevelopmentApiCandidateState CandidateState,
    CompanionDevelopmentApiSnapshotStatus SnapshotStatus,
    string GameDataVersion,
    string ProfileMappingVersion,
    string DisciplineCatalogueVersion,
    string FingerprintSchemaVersion,
    string SnapshotFingerprint,
    string BaselineFingerprint);

public sealed record CompanionDevelopmentApiCapabilityResponse(
    CompanionDevelopmentApiCapabilityField Field,
    CompanionDevelopmentApiDisciplineDomain DisciplineDomain,
    short DisciplineType);

public sealed record CompanionDevelopmentApiObjectiveResponse(
    string Reference,
    string Identity,
    string SemanticVersion,
    IReadOnlyList<CompanionDevelopmentApiTargetResponse> Targets,
    IReadOnlyList<CompanionDevelopmentApiRequirementResponse> HardPrerequisites,
    IReadOnlyList<CompanionDevelopmentApiPreferenceResponse> Preferences,
    string Fingerprint);

public sealed record CompanionDevelopmentApiTargetResponse(
    CompanionDevelopmentApiCapabilityResponse Capability,
    CompanionDevelopmentApiTargetKind Kind,
    short? ExactValue,
    short? MinimumValue,
    short? MaximumValue,
    string? CategoricalValueIdentity);

public sealed record CompanionDevelopmentApiRequirementResponse(
    string Identity,
    CompanionDevelopmentApiRequirementKind Kind,
    CompanionDevelopmentApiCapabilityResponse? Capability,
    string LimitationIdentity,
    string Message);

public sealed record CompanionDevelopmentApiPreferenceResponse(
    string Identity,
    CompanionDevelopmentApiPreferenceKind Kind,
    int Priority,
    string SubjectIdentity,
    string PreferredValueIdentity);

public sealed record CompanionDevelopmentApiGapResponse(
    CompanionDevelopmentApiCapabilityResponse Capability,
    CompanionDevelopmentApiCurrentEvidenceState CurrentState,
    short? CurrentValue,
    short? LastObservedValue,
    CompanionDevelopmentApiTargetKind TargetKind,
    short? TargetValue,
    CompanionDevelopmentApiGapState GapState,
    int? NumericGap,
    string StateLabel,
    string Explanation,
    IReadOnlyList<string> EvidenceReferences,
    IReadOnlyList<string> LimitationIdentities);

public sealed record CompanionDevelopmentApiReadinessResponse(
    CompanionDevelopmentApiPlanOutcome Outcome,
    bool HasVerifiedPlan,
    string Label,
    string Explanation);

public sealed record CompanionDevelopmentApiOpportunityResponse(
    string Reference,
    string Identity,
    string SemanticVersion,
    CompanionDevelopmentApiOpportunityKind Kind,
    CompanionDevelopmentApiContributionResponse Contribution,
    IReadOnlyList<CompanionDevelopmentApiGateResponse> Gates,
    CompanionDevelopmentApiGateState EvaluationState,
    string Fingerprint);

public sealed record CompanionDevelopmentApiContributionResponse(
    CompanionDevelopmentApiCapabilityResponse Capability,
    CompanionDevelopmentApiContributionKind Kind,
    short? NumericValue,
    string? CategoricalValueIdentity);

public sealed record CompanionDevelopmentApiGateResponse(
    string RequirementIdentity,
    CompanionDevelopmentApiRequirementKind Kind,
    CompanionDevelopmentApiGateState State,
    string StateLabel,
    string? LimitationIdentity);

public sealed record CompanionDevelopmentApiPhaseResponse(
    string Reference,
    string Identity,
    int Ordinal,
    bool IsCurrentlyExecutable,
    IReadOnlyList<CompanionDevelopmentApiRequirementResponse> EntryPrerequisites,
    IReadOnlyList<CompanionDevelopmentApiStepResponse> Steps,
    CompanionDevelopmentApiCheckpointResponse RereadCheckpoint,
    string Fingerprint);

public sealed record CompanionDevelopmentApiStepResponse(
    string Reference,
    string Identity,
    CompanionDevelopmentApiCapabilityResponse Capability,
    string OpportunityReference,
    IReadOnlyList<CompanionDevelopmentApiGateResponse> HardRequirements,
    CompanionDevelopmentApiCheckpointResponse ExpectedCheckpoint,
    string LimitationIdentity,
    string Fingerprint);

public sealed record CompanionDevelopmentApiCheckpointResponse(
    string Identity,
    CompanionDevelopmentApiCheckpointKind Kind,
    string Message);

public sealed record CompanionDevelopmentApiAlternativeResponse(
    string Reference,
    string Identity,
    CompanionDevelopmentApiCapabilityResponse Capability,
    string OpportunityReference,
    string ReasonIdentity,
    string Explanation,
    string Fingerprint);

public sealed record CompanionDevelopmentApiConflictResponse(
    CompanionDevelopmentApiConflictKind Kind,
    string FirstObjectiveReference,
    string SecondObjectiveReference,
    string SubjectIdentity,
    string FirstRequirementIdentity,
    string SecondRequirementIdentity,
    IReadOnlyList<string> LimitationIdentities);

public sealed record CompanionDevelopmentApiEvidenceResponse(
    string Reference,
    CompanionDevelopmentApiEvidenceSourceKind SourceKind,
    string SourceIdentity,
    string SourceVersion,
    string RevisionIdentity);

public sealed record CompanionDevelopmentApiLimitationResponse(
    string Identity,
    CompanionDevelopmentApiLimitationKind Kind,
    string Message);

public sealed record CompanionDevelopmentApiBoundsResponse(
    int MaximumOpportunityEvaluations,
    int MaximumPhases,
    int MaximumSteps,
    int MaximumExploredCombinations,
    int MaximumRetainedAlternatives,
    int MaximumElapsedMilliseconds);

public sealed record CompanionDevelopmentApiCoverageResponse(
    int RegisteredOpportunityCount,
    int ExaminedOpportunityCount,
    int EvaluatedOpportunityCount,
    int PhaseCount,
    int StepCount,
    int ExploredCombinationCount,
    int RetainedAlternativeCount,
    CompanionDevelopmentApiTerminator Terminator,
    IReadOnlyList<CompanionDevelopmentApiBoundKind> ReachedBounds,
    [property: Description("Diagnostic only; excluded from semantic fingerprints.")]
    double ElapsedMilliseconds,
    string Fingerprint);

public sealed record CompanionDevelopmentApiWorkCountsResponse(
    int SnapshotReads,
    int SnapshotReuses,
    int ObjectiveResolutions,
    int RegistryResolutions,
    int BaselineConstructions,
    int GapEvaluations,
    int OpportunityEvaluations,
    int Searches,
    int Selections);

public sealed record CompanionDevelopmentApiDiagnosticResponse(
    string Identity,
    CompanionDevelopmentApiDiagnosticSeverity Severity,
    string Message);

public sealed record CompanionDevelopmentApiFingerprintsResponse(
    string Result,
    string Plan,
    string Baseline,
    string Objective,
    string GapAnalysis,
    string Registry,
    string Coverage,
    string? Comparison);
