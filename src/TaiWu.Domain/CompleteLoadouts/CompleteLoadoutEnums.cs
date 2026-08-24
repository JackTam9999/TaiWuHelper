namespace TaiWu.Domain.CompleteLoadouts;

public enum CompleteLoadoutReferenceSourceKind
{
    VerifiedTargetObjective,
    ApiRequestObjective,
    SanitizedScenarioFixture
}

public enum CompleteLoadoutPreparationHorizon
{
    ReadyNowOnly,
    VerifiedManualPreparation
}

public enum CompleteLoadoutCategoryRequirement
{
    Required,
    Optional
}

public enum CompleteLoadoutDirectionRequirementState
{
    Exact,
    AnyVerified,
    Unknown
}

public enum CompleteLoadoutEffectiveCostState
{
    Known,
    Unknown
}

public enum CompleteLoadoutBudgetTargetState
{
    Known,
    Unavailable
}

public enum CompleteLoadoutUniversalTargetState
{
    Known,
    Unavailable
}

public enum CompleteLoadoutRoleIntentKind
{
    Tactical,
    CategoryCapacity,
    UniversalCapacity,
    ReferenceParityOnly
}

public enum CompleteLoadoutFeasibilityStatus
{
    Satisfied,
    Unsatisfied,
    Unknown,
    Unsupported,
    Conflicting
}

public enum CompleteLoadoutHardGateKind
{
    SupportedSourceVersion,
    StableIdentity,
    Ownership,
    Category,
    Mastery,
    Breakthrough,
    Direction,
    RawEffect,
    TacticalRole,
    RuleEvidence,
    ExecutionRequirements,
    InnerPowerBacklash,
    ActiveRole,
    EffectiveCost,
    LegendaryCost,
    InnerPowerContribution,
    UniversalSlots,
    CategoryCapacity
}

public enum CompleteLoadoutFeasibilityLimitationKind
{
    None,
    CurrentState,
    ManualPreparation,
    MissingEvidence,
    UnsupportedEvidence,
    ConflictingEvidence,
    VerifiedRuleLimitation
}

public enum CompleteLoadoutDeviationKind
{
    ExactMatch,
    DirectionChange,
    Replacement,
    Omission,
    SelectedExtra,
    EffectiveCostChange,
    UniversalAllocationChange,
    CategoryCapacityChange,
    UnresolvedEvidence
}

public enum CompleteLoadoutSelectionMode
{
    ExactReference,
    ClosestFeasible,
    NoFeasibleCompleteLoadout
}

public enum CompleteLoadoutExecutionReadinessState
{
    ReadyNow,
    FeasibleAfterManualPreparation,
    NotFeasible
}

public enum CompleteLoadoutSearchCompletenessState
{
    Exhaustive,
    Bounded,
    Cancelled
}

public enum CompleteLoadoutActiveRoleKind
{
    Defense,
    Agility
}

public enum CompleteLoadoutActiveRoleChoiceState
{
    None,
    Selected
}

public enum CompleteLoadoutCandidateAdmissionKind
{
    ExactReferenceParity,
    ReferenceDirectionVariant,
    TacticalRoleSubstitution,
    ContributionEquivalentInnerPower,
    CurrentBaselineRetention
}

public enum CompleteLoadoutSearchPhase
{
    ExactReference,
    DeterministicVariant,
    GeneralSearch
}

public enum CompleteLoadoutPruningRuleKind
{
    DuplicateIdentity,
    DominatedRoleAndContribution
}

public enum CompleteLoadoutSearchTerminationKind
{
    ReferenceItemLimit,
    DeterministicVariantLimit,
    OptionLimit,
    CombinationLimit,
    ElapsedLimit,
    ResultLimit,
    Cancelled
}
