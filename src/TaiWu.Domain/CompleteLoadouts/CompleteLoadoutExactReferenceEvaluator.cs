using System.Collections.Immutable;
using TaiWu.Domain.CombatCounters;
using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.TacticalCombat;

namespace TaiWu.Domain.CompleteLoadouts;

public sealed record CompleteLoadoutExactReferenceEvaluation
{
    internal CompleteLoadoutExactReferenceEvaluation(
        CompleteLoadoutReferenceFeasibility feasibility,
        CompleteLoadoutExecutionReadiness executionReadiness,
        IEnumerable<CompleteLoadoutSelectedSkill> resolvedSkills,
        SlotBudgetSet? derivedBudgets)
    {
        Feasibility = feasibility
            ?? throw new ArgumentNullException(nameof(feasibility));
        ExecutionReadiness = executionReadiness
            ?? throw new ArgumentNullException(nameof(executionReadiness));
        ResolvedSkills = CompleteLoadoutText.CopyUnique(
            resolvedSkills,
            item => CompleteLoadoutText.Number(item.SkillId),
            "resolved exact-reference skill",
            nameof(resolvedSkills));
        DerivedBudgets = derivedBudgets;
    }

    public CompleteLoadoutReferenceFeasibility Feasibility { get; }

    public CompleteLoadoutExecutionReadiness ExecutionReadiness { get; }

    public ImmutableArray<CompleteLoadoutSelectedSkill> ResolvedSkills
    { get; }

    public SlotBudgetSet? DerivedBudgets { get; }
}

public static class CompleteLoadoutExactReferenceEvaluator
{
    private const string SaveEvidence = "SAVE_SNAPSHOT";
    private const string RuleEvidence = "VERIFIED_TACTICAL_RULE_SET";
    private const string ReferenceEvidence = "COMPLETE_LOADOUT_REFERENCE";
    private const string ObservationEvidence = "TACTICAL_EXECUTION_CONTEXT";

    public static CompleteLoadoutExactReferenceEvaluation Evaluate(
        CompleteLoadoutReference reference,
        PlayerCombatSnapshot player,
        TacticalExecutionContext context,
        TacticalCombatRuleResolution ruleResolution,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(ruleResolution);
        cancellationToken.ThrowIfCancellationRequested();
        ValidateResolution(context, ruleResolution);

        List<CompleteLoadoutFeasibilityFact> facts = [];
        List<CompleteLoadoutSelectedSkill> resolvedSkills = [];
        List<CompleteLoadoutManualPreparationStep> preparationSteps = [];
        List<ActiveRequirement> activeRequirements = [];
        AddSourceVersionFact(
            reference,
            context,
            ruleResolution,
            facts);

        foreach (var item in reference.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();
            EvaluateItem(
                reference,
                player,
                context,
                ruleResolution,
                item,
                facts,
                resolvedSkills,
                preparationSteps,
                activeRequirements);
        }

        AddActiveRoleFacts(activeRequirements, facts);
        var derivedBudgets = AddCoupledBudgetFacts(
            reference,
            player,
            context,
            facts,
            cancellationToken);
        var feasibility = new CompleteLoadoutReferenceFeasibility(
            reference.Fingerprint,
            facts);
        var readiness = feasibility.OverallStatus
            != CompleteLoadoutFeasibilityStatus.Satisfied
            ? CompleteLoadoutExecutionReadiness.NotFeasible()
            : preparationSteps.Count > 0
                ? CompleteLoadoutExecutionReadiness.AfterPreparation(
                    preparationSteps)
                : CompleteLoadoutExecutionReadiness.ReadyNow();
        return new CompleteLoadoutExactReferenceEvaluation(
            feasibility,
            readiness,
            resolvedSkills,
            derivedBudgets);
    }

    private static void ValidateResolution(
        TacticalExecutionContext context,
        TacticalCombatRuleResolution ruleResolution)
    {
        if (!string.Equals(
                context.RuleSetFingerprint,
                ruleResolution.RuleSetFingerprint,
                StringComparison.Ordinal)
            || context.RuleResolutionStatus != ruleResolution.Status)
        {
            throw new ArgumentException(
                "Exact reference evaluation requires the context's exact rule resolution.",
                nameof(ruleResolution));
        }
    }

    private static void AddSourceVersionFact(
        CompleteLoadoutReference reference,
        TacticalExecutionContext context,
        TacticalCombatRuleResolution ruleResolution,
        ICollection<CompleteLoadoutFeasibilityFact> facts)
    {
        var affected = reference.Items.Select(item => item.SkillId).ToArray();
        if (!context.GameDataVersion.IsAvailable)
        {
            facts.Add(Fact(
                context.GameDataVersion.ReasonIdentity,
                ContextStatus(context.GameDataVersion.State),
                CompleteLoadoutHardGateKind.SupportedSourceVersion,
                evidence: context.GameDataVersion.EvidenceIdentities,
                affectedSkillIds: affected));
            return;
        }

        if (!ruleResolution.IsResolved)
        {
            facts.Add(Fact(
                "TACTICAL_RULE_VERSION_UNSUPPORTED",
                CompleteLoadoutFeasibilityStatus.Unsupported,
                CompleteLoadoutHardGateKind.SupportedSourceVersion,
                evidence: [RuleEvidence, ReferenceEvidence],
                affectedSkillIds: affected));
            return;
        }

        var versionMatches = string.Equals(
                context.GameDataVersion.Value,
                ruleResolution.GameDataVersion,
                StringComparison.Ordinal)
            && string.Equals(
                reference.Source.SourceVersion,
                ruleResolution.GameDataVersion,
                StringComparison.Ordinal);
        facts.Add(Fact(
            versionMatches
                ? "SUPPORTED_SOURCE_VERSION_CONFIRMED"
                : "REFERENCE_SOURCE_VERSION_MISMATCH",
            versionMatches
                ? CompleteLoadoutFeasibilityStatus.Satisfied
                : CompleteLoadoutFeasibilityStatus.Unsupported,
            CompleteLoadoutHardGateKind.SupportedSourceVersion,
            evidence: [RuleEvidence, ReferenceEvidence],
            affectedSkillIds: affected));
    }

    private static void EvaluateItem(
        CompleteLoadoutReference reference,
        PlayerCombatSnapshot player,
        TacticalExecutionContext context,
        TacticalCombatRuleResolution ruleResolution,
        CompleteLoadoutReferenceItem item,
        ICollection<CompleteLoadoutFeasibilityFact> facts,
        ICollection<CompleteLoadoutSelectedSkill> resolvedSkills,
        ICollection<CompleteLoadoutManualPreparationStep> preparationSteps,
        ICollection<ActiveRequirement> activeRequirements)
    {
        var skill = player.LearnedSkills.SingleOrDefault(candidate =>
            candidate.SkillId == item.SkillId);
        if (skill is null)
        {
            facts.Add(ItemFact(
                item,
                "SKILL_OWNERSHIP_NOT_CONFIRMED",
                CompleteLoadoutFeasibilityStatus.Unsatisfied,
                CompleteLoadoutHardGateKind.Ownership,
                [SaveEvidence]));
            return;
        }

        facts.Add(ItemFact(
            item,
            "SKILL_OWNERSHIP_CONFIRMED",
            CompleteLoadoutFeasibilityStatus.Satisfied,
            CompleteLoadoutHardGateKind.Ownership,
            [SaveEvidence]));
        var categoryMatches = skill.Category == item.Category;
        facts.Add(ItemFact(
            item,
            categoryMatches
                ? "STABLE_SKILL_CATEGORY_CONFIRMED"
                : "STABLE_SKILL_CATEGORY_MISMATCH",
            categoryMatches
                ? CompleteLoadoutFeasibilityStatus.Satisfied
                : CompleteLoadoutFeasibilityStatus.Unsatisfied,
            CompleteLoadoutHardGateKind.Category,
            [SaveEvidence, ReferenceEvidence]));
        if (!categoryMatches)
        {
            return;
        }

        var direction = ResolveDirection(reference, item, skill);
        facts.Add(ItemFact(
            item,
            direction.ReasonCode,
            direction.Status,
            direction.Gate,
            [SaveEvidence, ReferenceEvidence],
            direction.Limitation));
        if (direction.PreparationStep is not null)
        {
            preparationSteps.Add(direction.PreparationStep);
        }

        if (!direction.Direction.HasValue)
        {
            AddDirectionIndependentFacts(
                item,
                skill,
                player,
                context,
                facts);
            return;
        }

        TacticalCandidateDiscoveryEntry? tacticalEntry = null;
        TacticalCandidateDiscovery.CostResult cost;
        if (direction.Direction is PracticeDirection.Direct
            or PracticeDirection.Reverse)
        {
            tacticalEntry = TacticalCandidateDiscovery.EvaluateKnownSkill(
                player,
                context,
                ruleResolution,
                skill,
                direction.Direction.Value);
            cost = new TacticalCandidateDiscovery.CostResult(
                tacticalEntry.EffectiveCost,
                tacticalEntry.Gates.Single(gate =>
                    gate.Kind == TacticalCandidateGateKind.EffectiveCost));
            AddSharedGateFacts(item, tacticalEntry, facts);
            AddTacticalRoleFacts(
                item,
                tacticalEntry,
                ruleResolution,
                facts,
                activeRequirements);
        }
        else
        {
            AddNeutralGateFacts(item, skill, facts);
            cost = TacticalCandidateDiscovery.EffectiveCost(
                player,
                context,
                skill);
            AddNeutralCapacityFacts(item, context, cost.Fact, facts);
        }

        AddLegendaryCostFact(item, context, cost, facts);
        AddExpectedCostFact(item, cost.Fact, facts);
        if (!cost.Fact.IsAvailable)
        {
            return;
        }

        if (direction.PreparationStep is not null)
        {
            facts.Add(ItemFact(
                item,
                "TACTICAL_EFFECT_DEFERRED_UNTIL_MANUAL_PREPARATION",
                CompleteLoadoutFeasibilityStatus.Satisfied,
                CompleteLoadoutHardGateKind.RawEffect,
                [SaveEvidence, ReferenceEvidence],
                new Limitation(
                    CompleteLoadoutFeasibilityLimitationKind
                        .ManualPreparation,
                    "EFFECT_UNAVAILABLE_UNTIL_BREAKTHROUGH")));
        }

        var assignments = tacticalEntry?.Role is null
            || direction.PreparationStep is not null
            ? []
            : tacticalEntry.Role.UseKinds.Select(useKind =>
                new CompleteLoadoutRoleAssignment(
                    tacticalEntry.Role.Identity,
                    useKind));
        if (direction.Status == CompleteLoadoutFeasibilityStatus.Satisfied)
        {
            resolvedSkills.Add(new CompleteLoadoutSelectedSkill(
                item.SkillId,
                item.Category,
                direction.Direction.Value,
                cost.Fact.Value,
                assignments));
        }
    }

    private static DirectionResolution ResolveDirection(
        CompleteLoadoutReference reference,
        CompleteLoadoutReferenceItem item,
        CombatSkillSnapshot skill)
    {
        if (item.Direction.State
            == CompleteLoadoutDirectionRequirementState.Unknown)
        {
            return DirectionResolution.Unresolved(
                "REFERENCE_DIRECTION_UNKNOWN",
                CompleteLoadoutFeasibilityStatus.Unknown,
                CompleteLoadoutHardGateKind.Direction);
        }

        if (item.Direction.State
            == CompleteLoadoutDirectionRequirementState.AnyVerified)
        {
            if (skill.Direction.IsAvailable)
            {
                return DirectionResolution.Ready(
                    skill.Direction.Value,
                    "CURRENT_DIRECTION_VERIFIED");
            }

            if (skill.BreakthroughDirections.IsAvailable)
            {
                var completed = skill.BreakthroughDirections.Value
                    .CompletedDirections
                    .OrderBy(value => value)
                    .FirstOrDefault();
                if (completed is PracticeDirection.Direct
                    or PracticeDirection.Reverse)
                {
                    return DirectionResolution.Ready(
                        completed,
                        "COMPLETED_DIRECTION_VERIFIED");
                }

                var available = skill.BreakthroughDirections.Value
                    .AvailableDirections
                    .OrderBy(value => value)
                    .FirstOrDefault();
                if (available is PracticeDirection.Direct
                    or PracticeDirection.Reverse)
                {
                    return PreparedOrRejected(
                        reference,
                        item,
                        available,
                        "IMMEDIATE_BREAKTHROUGH_DIRECTION_CONFIRMED");
                }

                return DirectionResolution.Unresolved(
                    "NO_VERIFIED_DIRECTION_AVAILABLE",
                    CompleteLoadoutFeasibilityStatus.Unsatisfied,
                    CompleteLoadoutHardGateKind.Direction);
            }

            return DirectionResolution.Unresolved(
                "PRACTICE_DIRECTION_UNKNOWN",
                CompleteLoadoutFeasibilityStatus.Unknown,
                CompleteLoadoutHardGateKind.Direction);
        }

        var required = item.Direction.Direction!.Value;
        if (skill.Direction.IsAvailable
            && skill.Direction.Value == required)
        {
            return DirectionResolution.Ready(
                required,
                "ACTIVE_DIRECTION_CONFIRMED");
        }

        if (required == PracticeDirection.Neutral)
        {
            return skill.Direction.IsAvailable
                ? DirectionResolution.Unresolved(
                    "NEUTRAL_DIRECTION_NOT_ACTIVE",
                    CompleteLoadoutFeasibilityStatus.Unsatisfied,
                    CompleteLoadoutHardGateKind.Direction,
                    required)
                : DirectionResolution.Unresolved(
                    "NEUTRAL_DIRECTION_UNKNOWN",
                    CompleteLoadoutFeasibilityStatus.Unknown,
                    CompleteLoadoutHardGateKind.Direction,
                    required);
        }

        if (!skill.BreakthroughDirections.IsAvailable)
        {
            return DirectionResolution.Unresolved(
                "BREAKTHROUGH_DIRECTION_UNKNOWN",
                CompleteLoadoutFeasibilityStatus.Unknown,
                CompleteLoadoutHardGateKind.Breakthrough,
                required);
        }

        var breakthrough = skill.BreakthroughDirections.Value;
        if (breakthrough.HasCompleted(required))
        {
            return DirectionResolution.Ready(
                required,
                "COMPLETED_DIRECTION_CHANGE_CONFIRMED");
        }

        if (breakthrough.Includes(required))
        {
            return PreparedOrRejected(
                reference,
                item,
                required,
                "IMMEDIATE_BREAKTHROUGH_DIRECTION_CONFIRMED");
        }

        return DirectionResolution.Unresolved(
            breakthrough.CanBreakthroughNow
                ? "REQUESTED_BREAKTHROUGH_DIRECTION_UNAVAILABLE"
                : "BREAKTHROUGH_NOT_IMMEDIATELY_AVAILABLE",
            CompleteLoadoutFeasibilityStatus.Unsatisfied,
            CompleteLoadoutHardGateKind.Breakthrough,
            required);
    }

    private static DirectionResolution PreparedOrRejected(
        CompleteLoadoutReference reference,
        CompleteLoadoutReferenceItem item,
        PracticeDirection direction,
        string reasonCode)
    {
        if (reference.PreparationHorizon
            == CompleteLoadoutPreparationHorizon.ReadyNowOnly)
        {
            return DirectionResolution.Unresolved(
                "BREAKTHROUGH_OUTSIDE_PREPARATION_HORIZON",
                CompleteLoadoutFeasibilityStatus.Unsatisfied,
                CompleteLoadoutHardGateKind.Breakthrough,
                direction);
        }

        return DirectionResolution.Prepared(
            direction,
            reasonCode,
            new CompleteLoadoutManualPreparationStep(
                "COMPLETE_VERIFIED_BREAKTHROUGH",
                item.SkillId,
                direction,
                [SaveEvidence]));
    }

    private static void AddSharedGateFacts(
        CompleteLoadoutReferenceItem item,
        TacticalCandidateDiscoveryEntry entry,
        ICollection<CompleteLoadoutFeasibilityFact> facts)
    {
        var parityOnly = item.RoleIntents.All(intent =>
            intent.Kind != CompleteLoadoutRoleIntentKind.Tactical);
        foreach (var gate in entry.Gates.Where(gate =>
                     gate.Kind is not TacticalCandidateGateKind.Ownership
                         and not TacticalCandidateGateKind.Direction
                         and not TacticalCandidateGateKind.EffectiveCost
                         and not TacticalCandidateGateKind.CurrentRetention))
        {
            if (parityOnly && gate.Kind is
                TacticalCandidateGateKind.RawEffect
                or TacticalCandidateGateKind.TacticalRole
                or TacticalCandidateGateKind.RuleEvidence
                or TacticalCandidateGateKind.ExecutionRequirements
                or TacticalCandidateGateKind.InnerPowerBacklash)
            {
                facts.Add(ItemFact(
                    item,
                    "REFERENCE_PARITY_GATE_NOT_APPLICABLE",
                    CompleteLoadoutFeasibilityStatus.Satisfied,
                    MapGate(gate.Kind),
                    [ReferenceEvidence]));
                continue;
            }

            facts.Add(ItemFact(
                item,
                gate.ReasonIdentity,
                GateStatus(gate.State),
                MapGate(gate.Kind),
                gate.EvidenceIdentities,
                gate.Kind == TacticalCandidateGateKind.TacticalRole
                    && entry.Role is not null
                    ? new Limitation(
                        CompleteLoadoutFeasibilityLimitationKind
                            .VerifiedRuleLimitation,
                        entry.Role.LimitationIdentity)
                    : null));
        }
    }

    private static void AddTacticalRoleFacts(
        CompleteLoadoutReferenceItem item,
        TacticalCandidateDiscoveryEntry entry,
        TacticalCombatRuleResolution ruleResolution,
        ICollection<CompleteLoadoutFeasibilityFact> facts,
        ICollection<ActiveRequirement> activeRequirements)
    {
        var expected = item.RoleIntents
            .Where(intent => intent.Kind == CompleteLoadoutRoleIntentKind.Tactical)
            .Select(intent => intent.TacticalRole!)
            .ToArray();
        if (expected.Length == 0 || entry.Role is null)
        {
            return;
        }

        var matches = expected.Any(role =>
            role.Kind == entry.Role.Identity.Kind
            && string.Equals(
                role.Code,
                entry.Role.Identity.Code,
                StringComparison.Ordinal));
        facts.Add(ItemFact(
            item,
            matches
                ? "EXACT_TACTICAL_ROLE_IDENTITY_CONFIRMED"
                : "TACTICAL_ROLE_IDENTITY_MISMATCH",
            matches
                ? CompleteLoadoutFeasibilityStatus.Satisfied
                : CompleteLoadoutFeasibilityStatus.Unsatisfied,
            CompleteLoadoutHardGateKind.TacticalRole,
            [RuleEvidence, ReferenceEvidence]));
        if (!matches)
        {
            return;
        }

        var rule = ruleResolution.Roles.Single(match =>
            match.Rule.SkillId == entry.SkillId
            && match.Rule.Direction == entry.Direction).Rule;
        foreach (var requirement in rule.SharedCounter?.Requirements
                     .OfType<SkillActivationRequirement>() ?? [])
        {
            if (requirement.RequiredState is
                SkillActivationState.ActiveDefense
                or SkillActivationState.ActiveAgility)
            {
                activeRequirements.Add(new ActiveRequirement(
                    requirement.RequiredState,
                    requirement.SkillId,
                    item.SkillId,
                    rule.UseKinds.Contains(
                        TacticalRoleUseKind.SwitchOnlyBackup)));
            }
        }
    }

    private static void AddNeutralGateFacts(
        CompleteLoadoutReferenceItem item,
        CombatSkillSnapshot skill,
        ICollection<CompleteLoadoutFeasibilityFact> facts)
    {
        var mastery = TacticalCandidateDiscovery.Mastery(skill);
        facts.Add(ItemFact(
            item,
            mastery.ReasonIdentity,
            GateStatus(mastery.State),
            CompleteLoadoutHardGateKind.Mastery,
            mastery.EvidenceIdentities));
        var tactical = item.RoleIntents.Any(intent =>
            intent.Kind == CompleteLoadoutRoleIntentKind.Tactical);
        facts.Add(ItemFact(
            item,
            tactical
                ? "NEUTRAL_DIRECTION_HAS_NO_TACTICAL_EFFECT"
                : "NEUTRAL_RAW_EFFECT_NOT_APPLICABLE",
            tactical
                ? CompleteLoadoutFeasibilityStatus.Unsatisfied
                : CompleteLoadoutFeasibilityStatus.Satisfied,
            CompleteLoadoutHardGateKind.RawEffect,
            [SaveEvidence, ReferenceEvidence]));
        facts.Add(ItemFact(
            item,
            tactical
                ? "NEUTRAL_DIRECTION_HAS_NO_TACTICAL_ROLE"
                : "NEUTRAL_TACTICAL_ROLE_NOT_APPLICABLE",
            tactical
                ? CompleteLoadoutFeasibilityStatus.Unsatisfied
                : CompleteLoadoutFeasibilityStatus.Satisfied,
            CompleteLoadoutHardGateKind.TacticalRole,
            [SaveEvidence, ReferenceEvidence]));
        foreach (var gate in new[]
                 {
                     CompleteLoadoutHardGateKind.RuleEvidence,
                     CompleteLoadoutHardGateKind.ExecutionRequirements,
                     CompleteLoadoutHardGateKind.InnerPowerBacklash
                 })
        {
            facts.Add(ItemFact(
                item,
                "NEUTRAL_TACTICAL_GATE_NOT_APPLICABLE",
                CompleteLoadoutFeasibilityStatus.Satisfied,
                gate,
                [ReferenceEvidence]));
        }

    }

    private static void AddDirectionIndependentFacts(
        CompleteLoadoutReferenceItem item,
        CombatSkillSnapshot skill,
        PlayerCombatSnapshot player,
        TacticalExecutionContext context,
        ICollection<CompleteLoadoutFeasibilityFact> facts)
    {
        var mastery = TacticalCandidateDiscovery.Mastery(skill);
        facts.Add(ItemFact(
            item,
            mastery.ReasonIdentity,
            GateStatus(mastery.State),
            CompleteLoadoutHardGateKind.Mastery,
            mastery.EvidenceIdentities));
        var cost = TacticalCandidateDiscovery.EffectiveCost(
            player,
            context,
            skill);
        AddNeutralCapacityFacts(item, context, cost.Fact, facts);
        AddLegendaryCostFact(item, context, cost, facts);
        AddExpectedCostFact(item, cost.Fact, facts);
        var tactical = item.RoleIntents.Any(intent =>
            intent.Kind == CompleteLoadoutRoleIntentKind.Tactical);
        foreach (var gate in new[]
                 {
                     CompleteLoadoutHardGateKind.RawEffect,
                     CompleteLoadoutHardGateKind.TacticalRole,
                     CompleteLoadoutHardGateKind.RuleEvidence,
                     CompleteLoadoutHardGateKind.ExecutionRequirements,
                     CompleteLoadoutHardGateKind.InnerPowerBacklash
                 })
        {
            facts.Add(ItemFact(
                item,
                tactical
                    ? "TACTICAL_GATE_DEPENDS_ON_UNKNOWN_DIRECTION"
                    : "REFERENCE_PARITY_GATE_NOT_APPLICABLE",
                tactical
                    ? CompleteLoadoutFeasibilityStatus.Unknown
                    : CompleteLoadoutFeasibilityStatus.Satisfied,
                gate,
                [ReferenceEvidence]));
        }
    }

    private static void AddNeutralCapacityFacts(
        CompleteLoadoutReferenceItem item,
        TacticalExecutionContext context,
        TacticalContextFact<int> cost,
        ICollection<CompleteLoadoutFeasibilityFact> facts)
    {
        var category = TacticalCandidateDiscovery.CategoryCapacityGate(
            context,
            item.Category,
            cost);
        facts.Add(ItemFact(
            item,
            category.ReasonIdentity,
            GateStatus(category.State),
            CompleteLoadoutHardGateKind.CategoryCapacity,
            category.EvidenceIdentities));
        var universal = TacticalCandidateDiscovery.UniversalSlotGate(
            context,
            item.Category);
        facts.Add(ItemFact(
            item,
            universal.ReasonIdentity,
            GateStatus(universal.State),
            CompleteLoadoutHardGateKind.UniversalSlots,
            universal.EvidenceIdentities));
    }

    private static void AddLegendaryCostFact(
        CompleteLoadoutReferenceItem item,
        TacticalExecutionContext context,
        TacticalCandidateDiscovery.CostResult cost,
        ICollection<CompleteLoadoutFeasibilityFact> facts)
    {
        var knownWithoutAssignment = context.Current.LegendaryCostSlots.IsAvailable
            && context.Current.LegendaryCostSlots.Value.IsEmpty;
        var status = context.Proposed.LegendaryCostAssignments.IsAvailable
            || knownWithoutAssignment
                ? CompleteLoadoutFeasibilityStatus.Satisfied
                : ContextStatus(
                    context.Proposed.LegendaryCostAssignments.State);
        facts.Add(ItemFact(
            item,
            status == CompleteLoadoutFeasibilityStatus.Satisfied
                ? "LEGENDARY_COST_EVIDENCE_VERIFIED"
                : context.Proposed.LegendaryCostAssignments.ReasonIdentity,
            status,
            CompleteLoadoutHardGateKind.LegendaryCost,
            cost.Fact.EvidenceIdentities));
    }

    private static void AddExpectedCostFact(
        CompleteLoadoutReferenceItem item,
        TacticalContextFact<int> cost,
        ICollection<CompleteLoadoutFeasibilityFact> facts)
    {
        if (!cost.IsAvailable)
        {
            facts.Add(ItemFact(
                item,
                cost.ReasonIdentity,
                ContextStatus(cost.State),
                CompleteLoadoutHardGateKind.EffectiveCost,
                cost.EvidenceIdentities));
            return;
        }

        var matches = item.EffectiveCost.State
                == CompleteLoadoutEffectiveCostState.Unknown
            || item.EffectiveCost.Value == cost.Value;
        facts.Add(ItemFact(
            item,
            matches
                ? "EFFECTIVE_COST_VERIFIED"
                : "REFERENCE_EFFECTIVE_COST_MISMATCH",
            matches
                ? CompleteLoadoutFeasibilityStatus.Satisfied
                : CompleteLoadoutFeasibilityStatus.Unsatisfied,
            CompleteLoadoutHardGateKind.EffectiveCost,
            [SaveEvidence, ReferenceEvidence]));
    }

    private static void AddActiveRoleFacts(
        IEnumerable<ActiveRequirement> requirements,
        ICollection<CompleteLoadoutFeasibilityFact> facts)
    {
        foreach (var group in requirements.GroupBy(item => item.State))
        {
            var affected = group.Select(item => item.ReferenceSkillId)
                .Distinct()
                .ToArray();
            var compatible = group
                .Where(item => !item.AllowsDeferredActivation)
                .Select(item => item.RequiredSkillId)
                .Distinct()
                .Count() <= 1;
            var roleCode = group.Key switch
            {
                SkillActivationState.ActiveDefense => "ACTIVE_DEFENSE",
                SkillActivationState.ActiveAgility => "ACTIVE_AGILITY",
                _ => throw new ArgumentOutOfRangeException(nameof(requirements))
            };
            facts.Add(Fact(
                compatible
                    ? $"{roleCode}_ROLE_COMPATIBLE"
                    : $"{roleCode}_ROLE_CONFLICT",
                compatible
                    ? CompleteLoadoutFeasibilityStatus.Satisfied
                    : CompleteLoadoutFeasibilityStatus.Unsatisfied,
                CompleteLoadoutHardGateKind.ActiveRole,
                evidence: [RuleEvidence],
                affectedSkillIds: affected));
        }
    }

    private static SlotBudgetSet? AddCoupledBudgetFacts(
        CompleteLoadoutReference reference,
        PlayerCombatSnapshot player,
        TacticalExecutionContext context,
        ICollection<CompleteLoadoutFeasibilityFact> facts,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var allIds = reference.Items.Select(item => item.SkillId).ToArray();
        if (!context.Proposed.UniversalSlotAllocation.IsAvailable)
        {
            facts.Add(Fact(
                context.Proposed.UniversalSlotAllocation.ReasonIdentity,
                ContextStatus(context.Proposed.UniversalSlotAllocation.State),
                CompleteLoadoutHardGateKind.UniversalSlots,
                evidence: context.Proposed.UniversalSlotAllocation
                    .EvidenceIdentities,
                affectedSkillIds: allIds));
            return null;
        }

        if (!context.Current.SlotBudgets.IsAvailable)
        {
            facts.Add(Fact(
                context.Current.SlotBudgets.ReasonIdentity,
                ContextStatus(context.Current.SlotBudgets.State),
                CompleteLoadoutHardGateKind.CategoryCapacity,
                evidence: context.Current.SlotBudgets.EvidenceIdentities,
                affectedSkillIds: allIds));
            return null;
        }

        if (!context.Current.UniversalSlotAllocation.IsAvailable)
        {
            facts.Add(Fact(
                context.Current.UniversalSlotAllocation.ReasonIdentity,
                ContextStatus(context.Current.UniversalSlotAllocation.State),
                CompleteLoadoutHardGateKind.UniversalSlots,
                evidence: context.Current.UniversalSlotAllocation
                    .EvidenceIdentities,
                affectedSkillIds: allIds));
            return null;
        }

        if (reference.UniversalTarget.State
            != CompleteLoadoutUniversalTargetState.Known)
        {
            facts.Add(Fact(
                "REFERENCE_UNIVERSAL_ALLOCATION_UNKNOWN",
                CompleteLoadoutFeasibilityStatus.Unknown,
                CompleteLoadoutHardGateKind.UniversalSlots,
                evidence: [ReferenceEvidence],
                affectedSkillIds: allIds));
            return null;
        }

        var learned = player.LearnedSkills.ToDictionary(item => item.SkillId);
        if (reference.Items.Any(item =>
                !learned.TryGetValue(item.SkillId, out var skill)
                || skill.Category != item.Category))
        {
            facts.Add(Fact(
                "COUPLED_CAPACITY_DEPENDS_ON_UNRESOLVED_REFERENCE_ITEMS",
                CompleteLoadoutFeasibilityStatus.Unsatisfied,
                CompleteLoadoutHardGateKind.InnerPowerContribution,
                evidence: [SaveEvidence, ReferenceEvidence],
                affectedSkillIds: allIds));
            return null;
        }

        var assignments = KnownLegendaryAssignments(context);
        if (assignments is null)
        {
            facts.Add(Fact(
                context.Proposed.LegendaryCostAssignments.ReasonIdentity,
                ContextStatus(
                    context.Proposed.LegendaryCostAssignments.State),
                CompleteLoadoutHardGateKind.LegendaryCost,
                evidence: context.Proposed.LegendaryCostAssignments
                    .EvidenceIdentities,
                affectedSkillIds: allIds));
            return null;
        }

        var loadout = Loadout(reference);
        var allocation = reference.UniversalTarget.Allocation!;
        if (context.Proposed.UniversalSlotAllocation.Value != allocation)
        {
            facts.Add(Fact(
                "REFERENCE_UNIVERSAL_ALLOCATION_MISMATCH",
                CompleteLoadoutFeasibilityStatus.Unsatisfied,
                CompleteLoadoutHardGateKind.UniversalSlots,
                evidence: [ObservationEvidence, ReferenceEvidence],
                affectedSkillIds: allIds));
            return null;
        }

        var expectedUniversalTotal = CombatSlotBudgetCalculator
            .CalculateProposedGenericSlotTotal(
                player,
                loadout,
                context.Current.UniversalSlotAllocation.Value);
        var universalMatches = allocation.TotalSlots
            == expectedUniversalTotal;
        facts.Add(Fact(
            universalMatches
                ? "COUPLED_UNIVERSAL_TOTAL_VERIFIED"
                : "COUPLED_UNIVERSAL_TOTAL_MISMATCH",
            universalMatches
                ? CompleteLoadoutFeasibilityStatus.Satisfied
                : CompleteLoadoutFeasibilityStatus.Unsatisfied,
            CompleteLoadoutHardGateKind.InnerPowerContribution,
            evidence: [SaveEvidence, ObservationEvidence, ReferenceEvidence],
            affectedSkillIds: allIds));
        if (!universalMatches)
        {
            return null;
        }

        SlotBudgetSet derived;
        try
        {
            derived = CombatSlotBudgetCalculator
                .CalculateProposedFromObservedBaseline(
                    player,
                    loadout,
                    allocation,
                    context.Current.SlotBudgets.Value,
                    context.Current.UniversalSlotAllocation.Value,
                    assignments);
        }
        catch (Exception exception)
            when (exception is ArgumentException or OverflowException)
        {
            facts.Add(Fact(
                "COUPLED_CATEGORY_CAPACITY_REJECTED",
                CompleteLoadoutFeasibilityStatus.Unsatisfied,
                CompleteLoadoutHardGateKind.CategoryCapacity,
                evidence:
                [
                    SaveEvidence,
                    ObservationEvidence,
                    ReferenceEvidence,
                    $"ERROR:{exception.GetType().Name.ToUpperInvariant()}"
                ],
                affectedSkillIds: allIds));
            return null;
        }

        foreach (var objective in reference.Categories)
        {
            var budget = derived[objective.Category];
            var affected = objective.Items.Select(item => item.SkillId)
                .Concat(reference[SkillCategory.Neigong].Items.Select(
                    item => item.SkillId))
                .Distinct()
                .ToArray();
            if (objective.DisplayedBudget.State
                != CompleteLoadoutBudgetTargetState.Known)
            {
                facts.Add(Fact(
                    "REFERENCE_CATEGORY_BUDGET_UNKNOWN",
                    CompleteLoadoutFeasibilityStatus.Unknown,
                    CompleteLoadoutHardGateKind.CategoryCapacity,
                    objective.Category,
                    evidence: [ReferenceEvidence],
                    affectedSkillIds: affected));
                continue;
            }

            var matches = budget.Used.IsAvailable
                && budget.Used.Value == objective.DisplayedBudget.Used
                && budget.Capacity == objective.DisplayedBudget.Capacity;
            facts.Add(Fact(
                matches
                    ? "COUPLED_CATEGORY_BUDGET_VERIFIED"
                    : "COUPLED_CATEGORY_BUDGET_MISMATCH",
                matches
                    ? CompleteLoadoutFeasibilityStatus.Satisfied
                    : CompleteLoadoutFeasibilityStatus.Unsatisfied,
                CompleteLoadoutHardGateKind.CategoryCapacity,
                objective.Category,
                evidence:
                [SaveEvidence, ObservationEvidence, ReferenceEvidence],
                affectedSkillIds: affected));
        }

        return derived;
    }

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

    private static CombatLoadoutSnapshot Loadout(
        CompleteLoadoutReference reference) => new(
        reference[SkillCategory.Neigong].Items.Select(item => item.SkillId),
        reference[SkillCategory.Attack].Items.Select(item => item.SkillId),
        reference[SkillCategory.Agility].Items.Select(item => item.SkillId),
        reference[SkillCategory.Defense].Items.Select(item => item.SkillId),
        reference[SkillCategory.Assistance].Items.Select(item => item.SkillId));

    private static CompleteLoadoutHardGateKind MapGate(
        TacticalCandidateGateKind kind) => kind switch
        {
            TacticalCandidateGateKind.Ownership =>
                CompleteLoadoutHardGateKind.Ownership,
            TacticalCandidateGateKind.Mastery =>
                CompleteLoadoutHardGateKind.Mastery,
            TacticalCandidateGateKind.Direction =>
                CompleteLoadoutHardGateKind.Direction,
            TacticalCandidateGateKind.RawEffect =>
                CompleteLoadoutHardGateKind.RawEffect,
            TacticalCandidateGateKind.TacticalRole =>
                CompleteLoadoutHardGateKind.TacticalRole,
            TacticalCandidateGateKind.RuleEvidence =>
                CompleteLoadoutHardGateKind.RuleEvidence,
            TacticalCandidateGateKind.ExecutionRequirements =>
                CompleteLoadoutHardGateKind.ExecutionRequirements,
            TacticalCandidateGateKind.InnerPowerBacklash =>
                CompleteLoadoutHardGateKind.InnerPowerBacklash,
            TacticalCandidateGateKind.EffectiveCost =>
                CompleteLoadoutHardGateKind.EffectiveCost,
            TacticalCandidateGateKind.CategoryCapacity =>
                CompleteLoadoutHardGateKind.CategoryCapacity,
            TacticalCandidateGateKind.UniversalSlots =>
                CompleteLoadoutHardGateKind.UniversalSlots,
            TacticalCandidateGateKind.CurrentRetention =>
                CompleteLoadoutHardGateKind.StableIdentity,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

    private static CompleteLoadoutFeasibilityStatus GateStatus(
        TacticalCandidateGateState state) => state switch
        {
            TacticalCandidateGateState.Passed
                or TacticalCandidateGateState.NotApplicable =>
                    CompleteLoadoutFeasibilityStatus.Satisfied,
            TacticalCandidateGateState.Failed =>
                CompleteLoadoutFeasibilityStatus.Unsatisfied,
            TacticalCandidateGateState.Unknown =>
                CompleteLoadoutFeasibilityStatus.Unknown,
            TacticalCandidateGateState.Unsupported =>
                CompleteLoadoutFeasibilityStatus.Unsupported,
            TacticalCandidateGateState.Conflicting =>
                CompleteLoadoutFeasibilityStatus.Conflicting,
            _ => throw new ArgumentOutOfRangeException(nameof(state))
        };

    private static CompleteLoadoutFeasibilityStatus ContextStatus(
        TacticalContextFactState state) => state switch
        {
            TacticalContextFactState.Available =>
                CompleteLoadoutFeasibilityStatus.Satisfied,
            TacticalContextFactState.Unknown =>
                CompleteLoadoutFeasibilityStatus.Unknown,
            TacticalContextFactState.Unsupported =>
                CompleteLoadoutFeasibilityStatus.Unsupported,
            TacticalContextFactState.Conflicting =>
                CompleteLoadoutFeasibilityStatus.Conflicting,
            _ => throw new ArgumentOutOfRangeException(nameof(state))
        };

    private static CompleteLoadoutFeasibilityFact ItemFact(
        CompleteLoadoutReferenceItem item,
        string code,
        CompleteLoadoutFeasibilityStatus status,
        CompleteLoadoutHardGateKind gate,
        IEnumerable<string> evidence,
        Limitation? limitation = null) => Fact(
        code,
        status,
        gate,
        item.Category,
        item.SkillId,
        evidence,
        limitation);

    private static CompleteLoadoutFeasibilityFact Fact(
        string code,
        CompleteLoadoutFeasibilityStatus status,
        CompleteLoadoutHardGateKind gate,
        SkillCategory? category = null,
        int? skillId = null,
        IEnumerable<string>? evidence = null,
        Limitation? limitation = null,
        IEnumerable<int>? affectedSkillIds = null) => new(
        code,
        status,
        category,
        skillId,
        evidence,
        gate,
        limitation?.Kind,
        limitation?.Code,
        affectedSkillIds);

    private sealed record DirectionResolution(
        CompleteLoadoutFeasibilityStatus Status,
        CompleteLoadoutHardGateKind Gate,
        string ReasonCode,
        PracticeDirection? Direction,
        CompleteLoadoutManualPreparationStep? PreparationStep,
        Limitation? Limitation)
    {
        internal static DirectionResolution Ready(
            PracticeDirection direction,
            string reasonCode) => new(
            CompleteLoadoutFeasibilityStatus.Satisfied,
            CompleteLoadoutHardGateKind.Direction,
            reasonCode,
            direction,
            null,
            null);

        internal static DirectionResolution Prepared(
            PracticeDirection direction,
            string reasonCode,
            CompleteLoadoutManualPreparationStep step) => new(
            CompleteLoadoutFeasibilityStatus.Satisfied,
            CompleteLoadoutHardGateKind.Breakthrough,
            reasonCode,
            direction,
            step,
            new Limitation(
                CompleteLoadoutFeasibilityLimitationKind.ManualPreparation,
                "EFFECT_UNAVAILABLE_UNTIL_BREAKTHROUGH"));

        internal static DirectionResolution Unresolved(
            string reasonCode,
            CompleteLoadoutFeasibilityStatus status,
            CompleteLoadoutHardGateKind gate,
            PracticeDirection? evaluationDirection = null) => new(
            status,
            gate,
            reasonCode,
            evaluationDirection,
            null,
            null);
    }

    private sealed record Limitation(
        CompleteLoadoutFeasibilityLimitationKind Kind,
        string Code);

    private sealed record ActiveRequirement(
        SkillActivationState State,
        int RequiredSkillId,
        int ReferenceSkillId,
        bool AllowsDeferredActivation);
}
