using System.Collections.Immutable;
using TaiWu.Domain.CombatSnapshots;

namespace TaiWu.Domain.CompleteLoadouts;

public static class CompleteLoadoutSelector
{
    private const string ReferenceEvidence = "COMPLETE_LOADOUT_REFERENCE";
    private const string SearchEvidence = "COMPLETE_LOADOUT_SEARCH";

    public static CompleteLoadoutSelectionEvaluation Select(
        CompleteLoadoutReference reference,
        CompleteLoadoutSearchResult search,
        PlayerCombatSnapshot player)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(player);
        if (!string.Equals(
                reference.Fingerprint,
                search.ReferenceFingerprint,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Selection requires the search result for this exact reference.",
                nameof(search));
        }

        var exactFeasibility = ExactFeasibility(reference, search);
        var analyses = search.Candidates
            .Select(candidate => Analyze(
                reference,
                candidate,
                player,
                search))
            .OrderBy(item => item, CandidateAnalysisComparer.Instance)
            .ToArray();
        if (exactFeasibility.OverallStatus
            == CompleteLoadoutFeasibilityStatus.Satisfied)
        {
            var exact = analyses.FirstOrDefault(item =>
                IsExact(reference, item));
            if (exact is null)
            {
                throw new InvalidOperationException(
                    "A satisfied exact evaluation must retain its exact candidate.");
            }

            var result = new CompleteLoadoutResult(
                reference,
                exactFeasibility,
                CompleteLoadoutSelectionMode.ExactReference,
                exact.Candidate.ExecutionReadiness,
                exact.Candidate.Loadout,
                exact.Deviations,
                search.SearchCompleteness);
            return Evaluation(result, analyses, exact, null);
        }

        if (analyses.Length > 0)
        {
            var selected = analyses[0];
            var result = new CompleteLoadoutResult(
                reference,
                exactFeasibility,
                CompleteLoadoutSelectionMode.ClosestFeasible,
                selected.Candidate.ExecutionReadiness,
                selected.Candidate.Loadout,
                selected.Deviations,
                search.SearchCompleteness);
            return Evaluation(result, analyses, selected, null);
        }

        var failure = EarliestFailure(reference, exactFeasibility);
        var noFeasible = new CompleteLoadoutResult(
            reference,
            exactFeasibility,
            CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout,
            CompleteLoadoutExecutionReadiness.NotFeasible(),
            null,
            [failure.Deviation],
            search.SearchCompleteness);
        return Evaluation(
            noFeasible,
            analyses,
            selected: null,
            failure.Code);
    }

    private static CompleteLoadoutSelectionEvaluation Evaluation(
        CompleteLoadoutResult result,
        IEnumerable<CandidateAnalysis> analyses,
        CandidateAnalysis? selected,
        string? earliestFailure) => new(
        result,
        analyses.Select(item => item.Rank),
        selected?.Candidate.Fingerprint,
        earliestFailure);

    private static CompleteLoadoutReferenceFeasibility ExactFeasibility(
        CompleteLoadoutReference reference,
        CompleteLoadoutSearchResult search)
    {
        if (search.ExactEvaluation is not null)
        {
            return search.ExactEvaluation.Feasibility;
        }

        var termination = search.Coverage.Terminations.FirstOrDefault();
        var code = termination switch
        {
            CompleteLoadoutSearchTerminationKind.ReferenceItemLimit =>
                "EXACT_REFERENCE_ITEM_LIMIT",
            CompleteLoadoutSearchTerminationKind.ElapsedLimit =>
                "EXACT_REFERENCE_ELAPSED_LIMIT",
            CompleteLoadoutSearchTerminationKind.Cancelled =>
                "EXACT_REFERENCE_CANCELLED",
            _ => "EXACT_REFERENCE_NOT_EVALUATED"
        };
        var status = termination
                == CompleteLoadoutSearchTerminationKind.ReferenceItemLimit
            ? CompleteLoadoutFeasibilityStatus.Unsupported
            : CompleteLoadoutFeasibilityStatus.Unknown;
        return new CompleteLoadoutReferenceFeasibility(
            reference.Fingerprint,
            [new CompleteLoadoutFeasibilityFact(
                code,
                status,
                gateKind: CompleteLoadoutHardGateKind.StableIdentity,
                evidenceReferences: [SearchEvidence],
                affectedReferenceSkillIds: reference.Items.Select(item =>
                    item.SkillId))]);
    }

    private static CandidateAnalysis Analyze(
        CompleteLoadoutReference reference,
        CompleteLoadoutSearchCandidate candidate,
        PlayerCombatSnapshot player,
        CompleteLoadoutSearchResult search)
    {
        var deviations = CompileDeviations(
            reference,
            candidate,
            player,
            search);
        var rank = new CompleteLoadoutCandidateRank(
            candidate.Fingerprint,
            deviations.Count(item => item.Kind
                == CompleteLoadoutDeviationKind.ExactMatch),
            deviations.Count(item => item.Kind
                == CompleteLoadoutDeviationKind.Omission),
            deviations.Count(item => item.Kind
                == CompleteLoadoutDeviationKind.Replacement),
            deviations.Count(item => item.Kind
                == CompleteLoadoutDeviationKind.DirectionChange),
            deviations.Count(item => item.Kind
                == CompleteLoadoutDeviationKind.EffectiveCostChange),
            deviations.Count(item => item.Kind
                == CompleteLoadoutDeviationKind.CategoryCapacityChange),
            deviations.Count(item => item.Kind
                == CompleteLoadoutDeviationKind.UniversalAllocationChange),
            deviations.Count(item => item.Kind
                == CompleteLoadoutDeviationKind.SelectedExtra),
            deviations.Count(item => item.Kind
                == CompleteLoadoutDeviationKind.UnresolvedEvidence),
            candidate.ExecutionReadiness.State
                == CompleteLoadoutExecutionReadinessState.ReadyNow ? 0 : 1,
            candidate.Loadout.TacticalCoverage.Count(item =>
                item.Status == CompleteLoadoutFeasibilityStatus.Satisfied),
            verifiedMarginalCapacityValue: 0,
            ManualChangeCount(candidate.Loadout, player),
            candidate.Loadout.Fingerprint);
        return new CandidateAnalysis(candidate, deviations, rank);
    }

    private static ImmutableArray<CompleteLoadoutDeviation> CompileDeviations(
        CompleteLoadoutReference reference,
        CompleteLoadoutSearchCandidate candidate,
        PlayerCombatSnapshot player,
        CompleteLoadoutSearchResult search)
    {
        List<CompleteLoadoutDeviation> deviations = [];
        var remainingSelected = candidate.Loadout.Skills.ToDictionary(
            item => item.SkillId);
        var admissions = candidate.Admissions.ToDictionary(
            item => item.SkillId);
        List<CompleteLoadoutReferenceItem> unmatched = [];
        foreach (var item in reference.Items)
        {
            if (!remainingSelected.Remove(item.SkillId, out var selected))
            {
                unmatched.Add(item);
                continue;
            }

            deviations.Add(SameIdentityDeviation(
                item,
                selected,
                admissions[selected.SkillId]));
        }

        foreach (var item in unmatched
            .OrderBy(ReplacementReferenceOrder)
            .ThenBy(value => value.Category)
            .ThenBy(value => value.SkillId))
        {
            var replacements = remainingSelected.Values
                .Where(selected => selected.Category == item.Category)
                .Select(selected => new
                {
                    Selected = selected,
                    Compatibility = ReplacementCompatibility(
                        item,
                        selected,
                        admissions[selected.SkillId],
                        player,
                        search)
                })
                .Where(value => value.Compatibility < int.MaxValue)
                .OrderBy(value => value.Compatibility)
                .ThenBy(value => value.Selected.SkillId)
                .ToArray();
            var match = replacements.FirstOrDefault();
            var replacement = match?.Selected;
            if (replacement is null)
            {
                deviations.Add(CompleteLoadoutDeviation.Omission(
                    item,
                    "NO_FEASIBLE_REFERENCE_ITEM",
                    [ReferenceEvidence, SearchEvidence]));
                continue;
            }

            var admission = admissions[replacement.SkillId];
            deviations.Add(CompleteLoadoutDeviation.Replacement(
                item,
                replacement,
                ReplacementReason(match!.Compatibility),
                admission.EvidenceReferences));
            remainingSelected.Remove(replacement.SkillId);
        }

        foreach (var extra in remainingSelected.Values.OrderBy(item =>
            item.Category).ThenBy(item => item.SkillId))
        {
            var admission = admissions[extra.SkillId];
            deviations.Add(CompleteLoadoutDeviation.SelectedExtra(
                extra,
                ExtraReason(admission),
                admission.EvidenceReferences));
        }

        AddBudgetDeviations(reference, candidate.Loadout, deviations);
        AddUniversalDeviation(reference, candidate.Loadout, deviations);
        return CompleteLoadoutText.CopyUnique(
            deviations,
            item => item.IdentityKey,
            "compiled deviation",
            nameof(candidate));
    }

    private static CompleteLoadoutDeviation SameIdentityDeviation(
        CompleteLoadoutReferenceItem reference,
        CompleteLoadoutSelectedSkill selected,
        CompleteLoadoutCandidateAdmission admission)
    {
        if (reference.Direction.State
            == CompleteLoadoutDirectionRequirementState.Unknown)
        {
            return CompleteLoadoutDeviation.UnresolvedEvidence(
                CompleteLoadoutFeasibilityStatus.Unknown,
                "REFERENCE_DIRECTION_UNKNOWN",
                referenceItem: reference,
                evidenceReferences: [ReferenceEvidence]);
        }

        if (reference.EffectiveCost.State
            == CompleteLoadoutEffectiveCostState.Unknown)
        {
            return CompleteLoadoutDeviation.UnresolvedEvidence(
                CompleteLoadoutFeasibilityStatus.Unknown,
                "REFERENCE_EFFECTIVE_COST_UNKNOWN",
                referenceItem: reference,
                evidenceReferences: [ReferenceEvidence]);
        }

        if (!reference.Direction.Matches(selected.Direction))
        {
            var costChanged = reference.EffectiveCost.Value
                != selected.EffectiveCost;
            return CompleteLoadoutDeviation.DirectionChange(
                reference,
                selected,
                costChanged
                    ? "DIRECTION_AND_EFFECTIVE_COST_CHANGED"
                    : "DIRECTION_CHANGED",
                admission.EvidenceReferences);
        }

        if (reference.EffectiveCost.Value != selected.EffectiveCost)
        {
            return CompleteLoadoutDeviation.EffectiveCostChange(
                reference,
                selected,
                "EFFECTIVE_COST_CHANGED",
                admission.EvidenceReferences);
        }

        return CompleteLoadoutDeviation.ExactMatch(
            reference,
            selected,
            admission.EvidenceReferences);
    }

    private static void AddBudgetDeviations(
        CompleteLoadoutReference reference,
        CompleteSelectedLoadout selected,
        ICollection<CompleteLoadoutDeviation> deviations)
    {
        foreach (var objective in reference.Categories)
        {
            if (objective.DisplayedBudget.State
                != CompleteLoadoutBudgetTargetState.Known)
            {
                deviations.Add(CompleteLoadoutDeviation.UnresolvedEvidence(
                    CompleteLoadoutFeasibilityStatus.Unknown,
                    "REFERENCE_CATEGORY_BUDGET_UNKNOWN",
                    objective.Category,
                    evidenceReferences: [ReferenceEvidence]));
                continue;
            }

            var budget = selected.DerivedBudgets[objective.Category];
            if (!budget.Used.IsAvailable
                || budget.Used.Value != objective.DisplayedBudget.Used
                || budget.Capacity != objective.DisplayedBudget.Capacity)
            {
                deviations.Add(
                    CompleteLoadoutDeviation.CategoryCapacityChange(
                        objective.Category,
                        objective.DisplayedBudget,
                        budget,
                        "CATEGORY_BUDGET_CHANGED",
                        [ReferenceEvidence, SearchEvidence]));
            }
        }
    }

    private static void AddUniversalDeviation(
        CompleteLoadoutReference reference,
        CompleteSelectedLoadout selected,
        ICollection<CompleteLoadoutDeviation> deviations)
    {
        if (reference.UniversalTarget.State
            != CompleteLoadoutUniversalTargetState.Known)
        {
            deviations.Add(CompleteLoadoutDeviation.UnresolvedEvidence(
                CompleteLoadoutFeasibilityStatus.Unknown,
                "REFERENCE_UNIVERSAL_ALLOCATION_UNKNOWN",
                evidenceReferences: [ReferenceEvidence]));
            return;
        }

        if (reference.UniversalTarget.Allocation != selected.UniversalAllocation)
        {
            deviations.Add(
                CompleteLoadoutDeviation.UniversalAllocationChange(
                    reference.UniversalTarget,
                    selected.UniversalAllocation,
                    "UNIVERSAL_ALLOCATION_CHANGED",
                    [ReferenceEvidence, SearchEvidence]));
        }
    }

    private static int ReplacementReferenceOrder(
        CompleteLoadoutReferenceItem item)
    {
        if (item.RoleIntents.Any(intent => intent.Kind
            == CompleteLoadoutRoleIntentKind.Tactical))
        {
            return 0;
        }

        return item.Category == SkillCategory.Neigong ? 1 : 2;
    }

    private static int ReplacementCompatibility(
        CompleteLoadoutReferenceItem reference,
        CompleteLoadoutSelectedSkill selected,
        CompleteLoadoutCandidateAdmission admission,
        PlayerCombatSnapshot player,
        CompleteLoadoutSearchResult search)
    {
        var expectedPurposes = reference.RoleIntents
            .Where(intent => intent.Kind
                == CompleteLoadoutRoleIntentKind.Tactical)
            .Select(intent => search.RuleResolution.Roles.SingleOrDefault(
                match => match.Rule.Identity.Kind
                        == intent.TacticalRole!.Kind
                    && string.Equals(
                        match.Rule.Identity.Code,
                        intent.TacticalRole.Code,
                        StringComparison.Ordinal))?.Rule.Purpose)
            .ToArray();
        if (expectedPurposes.Length > 0)
        {
            var selectedPurpose = search.RuleResolution.Roles
                .SingleOrDefault(match =>
                    match.Rule.SkillId == selected.SkillId
                    && match.Rule.Direction == selected.Direction)
                ?.Rule.Purpose;
            return selectedPurpose.HasValue
                && expectedPurposes.Any(purpose =>
                    purpose == selectedPurpose)
                && admission.Kinds.Contains(
                    CompleteLoadoutCandidateAdmissionKind
                        .TacticalRoleSubstitution)
                    ? 0
                    : int.MaxValue;
        }

        if (reference.Category == SkillCategory.Neigong
            && admission.Kinds.Contains(
            CompleteLoadoutCandidateAdmissionKind
                .ContributionEquivalentInnerPower))
        {
            var expected = player.LearnedSkills.SingleOrDefault(skill =>
                skill.SkillId == reference.SkillId);
            var replacement = player.LearnedSkills.Single(skill =>
                skill.SkillId == selected.SkillId);
            if (expected is not null
                && expected.SlotContribution == replacement.SlotContribution
                && reference.EffectiveCost.State
                    == CompleteLoadoutEffectiveCostState.Known
                && reference.EffectiveCost.Value == selected.EffectiveCost)
            {
                return 1;
            }
        }

        return 2;
    }

    private static string ReplacementReason(int compatibility) =>
        compatibility switch
        {
            0 => "TACTICAL_ROLE_PURPOSE_REPLACEMENT",
            1 => "INNER_POWER_CONTRIBUTION_REPLACEMENT",
            2 => "CATEGORY_REPLACEMENT",
            _ => throw new ArgumentOutOfRangeException(nameof(compatibility))
        };

    private static string ExtraReason(
        CompleteLoadoutCandidateAdmission admission)
    {
        if (admission.Kinds.Contains(
            CompleteLoadoutCandidateAdmissionKind.TacticalRoleSubstitution))
        {
            return "SELECTED_TACTICAL_EXTRA";
        }

        return admission.Kinds.Contains(
            CompleteLoadoutCandidateAdmissionKind.CurrentBaselineRetention)
            ? "SELECTED_RETAINED_EXTRA"
            : "SELECTED_EXTRA";
    }

    private static int ManualChangeCount(
        CompleteSelectedLoadout selected,
        PlayerCombatSnapshot player)
    {
        var selectedKeys = selected.Skills.Select(item => string.Join(':',
                CompleteLoadoutText.Number(item.SkillId),
                CompleteLoadoutText.EnumKey(item.Direction)))
            .ToHashSet(StringComparer.Ordinal);
        var learned = player.LearnedSkills.ToDictionary(item => item.SkillId);
        var currentKeys = Enum.GetValues<SkillCategory>()
            .SelectMany(category => player.EquippedSkills.Get(category))
            .Select(skillId => learned[skillId])
            .Select(skill => skill.Direction.IsAvailable
                ? string.Join(':',
                    CompleteLoadoutText.Number(skill.SkillId),
                    CompleteLoadoutText.EnumKey(skill.Direction.Value))
                : string.Join(':',
                    CompleteLoadoutText.Number(skill.SkillId),
                    "UNKNOWN"))
            .ToHashSet(StringComparer.Ordinal);
        return currentKeys.Except(selectedKeys, StringComparer.Ordinal).Count()
            + selectedKeys.Except(currentKeys, StringComparer.Ordinal).Count();
    }

    private static bool IsExact(
        CompleteLoadoutReference reference,
        CandidateAnalysis analysis) =>
        analysis.Candidate.Loadout.Skills.Length == reference.Items.Length
        && analysis.Deviations.Length == reference.Items.Length
        && analysis.Deviations.All(item => item.Kind
            == CompleteLoadoutDeviationKind.ExactMatch);

    private static Failure EarliestFailure(
        CompleteLoadoutReference reference,
        CompleteLoadoutReferenceFeasibility feasibility)
    {
        var fact = feasibility.Facts
            .Where(item => item.Status
                != CompleteLoadoutFeasibilityStatus.Satisfied)
            .OrderBy(item => GateOrder(item.GateKind))
            .ThenBy(item => item.Category)
            .ThenBy(item => item.ReferenceSkillId)
            .ThenBy(item => item.Code, StringComparer.Ordinal)
            .First();
        var itemId = fact.ReferenceSkillId
            ?? fact.AffectedReferenceSkillIds.FirstOrDefault(-1);
        var item = reference.Items.SingleOrDefault(candidate =>
            candidate.SkillId == itemId);
        CompleteLoadoutDeviation deviation;
        if (fact.Status is CompleteLoadoutFeasibilityStatus.Unknown
            or CompleteLoadoutFeasibilityStatus.Unsupported
            or CompleteLoadoutFeasibilityStatus.Conflicting)
        {
            deviation = CompleteLoadoutDeviation.UnresolvedEvidence(
                fact.Status,
                fact.Code,
                fact.Category,
                item,
                fact.EvidenceReferences);
        }
        else
        {
            deviation = CompleteLoadoutDeviation.Omission(
                item ?? reference.Items[0],
                fact.Code,
                fact.EvidenceReferences.Append(SearchEvidence));
        }

        return new Failure(fact.Code, deviation);
    }

    private static int GateOrder(CompleteLoadoutHardGateKind? gate) =>
        gate switch
        {
            CompleteLoadoutHardGateKind.SupportedSourceVersion => 0,
            CompleteLoadoutHardGateKind.StableIdentity => 1,
            CompleteLoadoutHardGateKind.Ownership => 2,
            CompleteLoadoutHardGateKind.Category => 3,
            CompleteLoadoutHardGateKind.Mastery => 4,
            CompleteLoadoutHardGateKind.Breakthrough => 5,
            CompleteLoadoutHardGateKind.Direction => 6,
            CompleteLoadoutHardGateKind.RawEffect => 7,
            CompleteLoadoutHardGateKind.TacticalRole => 8,
            CompleteLoadoutHardGateKind.RuleEvidence => 9,
            CompleteLoadoutHardGateKind.ExecutionRequirements => 10,
            CompleteLoadoutHardGateKind.InnerPowerBacklash => 11,
            CompleteLoadoutHardGateKind.ActiveRole => 12,
            CompleteLoadoutHardGateKind.EffectiveCost => 13,
            CompleteLoadoutHardGateKind.LegendaryCost => 14,
            CompleteLoadoutHardGateKind.InnerPowerContribution => 15,
            CompleteLoadoutHardGateKind.UniversalSlots => 16,
            CompleteLoadoutHardGateKind.CategoryCapacity => 17,
            _ => 18
        };

    private sealed record CandidateAnalysis(
        CompleteLoadoutSearchCandidate Candidate,
        ImmutableArray<CompleteLoadoutDeviation> Deviations,
        CompleteLoadoutCandidateRank Rank);

    private sealed record Failure(
        string Code,
        CompleteLoadoutDeviation Deviation);

    private sealed class CandidateAnalysisComparer
        : IComparer<CandidateAnalysis>
    {
        internal static CandidateAnalysisComparer Instance { get; } = new();

        public int Compare(CandidateAnalysis? x, CandidateAnalysis? y)
        {
            if (ReferenceEquals(x, y))
            {
                return 0;
            }

            if (x is null)
            {
                return 1;
            }

            if (y is null)
            {
                return -1;
            }

            var left = x.Rank;
            var right = y.Rank;
            var comparison = right.ExactSkillDirectionMatchCount.CompareTo(
                left.ExactSkillDirectionMatchCount);
            comparison = Next(comparison, left.OmissionCount, right.OmissionCount);
            comparison = Next(
                comparison,
                left.ReplacementCount,
                right.ReplacementCount);
            comparison = Next(
                comparison,
                left.DirectionChangeCount,
                right.DirectionChangeCount);
            comparison = Next(
                comparison,
                left.EffectiveCostChangeCount,
                right.EffectiveCostChangeCount);
            comparison = Next(
                comparison,
                left.CategoryBudgetChangeCount,
                right.CategoryBudgetChangeCount);
            comparison = Next(
                comparison,
                left.UniversalAllocationChangeCount,
                right.UniversalAllocationChangeCount);
            comparison = Next(
                comparison,
                left.SelectedExtraCount,
                right.SelectedExtraCount);
            comparison = Next(
                comparison,
                left.UnresolvedEvidenceCount,
                right.UnresolvedEvidenceCount);
            comparison = Next(
                comparison,
                left.ReadinessOrder,
                right.ReadinessOrder);
            if (comparison == 0)
            {
                comparison = right.VerifiedDistinctTacticalRoleCount.CompareTo(
                    left.VerifiedDistinctTacticalRoleCount);
            }

            if (comparison == 0)
            {
                comparison = right.VerifiedMarginalCapacityValue.CompareTo(
                    left.VerifiedMarginalCapacityValue);
            }

            comparison = Next(
                comparison,
                left.ManualChangeCount,
                right.ManualChangeCount);
            return comparison != 0
                ? comparison
                : string.CompareOrdinal(
                    left.SemanticTieBreak,
                    right.SemanticTieBreak);
        }

        private static int Next(int current, int left, int right) =>
            current != 0 ? current : left.CompareTo(right);
    }
}
