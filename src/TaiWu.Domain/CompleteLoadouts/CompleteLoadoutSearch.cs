using System.Collections.Immutable;
using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.TacticalCombat;

namespace TaiWu.Domain.CompleteLoadouts;

public static class CompleteLoadoutSearch
{
    private const string ReferenceEvidence = "COMPLETE_LOADOUT_REFERENCE";
    private const string DiscoveryEvidence = "TACTICAL_CANDIDATE_DISCOVERY";
    private const string CurrentEvidence = "CURRENT_LOADOUT_BASELINE";
    private const string ContributionEvidence =
        "VERIFIED_INNER_POWER_CONTRIBUTION";

    public static CompleteLoadoutSearchResult Search(
        CompleteLoadoutSearchRequest request,
        TimeProvider? timeProvider = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var clock = timeProvider ?? TimeProvider.System;
        var start = clock.GetTimestamp();
        ValidateCoherence(request);
        var state = new SearchState(request, clock, start);

        if (request.Reference.Items.Length
            > request.Bounds.MaximumReferenceItems)
        {
            state.Terminate(
                CompleteLoadoutSearchTerminationKind.ReferenceItemLimit);
            return state.Result();
        }

        if (state.ResourceLimitReached(cancellationToken))
        {
            return state.Result();
        }

        try
        {
            state.EvaluateExact(cancellationToken);
            if (state.Stop || state.ResourceLimitReached(cancellationToken))
            {
                return state.Result();
            }

            state.EnsureDiscovery(cancellationToken);
            if (state.Stop || state.ResourceLimitReached(cancellationToken))
            {
                return state.Result();
            }

            state.PrepareCandidateUniverse(cancellationToken);
            state.EvaluateDeterministicVariants(cancellationToken);
            if (state.Stop || state.ResourceLimitReached(cancellationToken))
            {
                return state.Result();
            }

            state.SearchGeneral(cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            state.Terminate(CompleteLoadoutSearchTerminationKind.Cancelled);
        }

        return state.Result();
    }

    private static void ValidateCoherence(CompleteLoadoutSearchRequest request)
    {
        var learned = request.Player.LearnedSkills
            .Select(item => item.SkillId)
            .Order()
            .ToArray();
        if (request.Discovery is null)
        {
            return;
        }

        var discovered = request.Discovery.Entries
            .Select(item => item.SkillId)
            .Distinct()
            .Order()
            .ToArray();
        if (!learned.SequenceEqual(discovered))
        {
            throw new ArgumentException(
                "Complete-loadout discovery must cover the supplied player atlas.",
                nameof(request));
        }
    }

    private sealed class SearchState
    {
        private readonly CompleteLoadoutSearchRequest _request;
        private readonly TimeProvider _clock;
        private readonly long _start;
        private readonly Dictionary<string, CandidateOption> _universe =
            new(StringComparer.Ordinal);
        private readonly List<CompleteLoadoutPruningRecord> _pruning = [];
        private readonly List<CompleteLoadoutSearchCandidate> _results = [];
        private readonly HashSet<string> _resultFingerprints =
            new(StringComparer.Ordinal);
        private readonly HashSet<CompleteLoadoutSearchTerminationKind>
            _terminations = [];
        private ImmutableArray<TacticalRulePurpose> _mandatoryPurposes = [];
        private bool _mandatoryPurposesResolved;
        private CandidateOption[] _searchOptions = [];
        private int _generatedVariants;
        private int _evaluatedVariants;
        private int _exploredCombinations;
        private int _feasibleCandidates;

        internal SearchState(
            CompleteLoadoutSearchRequest request,
            TimeProvider clock,
            long start)
        {
            _request = request;
            _clock = clock;
            _start = start;
            Discovery = request.Discovery;
        }

        internal bool Stop { get; private set; }

        internal CompleteLoadoutExactReferenceEvaluation? ExactEvaluation
        { get; private set; }

        internal TacticalCandidateDiscoveryResult? Discovery
        { get; private set; }

        internal void EnsureDiscovery(CancellationToken cancellationToken)
        {
            Discovery ??= TacticalCandidateDiscovery.Discover(
                _request.Player,
                _request.Context,
                _request.RuleResolution,
                _request.DiscoveryLimits,
                cancellationToken);
        }

        internal void EvaluateExact(CancellationToken cancellationToken)
        {
            ExactEvaluation = CompleteLoadoutExactReferenceEvaluator.Evaluate(
                _request.Reference,
                _request.Player,
                _request.Context,
                _request.RuleResolution,
                cancellationToken);

            if (ExactEvaluation.Feasibility.OverallStatus
                    != CompleteLoadoutFeasibilityStatus.Satisfied
                || ExactEvaluation.DerivedBudgets is null)
            {
                return;
            }

            var admissions = ExactEvaluation.ResolvedSkills
                .Select(skill => new CompleteLoadoutCandidateAdmission(
                    skill.SkillId,
                    skill.Category,
                    skill.Direction,
                    [CompleteLoadoutCandidateAdmissionKind
                        .ExactReferenceParity],
                    [ReferenceEvidence]))
                .ToArray();
            var selected = BuildSelectedLoadout(
                ExactEvaluation,
                _request.Reference.UniversalTarget.Allocation!,
                _request.Context);
            _feasibleCandidates++;
            AddCandidate(new CompleteLoadoutSearchCandidate(
                CompleteLoadoutSearchPhase.ExactReference,
                selected,
                ExactEvaluation.ExecutionReadiness,
                admissions));
        }

        internal void PrepareCandidateUniverse(
            CancellationToken cancellationToken)
        {
            _mandatoryPurposes = ResolveMandatoryPurposes();
            AddReferenceOptions(cancellationToken);
            AddTacticalSubstitutions(cancellationToken);
            AddContributionEquivalentInnerPowers(cancellationToken);
            AddCurrentRetention(cancellationToken);
            PruneDominatedOptions(cancellationToken);
            if (Stop)
            {
                return;
            }

            var options = _universe.Values
                .Where(option => !_pruning.Any(item =>
                    item.SkillId == option.Skill.SkillId
                    && item.Direction == option.Direction))
                .OrderBy(OptionOrderKey, StringComparer.Ordinal)
                .ToArray();
            _searchOptions = options
                .Take(_request.Bounds.MaximumOptions)
                .ToArray();
            if (options.Length > _searchOptions.Length)
            {
                AddTermination(
                    CompleteLoadoutSearchTerminationKind.OptionLimit);
            }
        }

        internal void EvaluateDeterministicVariants(
            CancellationToken cancellationToken)
        {
            var limited = DeterministicVariants(
                cancellationToken,
                out var truncated);
            _generatedVariants = limited.Length;
            if (truncated)
            {
                AddTermination(CompleteLoadoutSearchTerminationKind
                    .DeterministicVariantLimit);
            }

            if (Stop)
            {
                return;
            }

            foreach (var variant in limited)
            {
                if (ResourceLimitReached(cancellationToken))
                {
                    return;
                }

                _evaluatedVariants++;
                EvaluateSelection(
                    variant,
                    CompleteLoadoutSearchPhase.DeterministicVariant,
                    cancellationToken);
                if (Stop)
                {
                    return;
                }
            }
        }

        internal void SearchGeneral(CancellationToken cancellationToken) =>
            Explore(0, [], cancellationToken);

        internal bool ResourceLimitReached(
            CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                Terminate(CompleteLoadoutSearchTerminationKind.Cancelled);
                return true;
            }

            if (_clock.GetElapsedTime(_start)
                >= _request.Bounds.MaximumElapsed)
            {
                Terminate(
                    CompleteLoadoutSearchTerminationKind.ElapsedLimit);
                return true;
            }

            return false;
        }

        internal void Terminate(CompleteLoadoutSearchTerminationKind kind)
        {
            AddTermination(kind);
            Stop = true;
        }

        internal CompleteLoadoutSearchResult Result()
        {
            var coverage = new CompleteLoadoutSearchCoverage(
                _request.Bounds,
                _request.Reference.Items.Length,
                ExactEvaluation is not null,
                Discovery is not null,
                _generatedVariants,
                _evaluatedVariants,
                _universe.Count,
                _searchOptions.Length,
                _exploredCombinations,
                _feasibleCandidates,
                _results.Count,
                _terminations,
                _clock.GetElapsedTime(_start));
            return new CompleteLoadoutSearchResult(
                _request.Reference.Fingerprint,
                ExactEvaluation,
                Discovery,
                _request.RuleResolution,
                _universe.Values.Select(item => item.RequiredAdmission),
                _pruning,
                _results,
                coverage);
        }

        private ImmutableArray<TacticalRulePurpose>
            ResolveMandatoryPurposes()
        {
            var identities = _request.Reference.Items
                .SelectMany(item => item.RoleIntents)
                .Where(intent => intent.Kind
                    == CompleteLoadoutRoleIntentKind.Tactical)
                .Select(intent => intent.TacticalRole!)
                .ToArray();
            var purposes = identities.Select(identity =>
            {
                var match = _request.RuleResolution.Roles.SingleOrDefault(
                    item => item.Rule.Identity.Kind == identity.Kind
                        && string.Equals(
                            item.Rule.Identity.Code,
                            identity.Code,
                            StringComparison.Ordinal));
                return match?.Rule.Purpose;
            }).ToArray();
            _mandatoryPurposesResolved = purposes.All(item => item.HasValue);
            return [.. purposes
                .Where(item => item.HasValue)
                .Select(item => item!.Value)
                .Distinct()
                .Order()];
        }

        private void AddReferenceOptions(
            CancellationToken cancellationToken)
        {
            foreach (var item in _request.Reference.Items)
            {
                if (ResourceLimitReached(cancellationToken))
                {
                    return;
                }

                var skill = _request.Player.LearnedSkills.SingleOrDefault(
                    candidate => candidate.SkillId == item.SkillId
                        && candidate.Category == item.Category);
                if (skill is null)
                {
                    continue;
                }

                foreach (var direction in ReferenceDirections(item, skill))
                {
                    var option = CreateOption(skill, direction);
                    if (option is null
                        || !ReferenceRoleCompatible(item, option))
                    {
                        continue;
                    }

                    AddOption(
                        option,
                        item.Direction.Matches(direction)
                            ? CompleteLoadoutCandidateAdmissionKind
                                .ExactReferenceParity
                            : CompleteLoadoutCandidateAdmissionKind
                                .ReferenceDirectionVariant,
                        ReferenceEvidence);
                }

                foreach (var direction in AvailableDirections(skill)
                    .Where(direction => !item.Direction.Matches(direction)))
                {
                    var option = CreateOption(skill, direction);
                    if (option is not null)
                    {
                        AddOption(
                            option,
                            CompleteLoadoutCandidateAdmissionKind
                                .ReferenceDirectionVariant,
                            ReferenceEvidence);
                    }
                }
            }
        }

        private void AddTacticalSubstitutions(
            CancellationToken cancellationToken)
        {
            foreach (var entry in Discovery!.Entries.Where(item =>
                item.IsAdmitted && item.Role is not null))
            {
                if (ResourceLimitReached(cancellationToken))
                {
                    return;
                }

                var skill = _request.Player.LearnedSkills.Single(item =>
                    item.SkillId == entry.SkillId);
                AddOption(
                    new CandidateOption(skill, entry.Direction, entry),
                    CompleteLoadoutCandidateAdmissionKind
                        .TacticalRoleSubstitution,
                    entry.Role!.EvidenceIdentities.Append(
                        DiscoveryEvidence));
            }
        }

        private void AddContributionEquivalentInnerPowers(
            CancellationToken cancellationToken)
        {
            var learned = _request.Player.LearnedSkills.ToDictionary(
                item => item.SkillId);
            var targets = _request.Reference[SkillCategory.Neigong].Items
                .Where(item => learned.ContainsKey(item.SkillId))
                .Select(item => new
                {
                    Item = item,
                    Skill = learned[item.SkillId]
                })
                .ToArray();
            if (targets.Length == 0)
            {
                return;
            }

            foreach (var skill in _request.Player.LearnedSkills.Where(item =>
                item.Category == SkillCategory.Neigong))
            {
                if (ResourceLimitReached(cancellationToken))
                {
                    return;
                }

                var cost = TacticalCandidateDiscovery.EffectiveCost(
                    _request.Player,
                    _request.Context,
                    skill);
                if (!cost.Fact.IsAvailable
                    || !targets.Any(target =>
                        target.Skill.SlotContribution
                            == skill.SlotContribution
                        && target.Item.EffectiveCost.State
                            == CompleteLoadoutEffectiveCostState.Known
                        && target.Item.EffectiveCost.Value == cost.Fact.Value))
                {
                    continue;
                }

                foreach (var direction in AvailableDirections(skill))
                {
                    var option = CreateOption(skill, direction);
                    if (option is not null)
                    {
                        AddOption(
                            option,
                            CompleteLoadoutCandidateAdmissionKind
                                .ContributionEquivalentInnerPower,
                            ContributionEvidence);
                    }
                }
            }
        }

        private void AddCurrentRetention(
            CancellationToken cancellationToken)
        {
            var equipped = Enum.GetValues<SkillCategory>()
                .SelectMany(category =>
                    _request.Player.EquippedSkills.Get(category))
                .ToHashSet();
            foreach (var skill in _request.Player.LearnedSkills.Where(item =>
                equipped.Contains(item.SkillId)
                && item.Direction.IsAvailable))
            {
                if (ResourceLimitReached(cancellationToken))
                {
                    return;
                }

                var option = CreateOption(skill, skill.Direction.Value);
                if (option is not null)
                {
                    AddOption(
                        option,
                        CompleteLoadoutCandidateAdmissionKind
                            .CurrentBaselineRetention,
                        CurrentEvidence);
                }
            }
        }

        private CandidateOption? CreateOption(
            CombatSkillSnapshot skill,
            PracticeDirection direction)
        {
            if (direction == PracticeDirection.Neutral)
            {
                if (!skill.Direction.IsAvailable
                    || skill.Direction.Value != PracticeDirection.Neutral)
                {
                    return null;
                }

                var neutralCost = TacticalCandidateDiscovery.EffectiveCost(
                    _request.Player,
                    _request.Context,
                    skill);
                return neutralCost.Fact.IsAvailable
                    ? new CandidateOption(skill, direction, null)
                    : null;
            }

            var entry = TacticalCandidateDiscovery.EvaluateKnownSkill(
                _request.Player,
                _request.Context,
                _request.RuleResolution,
                skill,
                direction);
            return IsHardFeasible(entry)
                ? new CandidateOption(skill, direction, entry)
                : null;
        }

        private static bool IsHardFeasible(
            TacticalCandidateDiscoveryEntry entry)
        {
            var hard = entry.Gates.Where(gate => gate.Kind is
                    TacticalCandidateGateKind.Ownership
                    or TacticalCandidateGateKind.Mastery
                    or TacticalCandidateGateKind.Direction
                    or TacticalCandidateGateKind.RawEffect
                    or TacticalCandidateGateKind.ExecutionRequirements
                    or TacticalCandidateGateKind.InnerPowerBacklash
                    or TacticalCandidateGateKind.EffectiveCost
                || entry.Role is not null && gate.Kind is
                    TacticalCandidateGateKind.TacticalRole
                    or TacticalCandidateGateKind.RuleEvidence);
            return entry.EffectiveCost.IsAvailable
                && hard.All(gate => gate.State is
                    TacticalCandidateGateState.Passed
                    or TacticalCandidateGateState.NotApplicable);
        }

        private static bool ReferenceRoleCompatible(
            CompleteLoadoutReferenceItem item,
            CandidateOption option)
        {
            var required = item.RoleIntents
                .Where(intent => intent.Kind
                    == CompleteLoadoutRoleIntentKind.Tactical)
                .Select(intent => intent.TacticalRole!)
                .ToArray();
            return required.Length == 0
                || option.Entry?.Role is not null
                && required.All(role =>
                    option.Entry.Role.Identity.Kind == role.Kind
                    && string.Equals(
                        option.Entry.Role.Identity.Code,
                        role.Code,
                        StringComparison.Ordinal));
        }

        private void AddOption(
            CandidateOption option,
            CompleteLoadoutCandidateAdmissionKind kind,
            params string[] evidence) =>
            AddOption(option, kind, (IEnumerable<string>)evidence);

        private void AddOption(
            CandidateOption option,
            CompleteLoadoutCandidateAdmissionKind kind,
            IEnumerable<string> evidence)
        {
            if (_universe.TryGetValue(option.IdentityKey, out var existing))
            {
                _universe[option.IdentityKey] = existing.Merge(kind, evidence);
                return;
            }

            _universe.Add(
                option.IdentityKey,
                option.WithAdmission(kind, evidence));
        }

        private void PruneDominatedOptions(
            CancellationToken cancellationToken)
        {
            var mandatoryProviderCounts = _universe.Values
                .Where(option => option.Entry?.Role is not null
                    && _mandatoryPurposes.Contains(
                        option.Entry!.Role!.Purpose))
                .GroupBy(option => option.Entry!.Role!.Purpose)
                .ToDictionary(group => group.Key, group => group.Count());
            var groups = _universe.Values
                .Where(option => !option.RequiredAdmission.Kinds.Contains(
                    CompleteLoadoutCandidateAdmissionKind
                        .ExactReferenceParity))
                .GroupBy(DominanceKey, StringComparer.Ordinal);
            foreach (var group in groups)
            {
                if (ResourceLimitReached(cancellationToken))
                {
                    return;
                }

                var ordered = group.OrderBy(
                    OptionOrderKey,
                    StringComparer.Ordinal).ToArray();
                if (ordered.Length < 2)
                {
                    continue;
                }

                var dominator = ordered[0];
                foreach (var dominated in ordered.Skip(1))
                {
                    if (dominated.RequiredAdmission.Kinds.Contains(
                        CompleteLoadoutCandidateAdmissionKind
                            .CurrentBaselineRetention)
                        && !dominator.RequiredAdmission.Kinds.Contains(
                            CompleteLoadoutCandidateAdmissionKind
                                .CurrentBaselineRetention))
                    {
                        continue;
                    }

                    if (dominated.Entry?.Role is not null
                        && _mandatoryPurposes.Contains(
                            dominated.Entry.Role.Purpose)
                        && mandatoryProviderCounts[
                            dominated.Entry.Role.Purpose] == 1)
                    {
                        continue;
                    }

                    _pruning.Add(new CompleteLoadoutPruningRecord(
                        dominated.Skill.SkillId,
                        dominated.Direction,
                        CompleteLoadoutPruningRuleKind
                            .DominatedRoleAndContribution,
                        "SAME_ROLE_CONTRIBUTION_AND_COST_DOMINANCE",
                        dominator.Skill.SkillId,
                        dominator.Direction));
                }
            }
        }

        private CandidateOption[][] DeterministicVariants(
            CancellationToken cancellationToken,
            out bool truncated)
        {
            var exact = _universe.Values
                .Where(option => option.RequiredAdmission.Kinds.Contains(
                    CompleteLoadoutCandidateAdmissionKind
                        .ExactReferenceParity))
                .OrderBy(OptionOrderKey, StringComparer.Ordinal)
                .ToArray();
            List<CandidateOption[]> variants = [];
            HashSet<string> keys = new(StringComparer.Ordinal);
            truncated = false;
            foreach (var referenceItem in _request.Reference.Items)
            {
                if (ResourceLimitReached(cancellationToken))
                {
                    return [.. variants];
                }

                var replacements = _universe.Values.Where(option =>
                        option.Skill.SkillId == referenceItem.SkillId
                        && !referenceItem.Direction.Matches(option.Direction)
                        || IsRoleEquivalentReplacement(referenceItem, option)
                        || IsContributionEquivalentReplacement(
                            referenceItem,
                            option))
                    .Where(option => !option.RequiredAdmission.Kinds.Contains(
                        CompleteLoadoutCandidateAdmissionKind
                            .ExactReferenceParity))
                    .OrderBy(OptionOrderKey, StringComparer.Ordinal);
                foreach (var replacement in replacements)
                {
                    if (ResourceLimitReached(cancellationToken))
                    {
                        return [.. variants];
                    }

                    var selected = exact
                        .Where(option => option.Skill.SkillId
                            != referenceItem.SkillId)
                        .Append(replacement)
                        .DistinctBy(option => option.Skill.SkillId)
                        .OrderBy(OptionOrderKey, StringComparer.Ordinal)
                        .ToArray();
                    if (!keys.Add(SelectionKey(selected)))
                    {
                        continue;
                    }

                    if (variants.Count
                        == _request.Bounds.MaximumDeterministicVariants)
                    {
                        truncated = true;
                        return [.. variants];
                    }

                    variants.Add(selected);
                }
            }

            return [.. variants];
        }

        private bool IsRoleEquivalentReplacement(
            CompleteLoadoutReferenceItem item,
            CandidateOption option)
        {
            if (option.Entry?.Role is null)
            {
                return false;
            }

            var purposes = item.RoleIntents
                .Where(intent => intent.Kind
                    == CompleteLoadoutRoleIntentKind.Tactical)
                .Select(intent => _request.RuleResolution.Roles
                    .SingleOrDefault(match =>
                        match.Rule.Identity.Kind
                            == intent.TacticalRole!.Kind
                        && string.Equals(
                            match.Rule.Identity.Code,
                            intent.TacticalRole.Code,
                            StringComparison.Ordinal))?.Rule.Purpose)
                .Where(purpose => purpose.HasValue)
                .Select(purpose => purpose!.Value);
            return purposes.Contains(option.Entry.Role.Purpose);
        }

        private bool IsContributionEquivalentReplacement(
            CompleteLoadoutReferenceItem item,
            CandidateOption option)
        {
            if (item.Category != SkillCategory.Neigong
                || option.Skill.Category != SkillCategory.Neigong
                || !_request.Player.LearnedSkills.Any(skill =>
                    skill.SkillId == item.SkillId
                    && skill.SlotContribution
                        == option.Skill.SlotContribution))
            {
                return false;
            }

            return item.EffectiveCost.State
                    == CompleteLoadoutEffectiveCostState.Known
                && option.EffectiveCost == item.EffectiveCost.Value;
        }

        private void Explore(
            int index,
            List<CandidateOption> selected,
            CancellationToken cancellationToken)
        {
            if (Stop || ResourceLimitReached(cancellationToken))
            {
                return;
            }

            if (index == _searchOptions.Length)
            {
                if (_exploredCombinations
                    == _request.Bounds.MaximumExploredCombinations)
                {
                    Terminate(
                        CompleteLoadoutSearchTerminationKind.CombinationLimit);
                    return;
                }

                _exploredCombinations++;
                EvaluateSelection(
                    selected,
                    CompleteLoadoutSearchPhase.GeneralSearch,
                    cancellationToken);
                return;
            }

            var option = _searchOptions[index];
            if (selected.All(item => item.Skill.SkillId
                != option.Skill.SkillId))
            {
                selected.Add(option);
                Explore(index + 1, selected, cancellationToken);
                selected.RemoveAt(selected.Count - 1);
            }

            Explore(index + 1, selected, cancellationToken);
        }

        private void EvaluateSelection(
            IEnumerable<CandidateOption> selection,
            CompleteLoadoutSearchPhase phase,
            CancellationToken cancellationToken)
        {
            var selected = selection
                .OrderBy(OptionOrderKey, StringComparer.Ordinal)
                .ToArray();
            if (selected.Length == 0
                || !CoversRequiredCategories(selected)
                || !CoversMandatoryPurposes(selected)
                || !TryBuildCandidateReference(
                    selected,
                    out var candidateReference,
                    out var allocation))
            {
                return;
            }

            var evaluation = CompleteLoadoutExactReferenceEvaluator.Evaluate(
                candidateReference!,
                _request.Player,
                _request.Context,
                _request.RuleResolution,
                cancellationToken);
            if (evaluation.Feasibility.OverallStatus
                    != CompleteLoadoutFeasibilityStatus.Satisfied
                || evaluation.DerivedBudgets is null)
            {
                return;
            }

            _feasibleCandidates++;
            var loadout = BuildSelectedLoadout(
                evaluation,
                allocation!,
                _request.Context);
            AddCandidate(new CompleteLoadoutSearchCandidate(
                phase,
                loadout,
                evaluation.ExecutionReadiness,
                selected.Select(option => option.RequiredAdmission)));
        }

        private bool CoversMandatoryPurposes(
            IEnumerable<CandidateOption> selected)
        {
            if (!_mandatoryPurposesResolved)
            {
                return false;
            }

            var purposes = selected
                .Where(option => option.Entry?.Role is not null)
                .Select(option => option.Entry!.Role!.Purpose)
                .ToHashSet();
            return _mandatoryPurposes.All(purposes.Contains);
        }

        private bool CoversRequiredCategories(
            IEnumerable<CandidateOption> selected)
        {
            var categories = selected
                .Select(option => option.Skill.Category)
                .ToHashSet();
            return _request.Reference.Categories
                .Where(objective => objective.Requirement
                    == CompleteLoadoutCategoryRequirement.Required)
                .All(objective => categories.Contains(objective.Category));
        }

        private bool TryBuildCandidateReference(
            CandidateOption[] selected,
            out CompleteLoadoutReference? candidateReference,
            out GenericSlotAllocation? allocation)
        {
            candidateReference = null;
            allocation = null;
            if (selected.Length > _request.Bounds.MaximumReferenceItems
                || !_request.Context.Proposed.UniversalSlotAllocation.IsAvailable
                || !_request.Context.Current.UniversalSlotAllocation.IsAvailable
                || !_request.Context.Current.SlotBudgets.IsAvailable)
            {
                return false;
            }

            var assignments = KnownLegendaryAssignments(_request.Context);
            if (assignments is null)
            {
                return false;
            }

            allocation = _request.Context.Proposed.UniversalSlotAllocation.Value;
            var loadout = new CombatLoadoutSnapshot(
                Ids(SkillCategory.Neigong),
                Ids(SkillCategory.Attack),
                Ids(SkillCategory.Agility),
                Ids(SkillCategory.Defense),
                Ids(SkillCategory.Assistance));
            SlotBudgetSet budgets;
            try
            {
                var total = CombatSlotBudgetCalculator
                    .CalculateProposedGenericSlotTotal(
                        _request.Player,
                        loadout,
                        _request.Context.Current
                            .UniversalSlotAllocation.Value);
                if (total != allocation.TotalSlots)
                {
                    return false;
                }

                budgets = CombatSlotBudgetCalculator
                    .CalculateProposedFromObservedBaseline(
                        _request.Player,
                        loadout,
                        allocation,
                        _request.Context.Current.SlotBudgets.Value,
                        _request.Context.Current
                            .UniversalSlotAllocation.Value,
                        assignments);
            }
            catch (Exception exception)
                when (exception is ArgumentException or OverflowException)
            {
                return false;
            }

            if (budgets.Values.Any(budget => !budget.Used.IsAvailable
                || budget.Remaining.Value < 0))
            {
                return false;
            }

            var objectives = Enum.GetValues<SkillCategory>().Select(category =>
            {
                var options = selected.Where(option =>
                    option.Skill.Category == category).ToArray();
                var items = options.Select(CandidateReferenceItem).ToArray();
                var original = _request.Reference[category];
                return new CompleteLoadoutCategoryObjective(
                    category,
                    items.Length == 0
                        ? CompleteLoadoutCategoryRequirement.Optional
                        : original.Requirement,
                    items,
                    CompleteLoadoutBudgetTarget.Known(
                        budgets[category].Used.Value,
                        budgets[category].Capacity));
            });
            candidateReference = new CompleteLoadoutReference(
                _request.Reference.Source,
                _request.Reference.PreparationHorizon,
                objectives,
                CompleteLoadoutUniversalTarget.Known(allocation),
                new CompleteLoadoutReferenceLimits(
                    _request.Bounds.MaximumReferenceItems));
            return true;

            IEnumerable<int> Ids(SkillCategory category) => selected
                .Where(option => option.Skill.Category == category)
                .Select(option => option.Skill.SkillId);
        }

        private CompleteLoadoutReferenceItem CandidateReferenceItem(
            CandidateOption option)
        {
            var exact = _request.Reference.Items.SingleOrDefault(item =>
                item.SkillId == option.Skill.SkillId
                && item.Direction.Matches(option.Direction));
            IEnumerable<CompleteLoadoutRoleIntent> intents;
            if (exact is not null && ReferenceRoleCompatible(exact, option))
            {
                intents = exact.RoleIntents;
            }
            else
            {
                List<CompleteLoadoutRoleIntent> values = [];
                if (option.Entry?.Role is not null)
                {
                    values.Add(CompleteLoadoutRoleIntent.Tactical(
                        "VERIFIED_ROLE_EQUIVALENCE",
                        option.Entry.Role.Identity));
                }

                if (option.Skill.Category == SkillCategory.Neigong)
                {
                    AddContributionIntent(
                        SkillCategory.Attack,
                        option.Skill.SlotContribution.Attack);
                    AddContributionIntent(
                        SkillCategory.Agility,
                        option.Skill.SlotContribution.Agility);
                    AddContributionIntent(
                        SkillCategory.Defense,
                        option.Skill.SlotContribution.Defense);
                    AddContributionIntent(
                        SkillCategory.Assistance,
                        option.Skill.SlotContribution.Assistance);
                    if (option.Skill.SlotContribution.Generic > 0)
                    {
                        values.Add(
                            CompleteLoadoutRoleIntent.UniversalCapacity(
                                "VERIFIED_UNIVERSAL_CONTRIBUTION"));
                    }
                }

                if (values.Count == 0)
                {
                    values.Add(
                        CompleteLoadoutRoleIntent.ReferenceParityOnly(
                            "SEARCH_CANDIDATE_IDENTITY"));
                }

                intents = values;

                void AddContributionIntent(
                    SkillCategory category,
                    int contribution)
                {
                    if (contribution != 0)
                    {
                        values.Add(
                            CompleteLoadoutRoleIntent.CategoryCapacity(
                                "VERIFIED_CATEGORY_CONTRIBUTION",
                                category));
                    }
                }
            }

            return new CompleteLoadoutReferenceItem(
                option.Skill.SkillId,
                option.Skill.Category,
                CompleteLoadoutDirectionRequirement.Exact(option.Direction),
                CompleteLoadoutEffectiveCostExpectation.Known(
                    option.EffectiveCost),
                intents);
        }

        private void AddCandidate(CompleteLoadoutSearchCandidate candidate)
        {
            if (!_resultFingerprints.Add(candidate.Loadout.Fingerprint))
            {
                return;
            }

            _results.Add(candidate);
            if (_results.Count == _request.Bounds.MaximumResults)
            {
                Terminate(CompleteLoadoutSearchTerminationKind.ResultLimit);
            }
        }

        private void AddTermination(
            CompleteLoadoutSearchTerminationKind kind) =>
            _terminations.Add(kind);

        private static ImmutableArray<LegendaryBookCostAssignment>?
            KnownLegendaryAssignments(TacticalExecutionContext context)
        {
            if (context.Proposed.LegendaryCostAssignments.IsAvailable)
            {
                return context.Proposed.LegendaryCostAssignments.Value;
            }

            return context.Current.LegendaryCostSlots.IsAvailable
                && context.Current.LegendaryCostSlots.Value.IsEmpty
                    ? []
                    : null;
        }

        private static IEnumerable<PracticeDirection> ReferenceDirections(
            CompleteLoadoutReferenceItem item,
            CombatSkillSnapshot skill) => item.Direction.State switch
            {
                CompleteLoadoutDirectionRequirementState.Exact =>
                    [item.Direction.Direction!.Value],
                CompleteLoadoutDirectionRequirementState.AnyVerified =>
                    AvailableDirections(skill),
                _ => []
            };

        private static IEnumerable<PracticeDirection> AvailableDirections(
            CombatSkillSnapshot skill)
        {
            List<PracticeDirection> values = [];
            if (skill.Direction.IsAvailable)
            {
                values.Add(skill.Direction.Value);
            }

            if (skill.BreakthroughDirections.IsAvailable)
            {
                values.AddRange(
                    skill.BreakthroughDirections.Value.CompletedDirections);
                if (skill.BreakthroughDirections.Value.CanBreakthroughNow)
                {
                    values.AddRange(skill.BreakthroughDirections.Value
                        .AvailableDirections);
                }
            }

            return values.Distinct().Order();
        }

        private static string OptionOrderKey(CandidateOption option)
        {
            var priority = option.RequiredAdmission.Kinds.Min(kind =>
                kind switch
            {
                CompleteLoadoutCandidateAdmissionKind.ExactReferenceParity =>
                    0,
                CompleteLoadoutCandidateAdmissionKind
                        .ReferenceDirectionVariant => 1,
                CompleteLoadoutCandidateAdmissionKind
                        .TacticalRoleSubstitution => 2,
                CompleteLoadoutCandidateAdmissionKind
                        .ContributionEquivalentInnerPower => 3,
                CompleteLoadoutCandidateAdmissionKind
                        .CurrentBaselineRetention => 4,
                _ => 9
            });
            return string.Join('|',
                priority.ToString(System.Globalization.CultureInfo
                    .InvariantCulture),
                CompleteLoadoutText.EnumKey(option.Skill.Category),
                CompleteLoadoutText.Number(option.EffectiveCost),
                option.IdentityKey);
        }

        private static string DominanceKey(CandidateOption option) =>
            string.Join('|',
                CompleteLoadoutText.EnumKey(option.Skill.Category),
                CompleteLoadoutText.Number(option.EffectiveCost),
                ContributionKey(option.Skill.SlotContribution),
                option.Entry?.Role is null
                    ? "NO_ROLE"
                    : string.Join(':',
                        CompleteLoadoutText.EnumKey(
                            option.Entry.Role.Purpose),
                        CompleteLoadoutText.EnumKey(
                            option.Entry.Role.Timing),
                        string.Join(',', option.Entry.Role.UseKinds.Select(
                            CompleteLoadoutText.EnumKey)),
                        string.Join(',', option.Entry.Role.RequiredMechanics
                            .Select(CompleteLoadoutText.EnumKey)),
                        string.Join(',', option.Entry.Role.TargetGoalCodes),
                        string.Join(',', option.Entry.Role
                            .TransitionIdentities.Select(item => item.Code)),
                        option.Entry.Role.LimitationIdentity));

        private static string ContributionKey(
            SkillSlotContribution value) => string.Join(':',
            CompleteLoadoutText.Number(value.Attack),
            CompleteLoadoutText.Number(value.Agility),
            CompleteLoadoutText.Number(value.Defense),
            CompleteLoadoutText.Number(value.Assistance),
            CompleteLoadoutText.Number(value.Generic));

        private static string SelectionKey(
            IEnumerable<CandidateOption> selected) => string.Join('+',
            selected.Select(option => option.IdentityKey)
                .Order(StringComparer.Ordinal));
    }

    private sealed record CandidateOption(
        CombatSkillSnapshot Skill,
        PracticeDirection Direction,
        TacticalCandidateDiscoveryEntry? Entry,
        CompleteLoadoutCandidateAdmission? Admission = null)
    {
        internal string IdentityKey => string.Join(':',
            CompleteLoadoutText.Number(Skill.SkillId),
            CompleteLoadoutText.EnumKey(Direction));

        internal int EffectiveCost => Entry?.EffectiveCost.Value
            ?? Math.Max(
                CombatSkillCostCalculator.MinimumEffectiveCost,
                Skill.GridCost.Value - (Skill.Mastered.Value ? 1 : 0));

        internal CompleteLoadoutCandidateAdmission RequiredAdmission =>
            Admission ?? throw new InvalidOperationException(
                "A candidate option must be admitted before search.");

        internal CandidateOption WithAdmission(
            CompleteLoadoutCandidateAdmissionKind kind,
            IEnumerable<string> evidence) => this with
            {
                Admission = new CompleteLoadoutCandidateAdmission(
                    Skill.SkillId,
                    Skill.Category,
                    Direction,
                    [kind],
                    evidence)
            };

        internal CandidateOption Merge(
            CompleteLoadoutCandidateAdmissionKind kind,
            IEnumerable<string> evidence) => this with
            {
                Admission = new CompleteLoadoutCandidateAdmission(
                    Skill.SkillId,
                    Skill.Category,
                    Direction,
                    Admission!.Kinds.Append(kind).Distinct(),
                    Admission.EvidenceReferences.Concat(evidence)
                        .Distinct(StringComparer.Ordinal))
            };
    }

    private static CompleteSelectedLoadout BuildSelectedLoadout(
        CompleteLoadoutExactReferenceEvaluation evaluation,
        GenericSlotAllocation allocation,
        TacticalExecutionContext context)
    {
        var categories = Enum.GetValues<SkillCategory>().Select(category =>
            new CompleteLoadoutCategorySelection(
                category,
                evaluation.ResolvedSkills.Where(skill =>
                    skill.Category == category)));
        var activeDefense = ActiveChoice(
            CompleteLoadoutActiveRoleKind.Defense,
            TacticalRoleUseKind.ActiveDefense,
            context.Proposed.ActiveDefenseSkillId,
            evaluation.ResolvedSkills);
        var activeAgility = ActiveChoice(
            CompleteLoadoutActiveRoleKind.Agility,
            TacticalRoleUseKind.ActiveAgility,
            context.Proposed.ActiveAgilitySkillId,
            evaluation.ResolvedSkills);
        var coverage = evaluation.ResolvedSkills
            .SelectMany(skill => skill.RoleAssignments.Select(assignment =>
                new
                {
                    Skill = skill,
                    Assignment = assignment
                }))
            .GroupBy(item => string.Join('|',
                CompleteLoadoutText.EnumKey(item.Assignment.Role.Kind),
                item.Assignment.Role.Code), StringComparer.Ordinal)
            .Select(group => new CompleteLoadoutTacticalRoleCoverage(
                group.First().Assignment.Role,
                CompleteLoadoutFeasibilityStatus.Satisfied,
                group.Select(item => item.Skill.SkillId).Distinct(),
                ["VERIFIED_TACTICAL_ROLE_SET"]));
        return new CompleteSelectedLoadout(
            categories,
            evaluation.DerivedBudgets!,
            allocation,
            activeDefense,
            activeAgility,
            coverage);
    }

    private static CompleteLoadoutActiveRoleChoice ActiveChoice(
        CompleteLoadoutActiveRoleKind kind,
        TacticalRoleUseKind useKind,
        TacticalContextFact<int> activeFact,
        IEnumerable<CompleteLoadoutSelectedSkill> selected)
    {
        if (!activeFact.IsAvailable)
        {
            return CompleteLoadoutActiveRoleChoice.None(kind);
        }

        var skill = selected.SingleOrDefault(item =>
            item.SkillId == activeFact.Value
            && item.RoleAssignments.Any(role => role.UseKind == useKind));
        return skill is null
            ? CompleteLoadoutActiveRoleChoice.None(kind)
            : CompleteLoadoutActiveRoleChoice.Selected(kind, skill.SkillId);
    }
}
