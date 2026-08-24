using System.Collections.Immutable;

namespace TaiWu.Domain.CompleteLoadouts;

public sealed record CompleteLoadoutCandidateRank
{
    internal CompleteLoadoutCandidateRank(
        string candidateFingerprint,
        int exactSkillDirectionMatchCount,
        int omissionCount,
        int replacementCount,
        int directionChangeCount,
        int effectiveCostChangeCount,
        int categoryBudgetChangeCount,
        int universalAllocationChangeCount,
        int selectedExtraCount,
        int unresolvedEvidenceCount,
        int readinessOrder,
        int verifiedDistinctTacticalRoleCount,
        int verifiedMarginalCapacityValue,
        int manualChangeCount,
        string semanticTieBreak)
    {
        CandidateFingerprint = CompleteLoadoutText.ValidateFingerprint(
            candidateFingerprint,
            nameof(candidateFingerprint));
        ExactSkillDirectionMatchCount = NonNegative(
            exactSkillDirectionMatchCount,
            nameof(exactSkillDirectionMatchCount));
        OmissionCount = NonNegative(omissionCount, nameof(omissionCount));
        ReplacementCount = NonNegative(
            replacementCount,
            nameof(replacementCount));
        DirectionChangeCount = NonNegative(
            directionChangeCount,
            nameof(directionChangeCount));
        EffectiveCostChangeCount = NonNegative(
            effectiveCostChangeCount,
            nameof(effectiveCostChangeCount));
        CategoryBudgetChangeCount = NonNegative(
            categoryBudgetChangeCount,
            nameof(categoryBudgetChangeCount));
        UniversalAllocationChangeCount = NonNegative(
            universalAllocationChangeCount,
            nameof(universalAllocationChangeCount));
        SelectedExtraCount = NonNegative(
            selectedExtraCount,
            nameof(selectedExtraCount));
        UnresolvedEvidenceCount = NonNegative(
            unresolvedEvidenceCount,
            nameof(unresolvedEvidenceCount));
        if (readinessOrder is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(readinessOrder));
        }

        ReadinessOrder = readinessOrder;
        VerifiedDistinctTacticalRoleCount = NonNegative(
            verifiedDistinctTacticalRoleCount,
            nameof(verifiedDistinctTacticalRoleCount));
        VerifiedMarginalCapacityValue = NonNegative(
            verifiedMarginalCapacityValue,
            nameof(verifiedMarginalCapacityValue));
        ManualChangeCount = NonNegative(
            manualChangeCount,
            nameof(manualChangeCount));
        SemanticTieBreak = CompleteLoadoutText.ValidateFingerprint(
            semanticTieBreak,
            nameof(semanticTieBreak));
        Fingerprint = CompleteLoadoutText.Fingerprint(StableKey);
    }

    public string CandidateFingerprint { get; }

    public int ExactSkillDirectionMatchCount { get; }

    public int OmissionCount { get; }

    public int ReplacementCount { get; }

    public int DirectionChangeCount { get; }

    public int EffectiveCostChangeCount { get; }

    public int CategoryBudgetChangeCount { get; }

    public int UniversalAllocationChangeCount { get; }

    public int SelectedExtraCount { get; }

    public int UnresolvedEvidenceCount { get; }

    public int ReadinessOrder { get; }

    public int VerifiedDistinctTacticalRoleCount { get; }

    public int VerifiedMarginalCapacityValue { get; }

    public int ManualChangeCount { get; }

    public string SemanticTieBreak { get; }

    public string Fingerprint { get; }

    internal string StableKey => string.Join('|',
        CandidateFingerprint,
        CompleteLoadoutText.Number(ExactSkillDirectionMatchCount),
        CompleteLoadoutText.Number(OmissionCount),
        CompleteLoadoutText.Number(ReplacementCount),
        CompleteLoadoutText.Number(DirectionChangeCount),
        CompleteLoadoutText.Number(EffectiveCostChangeCount),
        CompleteLoadoutText.Number(CategoryBudgetChangeCount),
        CompleteLoadoutText.Number(UniversalAllocationChangeCount),
        CompleteLoadoutText.Number(SelectedExtraCount),
        CompleteLoadoutText.Number(UnresolvedEvidenceCount),
        CompleteLoadoutText.Number(ReadinessOrder),
        CompleteLoadoutText.Number(VerifiedDistinctTacticalRoleCount),
        CompleteLoadoutText.Number(VerifiedMarginalCapacityValue),
        CompleteLoadoutText.Number(ManualChangeCount),
        SemanticTieBreak);

    private static int NonNegative(int value, string parameterName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }

        return value;
    }
}

public sealed record CompleteLoadoutSelectionEvaluation
{
    internal CompleteLoadoutSelectionEvaluation(
        CompleteLoadoutResult result,
        IEnumerable<CompleteLoadoutCandidateRank> candidateRanks,
        string? selectedCandidateFingerprint,
        string? earliestFailedInvariantCode)
    {
        Result = result ?? throw new ArgumentNullException(nameof(result));
        ArgumentNullException.ThrowIfNull(candidateRanks);
        var ranks = candidateRanks.ToImmutableArray();
        if (ranks.Any(item => item is null)
            || ranks.GroupBy(
                    item => item.CandidateFingerprint,
                    StringComparer.Ordinal)
                .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Candidate ranks must be non-null and unique in comparison order.",
                nameof(candidateRanks));
        }

        CandidateRanks = ranks;
        SelectedCandidateFingerprint = selectedCandidateFingerprint is null
            ? null
            : CompleteLoadoutText.ValidateFingerprint(
                selectedCandidateFingerprint,
                nameof(selectedCandidateFingerprint));
        EarliestFailedInvariantCode = earliestFailedInvariantCode is null
            ? null
            : CompleteLoadoutText.Code(
                earliestFailedInvariantCode,
                nameof(earliestFailedInvariantCode));
        if ((Result.SelectedLoadout is not null)
                != (SelectedCandidateFingerprint is not null)
            || SelectedCandidateFingerprint is not null
            && CandidateRanks.All(rank => !string.Equals(
                rank.CandidateFingerprint,
                SelectedCandidateFingerprint,
                StringComparison.Ordinal))
            || (Result.SelectionMode
                    == CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout)
                != (EarliestFailedInvariantCode is not null))
        {
            throw new ArgumentException(
                "Selection diagnostics must match the authoritative result.");
        }

        IsClosestFoundWithinBounds = Result.SelectionMode
                == CompleteLoadoutSelectionMode.ClosestFeasible
            && !Result.SearchCompleteness.IsExhaustive;
        Fingerprint = CompleteLoadoutText.Fingerprint(SemanticKey);
    }

    public CompleteLoadoutResult Result { get; }

    public ImmutableArray<CompleteLoadoutCandidateRank> CandidateRanks
    { get; }

    public string? SelectedCandidateFingerprint { get; }

    public string? EarliestFailedInvariantCode { get; }

    public bool IsClosestFoundWithinBounds { get; }

    public string Fingerprint { get; }

    public bool Equals(CompleteLoadoutSelectionEvaluation? other) =>
        other is not null
        && string.Equals(
            Fingerprint,
            other.Fingerprint,
            StringComparison.Ordinal);

    public override int GetHashCode() =>
        StringComparer.Ordinal.GetHashCode(Fingerprint);

    internal string SemanticKey => string.Join('\n',
        "COMPLETE_LOADOUT_SELECTION_EVALUATION_V1",
        Result.Fingerprint,
        SelectedCandidateFingerprint ?? "NO_SELECTED_CANDIDATE",
        EarliestFailedInvariantCode ?? "NO_FAILED_INVARIANT",
        IsClosestFoundWithinBounds
            ? "CLOSEST_FOUND_WITHIN_BOUNDS"
            : "NO_BOUNDED_CLOSEST_CLAIM",
        string.Join("\n", CandidateRanks.Select(item => item.StableKey)));
}
