using System.Collections.Immutable;
using TaiWu.Domain.CombatSnapshots;

namespace TaiWu.Domain.CompleteLoadouts;

public sealed record CompleteLoadoutManualPreparationStep
{
    public CompleteLoadoutManualPreparationStep(
        string code,
        int? skillId = null,
        PracticeDirection? requiredDirection = null,
        IEnumerable<string>? evidenceReferences = null)
    {
        Code = CompleteLoadoutText.Code(code, nameof(code));
        if (skillId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(skillId));
        }

        if (requiredDirection.HasValue)
        {
            _ = CompleteLoadoutText.Defined(
                requiredDirection.Value,
                nameof(requiredDirection));
        }

        if (requiredDirection.HasValue && !skillId.HasValue)
        {
            throw new ArgumentException(
                "A direction preparation step requires a skill identity.",
                nameof(requiredDirection));
        }

        SkillId = skillId;
        RequiredDirection = requiredDirection;
        EvidenceReferences = CompleteLoadoutText.Evidence(
            evidenceReferences,
            nameof(evidenceReferences));
    }

    public string Code { get; }

    public int? SkillId { get; }

    public PracticeDirection? RequiredDirection { get; }

    public ImmutableArray<string> EvidenceReferences { get; }

    internal string IdentityKey => string.Join('|',
        Code,
        SkillId.HasValue
            ? CompleteLoadoutText.Number(SkillId.Value)
            : "NO_SKILL",
        RequiredDirection.HasValue
            ? CompleteLoadoutText.EnumKey(RequiredDirection.Value)
            : "NO_DIRECTION");

    internal string StableKey => string.Join('|',
        IdentityKey,
        string.Join("||", EvidenceReferences));
}

public sealed record CompleteLoadoutExecutionReadiness
{
    private CompleteLoadoutExecutionReadiness(
        CompleteLoadoutExecutionReadinessState state,
        IEnumerable<CompleteLoadoutManualPreparationStep>? preparationSteps)
    {
        State = CompleteLoadoutText.Defined(state, nameof(state));
        PreparationSteps = CompleteLoadoutText.CopyUnique(
            preparationSteps ?? [],
            item => item.IdentityKey,
            "manual preparation step",
            nameof(preparationSteps));
        if ((State
                == CompleteLoadoutExecutionReadinessState
                    .FeasibleAfterManualPreparation)
            != !PreparationSteps.IsEmpty)
        {
            throw new ArgumentException(
                "Only feasible-after-preparation readiness requires manual steps.",
                nameof(preparationSteps));
        }

        EffectsAvailableNow =
            State == CompleteLoadoutExecutionReadinessState.ReadyNow;
        Fingerprint = CompleteLoadoutText.Fingerprint(StableKey);
    }

    public CompleteLoadoutExecutionReadinessState State { get; }

    public ImmutableArray<CompleteLoadoutManualPreparationStep> PreparationSteps
    { get; }

    public bool EffectsAvailableNow { get; }

    public string Fingerprint { get; }

    public bool Equals(CompleteLoadoutExecutionReadiness? other) =>
        other is not null
        && string.Equals(
            Fingerprint,
            other.Fingerprint,
            StringComparison.Ordinal);

    public override int GetHashCode() =>
        StringComparer.Ordinal.GetHashCode(Fingerprint);

    public static CompleteLoadoutExecutionReadiness ReadyNow() => new(
        CompleteLoadoutExecutionReadinessState.ReadyNow,
        []);

    public static CompleteLoadoutExecutionReadiness AfterPreparation(
        IEnumerable<CompleteLoadoutManualPreparationStep> steps) => new(
            CompleteLoadoutExecutionReadinessState
                .FeasibleAfterManualPreparation,
            steps);

    public static CompleteLoadoutExecutionReadiness NotFeasible() => new(
        CompleteLoadoutExecutionReadinessState.NotFeasible,
        []);

    internal string StableKey => string.Join('|',
        "COMPLETE_LOADOUT_READINESS_V1",
        CompleteLoadoutText.EnumKey(State),
        EffectsAvailableNow ? "EFFECTS_NOW" : "EFFECTS_NOT_NOW",
        string.Join("||", PreparationSteps.Select(item => item.StableKey)));
}

public sealed record CompleteLoadoutSearchCompleteness
{
    private CompleteLoadoutSearchCompleteness(
        CompleteLoadoutSearchCompletenessState state,
        string? reasonCode)
    {
        State = CompleteLoadoutText.Defined(state, nameof(state));
        if ((State == CompleteLoadoutSearchCompletenessState.Exhaustive)
            == (reasonCode is not null))
        {
            throw new ArgumentException(
                "Only a non-exhaustive search carries a termination reason.",
                nameof(reasonCode));
        }

        ReasonCode = reasonCode is null
            ? null
            : CompleteLoadoutText.Code(reasonCode, nameof(reasonCode));
        Fingerprint = CompleteLoadoutText.Fingerprint(StableKey);
    }

    public CompleteLoadoutSearchCompletenessState State { get; }

    public string? ReasonCode { get; }

    public string Fingerprint { get; }

    public bool Equals(CompleteLoadoutSearchCompleteness? other) =>
        other is not null
        && string.Equals(
            Fingerprint,
            other.Fingerprint,
            StringComparison.Ordinal);

    public override int GetHashCode() =>
        StringComparer.Ordinal.GetHashCode(Fingerprint);

    public bool IsExhaustive =>
        State == CompleteLoadoutSearchCompletenessState.Exhaustive;

    public static CompleteLoadoutSearchCompleteness Exhaustive() => new(
        CompleteLoadoutSearchCompletenessState.Exhaustive,
        null);

    public static CompleteLoadoutSearchCompleteness Bounded(
        string reasonCode) => new(
            CompleteLoadoutSearchCompletenessState.Bounded,
            reasonCode);

    public static CompleteLoadoutSearchCompleteness Cancelled() => new(
        CompleteLoadoutSearchCompletenessState.Cancelled,
        "CANCELLED");

    internal string StableKey => string.Join(':',
        CompleteLoadoutText.EnumKey(State),
        ReasonCode ?? "NO_REASON");
}

public sealed record CompleteLoadoutResult
{
    public CompleteLoadoutResult(
        CompleteLoadoutReference reference,
        CompleteLoadoutReferenceFeasibility exactFeasibility,
        CompleteLoadoutSelectionMode selectionMode,
        CompleteLoadoutExecutionReadiness executionReadiness,
        CompleteSelectedLoadout? selectedLoadout,
        IEnumerable<CompleteLoadoutDeviation> deviations,
        CompleteLoadoutSearchCompleteness searchCompleteness)
    {
        Reference = reference
            ?? throw new ArgumentNullException(nameof(reference));
        ExactFeasibility = exactFeasibility
            ?? throw new ArgumentNullException(nameof(exactFeasibility));
        if (!string.Equals(
                Reference.Fingerprint,
                ExactFeasibility.ReferenceFingerprint,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Exact feasibility must belong to the supplied reference.",
                nameof(exactFeasibility));
        }

        SelectionMode = CompleteLoadoutText.Defined(
            selectionMode,
            nameof(selectionMode));
        ExecutionReadiness = executionReadiness
            ?? throw new ArgumentNullException(nameof(executionReadiness));
        SelectedLoadout = selectedLoadout;
        Deviations = CompleteLoadoutText.CopyUnique(
            deviations,
            item => item.IdentityKey,
            "loadout deviation",
            nameof(deviations));
        SearchCompleteness = searchCompleteness
            ?? throw new ArgumentNullException(nameof(searchCompleteness));
        ValidateMembership();
        ValidateMode();
        Fingerprint = CompleteLoadoutText.Fingerprint(SemanticKey);
    }

    public CompleteLoadoutReference Reference { get; }

    public CompleteLoadoutReferenceFeasibility ExactFeasibility { get; }

    public CompleteLoadoutSelectionMode SelectionMode { get; }

    public CompleteLoadoutExecutionReadiness ExecutionReadiness { get; }

    public CompleteSelectedLoadout? SelectedLoadout { get; }

    public ImmutableArray<CompleteLoadoutDeviation> Deviations { get; }

    public CompleteLoadoutSearchCompleteness SearchCompleteness { get; }

    public string Fingerprint { get; }

    public bool Equals(CompleteLoadoutResult? other) =>
        other is not null
        && string.Equals(
            Fingerprint,
            other.Fingerprint,
            StringComparison.Ordinal);

    public override int GetHashCode() =>
        StringComparer.Ordinal.GetHashCode(Fingerprint);

    internal string SemanticKey => string.Join('\n',
        "COMPLETE_LOADOUT_RESULT_V1",
        Reference.Fingerprint,
        ExactFeasibility.Fingerprint,
        CompleteLoadoutText.EnumKey(SelectionMode),
        ExecutionReadiness.Fingerprint,
        SelectedLoadout?.Fingerprint ?? "NO_SELECTED_LOADOUT",
        SearchCompleteness.Fingerprint,
        string.Join("\n", Deviations.Select(item => item.StableKey)));

    private void ValidateMembership()
    {
        var referencedSkillIds = ExactFeasibility.Facts
            .SelectMany(item => item.AffectedReferenceSkillIds)
            .ToHashSet();
        if (referencedSkillIds.Any(skillId => Reference.Items.All(
                referenceItem => referenceItem.SkillId != skillId)))
        {
            throw new ArgumentException(
                "Exact feasibility references a skill outside the objective.",
                nameof(ExactFeasibility));
        }

        foreach (var deviation in Deviations)
        {
            if (deviation.ReferenceItem is not null)
            {
                var referenceItem = Reference.Items.SingleOrDefault(item =>
                    item.SkillId == deviation.ReferenceItem.SkillId
                    && item.Category == deviation.ReferenceItem.Category);
                if (referenceItem is null
                    || !string.Equals(
                        referenceItem.StableKey,
                        deviation.ReferenceItem.StableKey,
                        StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        "A deviation references a skill outside or inconsistent with the objective.",
                        nameof(Deviations));
                }
            }

            if (deviation.SelectedSkill is not null)
            {
                var selectedSkill = SelectedLoadout?.Skills.SingleOrDefault(
                    item => item.SkillId == deviation.SelectedSkill.SkillId
                        && item.Category == deviation.SelectedSkill.Category);
                if (selectedSkill is null
                    || !string.Equals(
                        selectedSkill.StableKey,
                        deviation.SelectedSkill.StableKey,
                        StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        "A deviation references a skill outside or inconsistent with the selected loadout.",
                        nameof(Deviations));
                }
            }
        }
    }

    private void ValidateMode()
    {
        switch (SelectionMode)
        {
            case CompleteLoadoutSelectionMode.ExactReference:
                if (SelectedLoadout is null
                    || ExactFeasibility.OverallStatus
                        != CompleteLoadoutFeasibilityStatus.Satisfied
                    || ExecutionReadiness.State
                        == CompleteLoadoutExecutionReadinessState.NotFeasible
                    || Deviations.Length != Reference.Items.Length
                    || Deviations.Any(item => item.Kind
                        != CompleteLoadoutDeviationKind.ExactMatch))
                {
                    throw new ArgumentException(
                        "Exact-reference selection requires a feasible selected loadout and one exact match per reference item.");
                }

                ValidateExactSelection();
                break;

            case CompleteLoadoutSelectionMode.ClosestFeasible:
                if (SelectedLoadout is null
                    || ExactFeasibility.OverallStatus
                        == CompleteLoadoutFeasibilityStatus.Satisfied
                    || ExecutionReadiness.State
                        == CompleteLoadoutExecutionReadinessState.NotFeasible
                    || Deviations.IsEmpty
                    || Deviations.All(item => item.Kind
                        == CompleteLoadoutDeviationKind.ExactMatch))
                {
                    throw new ArgumentException(
                        "Closest-feasible selection requires a non-exact feasible loadout and a material deviation.");
                }

                break;

            case CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout:
                if (SelectedLoadout is not null
                    || ExactFeasibility.OverallStatus
                        == CompleteLoadoutFeasibilityStatus.Satisfied
                    || ExecutionReadiness.State
                        != CompleteLoadoutExecutionReadinessState.NotFeasible
                    || Deviations.Any(item => item.SelectedSkill is not null))
                {
                    throw new ArgumentException(
                        "No-feasible selection cannot contain a selected loadout, selected-skill deviation, or executable readiness.");
                }

                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(SelectionMode));
        }

        if (Reference.PreparationHorizon
                == CompleteLoadoutPreparationHorizon.ReadyNowOnly
            && ExecutionReadiness.State
                == CompleteLoadoutExecutionReadinessState
                    .FeasibleAfterManualPreparation)
        {
            throw new ArgumentException(
                "A ready-now-only reference cannot select preparation-dependent readiness.");
        }
    }

    private void ValidateExactSelection()
    {
        var selected = SelectedLoadout!;
        if (selected.Skills.Length != Reference.Items.Length)
        {
            throw new ArgumentException(
                "An exact selection must contain every and only reference skill.",
                nameof(SelectedLoadout));
        }

        foreach (var expected in Reference.Items)
        {
            var actual = selected.Skills.SingleOrDefault(item =>
                item.SkillId == expected.SkillId
                && item.Category == expected.Category)
                ?? throw new ArgumentException(
                    "An exact selection is missing a reference skill.",
                    nameof(SelectedLoadout));
            if (!expected.Direction.Matches(actual.Direction)
                || expected.EffectiveCost.State
                    == CompleteLoadoutEffectiveCostState.Known
                && expected.EffectiveCost.Value != actual.EffectiveCost)
            {
                throw new ArgumentException(
                    "An exact selection violates a direction or known cost expectation.",
                    nameof(SelectedLoadout));
            }
        }

        foreach (var category in Reference.Categories)
        {
            if (category.DisplayedBudget.State
                != CompleteLoadoutBudgetTargetState.Known)
            {
                continue;
            }

            var actual = selected.DerivedBudgets[category.Category];
            if (!actual.Used.IsAvailable
                || category.DisplayedBudget.Used != actual.Used.Value
                || category.DisplayedBudget.Capacity != actual.Capacity)
            {
                throw new ArgumentException(
                    "An exact selection violates a known category budget target.",
                    nameof(SelectedLoadout));
            }
        }

        if (Reference.UniversalTarget.State
                == CompleteLoadoutUniversalTargetState.Known
            && Reference.UniversalTarget.Allocation
                != selected.UniversalAllocation)
        {
            throw new ArgumentException(
                "An exact selection violates the known universal allocation target.",
                nameof(SelectedLoadout));
        }

        if (Deviations.Select(item => item.ReferenceItem!.SkillId)
                .Order()
                .SequenceEqual(Reference.Items.Select(item => item.SkillId)
                    .Order())
            is false)
        {
            throw new ArgumentException(
                "Exact-match deviations must cover every reference item exactly once.",
                nameof(Deviations));
        }
    }
}
