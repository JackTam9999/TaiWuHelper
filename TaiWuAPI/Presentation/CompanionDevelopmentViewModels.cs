using TaiWuAPI.Contracts.CompanionDevelopment;

namespace TaiWuAPI.Presentation;

public sealed record CompanionDevelopmentCandidateOptionViewModel(
    int CharacterId,
    string Name,
    string Context);

public sealed record CompanionDevelopmentResultViewModel(
    CompanionDevelopmentApiStatus Status,
    CompanionDevelopmentApiPlanOutcome Outcome,
    string CandidateName,
    string DisciplineName,
    string ObjectiveLabel,
    string OutcomeLabel,
    string OutcomeExplanation,
    string SnapshotLabel,
    bool IsPartial,
    bool HasVerifiedPlan,
    IReadOnlyList<CompanionDevelopmentGapViewModel> Gaps,
    IReadOnlyList<CompanionDevelopmentPhaseViewModel> Phases,
    IReadOnlyList<CompanionDevelopmentOpportunityViewModel> Opportunities,
    IReadOnlyList<CompanionDevelopmentAlternativeViewModel> Alternatives,
    IReadOnlyList<CompanionDevelopmentConflictViewModel> Conflicts,
    IReadOnlyList<string> Evidence,
    IReadOnlyList<string> Limitations,
    CompanionDevelopmentBoundsViewModel Bounds,
    IReadOnlyList<string> Diagnostics);

public sealed record CompanionDevelopmentGapViewModel(
    string CapabilityLabel,
    string CurrentLabel,
    string CurrentStateLabel,
    string TargetLabel,
    string GapLabel,
    string GapStateLabel,
    string Explanation,
    IReadOnlyList<string> Evidence,
    IReadOnlyList<string> Limitations);

public sealed record CompanionDevelopmentPhaseViewModel(
    int Ordinal,
    string Label,
    bool IsNext,
    bool IsCurrentlyExecutable,
    IReadOnlyList<string> Prerequisites,
    IReadOnlyList<CompanionDevelopmentStepViewModel> Steps,
    string RefreshCheckpoint);

public sealed record CompanionDevelopmentStepViewModel(
    string Label,
    string OpportunityLabel,
    string Contribution,
    string AffectedGap,
    IReadOnlyList<string> Prerequisites,
    string ExpectedCheckpoint,
    string Limitation);

public sealed record CompanionDevelopmentOpportunityViewModel(
    string Label,
    string Contribution,
    string StateLabel,
    IReadOnlyList<string> Requirements);

public sealed record CompanionDevelopmentAlternativeViewModel(
    string Label,
    string OpportunityLabel,
    string AffectedGap,
    string Explanation);

public sealed record CompanionDevelopmentConflictViewModel(
    string Label,
    string Explanation,
    IReadOnlyList<string> Limitations);

public sealed record CompanionDevelopmentBoundsViewModel(
    string OpportunityLimit,
    string PhaseLimit,
    string StepLimit,
    string CombinationLimit,
    string AlternativeLimit,
    string ElapsedLimit,
    string Coverage,
    string Terminator);

public sealed record CompanionDevelopmentNoticeViewModel(
    string Title,
    string Message,
    bool CanRetry);
