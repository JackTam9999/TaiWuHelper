using NSubstitute;
using TaiWu.Application.CombatSnapshots;
using TaiWu.Application.TacticalCombat;
using TaiWu.Domain.CompleteLoadouts;
using TaiWu.Domain.CombatRecommendations;
using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.TacticalCombat;
using Xunit;

namespace TaiWu.Application.UnitTests.TacticalCombat;

public sealed class CompleteLoadoutGoldenVerticalTests
{
    private static readonly TacticalCombatRuleSet Rules =
        VerifiedTacticalCombatRuleSets.CurrentLaterMagicSound;

    private static readonly GenericSlotAllocation GoldenAllocation =
        new(8, 2, 4, 0, 2);

    private static readonly SkillSpec[] GoldenSkills =
    [
        new(0, SkillCategory.Neigong, PracticeDirection.Direct, 1,
            106, 832, CombatSkillElement.Mixed,
            new SkillSlotContribution(0, 0, 0, 0, 4)),
        new(105, SkillCategory.Neigong, PracticeDirection.Reverse, 1,
            97, 823, CombatSkillElement.Mixed,
            new SkillSlotContribution(2, 1, 0, 0, 0)),
        new(5, SkillCategory.Neigong, PracticeDirection.Direct, 1,
            1, 727, CombatSkillElement.Mixed,
            new SkillSlotContribution(1, 0, 2, 0, 0)),
        new(41, SkillCategory.Neigong, PracticeDirection.Direct, 1,
            36, 762, CombatSkillElement.Mixed,
            new SkillSlotContribution(0, 0, 2, 0, 1)),
        new(42, SkillCategory.Neigong, PracticeDirection.Direct, 1,
            37, 763, CombatSkillElement.Mixed,
            new SkillSlotContribution(1, 0, 2, 0, 0)),
        new(40, SkillCategory.Neigong, PracticeDirection.Reverse, 1,
            35, 761, CombatSkillElement.Mixed,
            new SkillSlotContribution(2, 0, 1, 0, 0)),
        new(604, SkillCategory.Attack, PracticeDirection.Reverse, 3,
            338, 1064, CombatSkillElement.Metal),
        new(686, SkillCategory.Attack, PracticeDirection.Reverse, 2,
            696, 1422, CombatSkillElement.Fire),
        new(602, SkillCategory.Attack, PracticeDirection.Reverse, 2,
            336, 1062, CombatSkillElement.Metal),
        new(616, SkillCategory.Attack, PracticeDirection.Reverse, 1,
            525, 1251, CombatSkillElement.Metal),
        new(599, SkillCategory.Attack, PracticeDirection.Reverse, 1,
            333, 1059, CombatSkillElement.Metal),
        new(134, SkillCategory.Agility, PracticeDirection.Reverse, 3,
            247, 973, CombatSkillElement.Water),
        new(150, SkillCategory.Agility, PracticeDirection.Reverse, 1,
            263, 989, CombatSkillElement.Wood),
        new(151, SkillCategory.Agility, PracticeDirection.Reverse, 1,
            264, 990, CombatSkillElement.Wood),
        new(147, SkillCategory.Agility, PracticeDirection.Reverse, 1,
            260, 986, CombatSkillElement.Metal),
        new(148, SkillCategory.Agility, PracticeDirection.Reverse, 1,
            261, 987, CombatSkillElement.Metal),
        new(295, SkillCategory.Defense, PracticeDirection.Reverse, 3,
            193, 919, CombatSkillElement.Metal),
        new(303, SkillCategory.Defense, PracticeDirection.Reverse, 3,
            201, 927, CombatSkillElement.Wood),
        new(2, SkillCategory.Defense, PracticeDirection.Direct, 1,
            1739, 1740, CombatSkillElement.Mixed),
        new(289, SkillCategory.Defense, PracticeDirection.Reverse, 1,
            187, 913, CombatSkillElement.Metal),
        new(267, SkillCategory.Assistance, PracticeDirection.Direct, 1,
            165, 891, CombatSkillElement.Water),
        new(265, SkillCategory.Assistance, PracticeDirection.Reverse, 1,
            163, 889, CombatSkillElement.Water),
        new(280, SkillCategory.Assistance, PracticeDirection.Reverse, 1,
            178, 904, CombatSkillElement.Mixed),
        new(252, SkillCategory.Assistance, PracticeDirection.Direct, 1,
            150, 876, CombatSkillElement.Metal)
    ];

    [Fact]
    public async Task Registered_golden_reference_is_exact_stable_and_bounded()
    {
        var snapshot = Snapshot();
        var snapshotRequest = new CombatSnapshotReadRequest(
            "sanitized-e9-golden.sav",
            snapshot.Target.CharacterId);
        var request = Request(snapshotRequest);
        var reader = Substitute.For<ICombatSnapshotReader>();
        reader.ReadAsync(snapshotRequest, Arg.Any<CancellationToken>())
            .Returns(snapshot);
        var subject = new RecommendTacticalCombat(
            reader,
            new SearchTacticalLoadoutsTests.ZeroElapsedTimeProvider(),
            Substitute.For<ITacticalCombatRecommendationFaultReporter>());
        var token = TestContext.Current.CancellationToken;

        var first = await subject.ExecuteAsync(request, token);
        var repeated = await subject.ExecuteAsync(request, token);

        Assert.True(
            first.Status
                == TacticalCombatRecommendationStatus.CompleteSearchTruncated,
            first.Status + ": " + string.Join("; ",
                first.AuthoritativeCompleteLoadout!
                .ExactFeasibility.Facts.Where(fact => fact.Status
                    != CompleteLoadoutFeasibilityStatus.Satisfied)
                .Select(fact => $"{fact.ReferenceSkillId}:{fact.Code}:"
                    + fact.Status)));
        Assert.Equal(1, first.WorkCounts.SnapshotReads);
        Assert.Equal(1, first.WorkCounts.ReferenceResolutions);
        Assert.Equal(1, first.WorkCounts.CompleteSearches);
        Assert.Equal(1, first.WorkCounts.CompleteSelections);

        var result = first.AuthoritativeCompleteLoadout!;
        Assert.Equal(
            CompleteLoadoutSelectionMode.ExactReference,
            result.SelectionMode);
        Assert.Equal(
            CompleteLoadoutExecutionReadinessState.ReadyNow,
            result.ExecutionReadiness.State);
        Assert.Equal(24, result.SelectedLoadout!.Skills.Length);
        Assert.All(result.Deviations, deviation => Assert.Equal(
            CompleteLoadoutDeviationKind.ExactMatch,
            deviation.Kind));
        Assert.Equal(24, result.Deviations.Length);

        var expectedBudgets = new Dictionary<SkillCategory, (int Used, int Cap)>
        {
            [SkillCategory.Neigong] = (6, 6),
            [SkillCategory.Attack] = (9, 10),
            [SkillCategory.Agility] = (7, 7),
            [SkillCategory.Defense] = (8, 9),
            [SkillCategory.Assistance] = (4, 4)
        };
        Assert.All(result.SelectedLoadout.DerivedBudgets.Values, budget =>
        {
            var expected = expectedBudgets[budget.Category];
            Assert.Equal(expected.Used, budget.Used.Value);
            Assert.Equal(expected.Cap, budget.Capacity);
        });
        Assert.Equal(GoldenAllocation, result.SelectedLoadout.UniversalAllocation);
        Assert.Equal(0, result.SelectedLoadout.UniversalAllocation.Unallocated);
        Assert.Equal(295, result.SelectedLoadout.ActiveDefense.SkillId);
        Assert.Equal(134, result.SelectedLoadout.ActiveAgility.SkillId);

        AssertContributionProvenance(result.Reference, snapshot.Player);
        var coupledFact = Assert.Single(
            result.ExactFeasibility.Facts,
            fact => fact.Code == "COUPLED_UNIVERSAL_TOTAL_VERIFIED");
        Assert.Contains("SAVE_SNAPSHOT", coupledFact.EvidenceReferences);
        Assert.Contains(
            "TACTICAL_EXECUTION_CONTEXT",
            coupledFact.EvidenceReferences);
        Assert.Contains(
            "COMPLETE_LOADOUT_REFERENCE",
            coupledFact.EvidenceReferences);

        Assert.Contains(
            CompleteLoadoutSearchTerminationKind.OptionLimit,
            first.CompleteSearch!.Coverage.Terminations);
        Assert.True(first.CompleteSearch.Coverage.ExactReferenceEvaluated);
        Assert.Equal(result.Fingerprint,
            repeated.AuthoritativeCompleteLoadout!.Fingerprint);
        Assert.Equal(first.CompleteSearch.Fingerprint,
            repeated.CompleteSearch!.Fingerprint);
        Assert.Equal(first.Identity!.SemanticFingerprint,
            repeated.Identity!.SemanticFingerprint);
    }

    [Fact]
    public async Task Current_boundary_never_promotes_unavailable_sources_to_exact()
    {
        var snapshot = Snapshot(unavailableRequiredDirections: true);
        var snapshotRequest = new CombatSnapshotReadRequest(
            "sanitized-e9-current.sav",
            snapshot.Target.CharacterId);
        var reader = Substitute.For<ICombatSnapshotReader>();
        reader.ReadAsync(snapshotRequest, Arg.Any<CancellationToken>())
            .Returns(snapshot);
        var subject = new RecommendTacticalCombat(
            reader,
            new SearchTacticalLoadoutsTests.ZeroElapsedTimeProvider(),
            Substitute.For<ITacticalCombatRecommendationFaultReporter>());

        var result = await subject.ExecuteAsync(
            Request(snapshotRequest, includeUniversalAllocation: false),
            TestContext.Current.CancellationToken);

        Assert.NotEqual(
            CompleteLoadoutSelectionMode.ExactReference,
            result.AuthoritativeCompleteLoadout!.SelectionMode);
        Assert.Equal(
            CompleteLoadoutSelectionMode.NoFeasibleCompleteLoadout,
            result.AuthoritativeCompleteLoadout.SelectionMode);
        Assert.Contains(
            result.AuthoritativeCompleteLoadout.ExactFeasibility.Facts,
            fact => fact.ReferenceSkillId == 686
                && fact.GateKind == CompleteLoadoutHardGateKind.Breakthrough
                && fact.Status == CompleteLoadoutFeasibilityStatus.Unsatisfied
                && fact.Code
                    == "BREAKTHROUGH_NOT_IMMEDIATELY_AVAILABLE");
        Assert.Contains(
            result.AuthoritativeCompleteLoadout.ExactFeasibility.Facts,
            fact => fact.ReferenceSkillId == 295
                && fact.GateKind == CompleteLoadoutHardGateKind.Breakthrough
                && fact.Status == CompleteLoadoutFeasibilityStatus.Unsatisfied
                && fact.Code
                    == "BREAKTHROUGH_NOT_IMMEDIATELY_AVAILABLE");
        Assert.Contains(
            result.AuthoritativeCompleteLoadout.ExactFeasibility.Facts,
            fact => fact.GateKind == CompleteLoadoutHardGateKind.UniversalSlots
                && fact.Status == CompleteLoadoutFeasibilityStatus.Unknown
                && fact.Code == "PROPOSED_UNIVERSAL_SLOTS_NOT_SUPPLIED");
    }

    [Fact]
    public async Task Failed_exact_reference_selects_repeatable_closest_feasible_in_one_snapshot()
    {
        var snapshot = Snapshot(directionChangeSkillId: 148);
        var snapshotRequest = new CombatSnapshotReadRequest(
            "sanitized-e9-closest.sav",
            snapshot.Target.CharacterId);
        var request = RequestWithProposal(
            snapshotRequest,
            Proposal(activeAgilitySkillId: 148));
        var reader = Substitute.For<ICombatSnapshotReader>();
        reader.ReadAsync(snapshotRequest, Arg.Any<CancellationToken>())
            .Returns(snapshot);
        var subject = new RecommendTacticalCombat(
            reader,
            new SearchTacticalLoadoutsTests.ZeroElapsedTimeProvider(),
            Substitute.For<ITacticalCombatRecommendationFaultReporter>());
        var token = TestContext.Current.CancellationToken;

        var first = await subject.ExecuteAsync(request, token);
        var repeated = await subject.ExecuteAsync(request, token);

        var result = first.AuthoritativeCompleteLoadout!;
        Assert.True(
            result.SelectionMode
                == CompleteLoadoutSelectionMode.ClosestFeasible,
            result.SelectionMode + ": "
                + string.Join("; ", result.ExactFeasibility.Facts
                    .Where(fact => fact.Status
                        != CompleteLoadoutFeasibilityStatus.Satisfied)
                    .Select(fact => $"{fact.ReferenceSkillId}:{fact.Code}:"
                        + fact.Status)));
        Assert.NotNull(result.SelectedLoadout);
        Assert.Contains(
            result.SelectedLoadout.Skills,
            skill => skill.SkillId == 148
                && skill.Direction == PracticeDirection.Direct);
        Assert.Contains(
            result.Deviations,
            deviation => deviation.Kind
                    == CompleteLoadoutDeviationKind.DirectionChange
                && deviation.ReferenceItem?.SkillId == 148);
        Assert.NotEqual(
            CompleteLoadoutFeasibilityStatus.Satisfied,
            result.ExactFeasibility.OverallStatus);
        Assert.Equal(1, first.WorkCounts.SnapshotReads);
        Assert.Equal(1, first.WorkCounts.ReferenceResolutions);
        Assert.Equal(1, first.WorkCounts.CompleteSearches);
        Assert.Equal(1, first.WorkCounts.CompleteSelections);
        Assert.Equal(
            result.Fingerprint,
            repeated.AuthoritativeCompleteLoadout!.Fingerprint);
        Assert.Equal(
            first.CompleteSearch!.Fingerprint,
            repeated.CompleteSearch!.Fingerprint);
        Assert.Equal(
            first.Identity!.SemanticFingerprint,
            repeated.Identity!.SemanticFingerprint);
    }

    [Fact]
    public async Task Missing_execution_evidence_differs_from_confirmed_absence()
    {
        var snapshot = Snapshot(unknownEquipmentEvidence: true);
        var snapshotRequest = new CombatSnapshotReadRequest(
            "sanitized-e9-execution-evidence.sav",
            snapshot.Target.CharacterId);
        var reader = Substitute.For<ICombatSnapshotReader>();
        reader.ReadAsync(snapshotRequest, Arg.Any<CancellationToken>())
            .Returns(snapshot);
        var subject = new RecommendTacticalCombat(
            reader,
            new SearchTacticalLoadoutsTests.ZeroElapsedTimeProvider(),
            Substitute.For<ITacticalCombatRecommendationFaultReporter>());
        var token = TestContext.Current.CancellationToken;

        var missing = await subject.ExecuteAsync(
            RequestWithProposal(snapshotRequest, proposal: null),
            token);
        var confirmedAbsence = await subject.ExecuteAsync(
            RequestWithProposal(
                snapshotRequest,
                Proposal(
                    equippedWeaponTypeIds: [],
                    confirmedManualConditionCodes: [])),
            token);

        Assert.Equal(
            CompleteLoadoutFeasibilityStatus.Unknown,
            ExecutionRequirement(missing, 604).Status);
        Assert.Equal(
            CompleteLoadoutFeasibilityStatus.Unsatisfied,
            ExecutionRequirement(confirmedAbsence, 604).Status);
    }

    private static TacticalCombatRecommendationRequest Request(
        CombatSnapshotReadRequest snapshotRequest,
        bool includeUniversalAllocation = true)
        => RequestWithProposal(
            snapshotRequest,
            Proposal(includeUniversalAllocation));

    private static TacticalCombatRecommendationRequest RequestWithProposal(
        CombatSnapshotReadRequest snapshotRequest,
        TacticalExecutionProposal? proposal)
    {
        var context = new TacticalExecutionContextReadRequest(
            snapshotRequest,
            Rules.SupportedTargetGoalCodes,
            ConfirmedEvidence(),
            proposal);
        return new TacticalCombatRecommendationRequest(
            playerCharacterId: 1,
            RecommendationPolicy.Balanced,
            new TacticalLoadoutSearchReadRequest(
                context,
                new TacticalSearchBounds(
                    maximumOptions: 16,
                    maximumExploredCombinations: 1,
                    maximumElapsed: TimeSpan.FromSeconds(30),
                    maximumResults: 16)),
            completeLoadoutObjective:
                CompleteLoadoutReferenceObjective.Registered(
                    CompleteLoadoutReferenceIds.AntiMagicSound),
            completeLoadoutBounds: new CompleteLoadoutSearchBounds(
                maximumOptions: 1,
                maximumExploredCombinations: 1,
                maximumElapsed: TimeSpan.FromSeconds(30),
                maximumResults: 16));
    }

    private static CombatSnapshot Snapshot(
        bool unavailableRequiredDirections = false,
        bool unknownEquipmentEvidence = false,
        int? directionChangeSkillId = null)
    {
        var skills = GoldenSkills.Select(spec => Skill(
            spec,
            unavailableRequiredDirections
                && spec.SkillId is 686 or 295,
            directionChangeSkillId == spec.SkillId
                ? PracticeDirection.Direct
                : null)).ToArray();
        return new CombatSnapshot(
            new CombatSnapshotMetadata(
                new string('9', 64),
                DateTimeOffset.Parse("2026-08-22T12:00:00Z"),
                SnapshotValue<DateTimeOffset>.Available(
                    DateTimeOffset.Parse("2026-08-22T11:00:00Z")),
                SnapshotValue<string>.Available(
                    Rules.SupportedGameDataVersions.Single())),
            new PlayerCombatSnapshot(
                1,
                SnapshotValue<string>.Available("sanitized player"),
                skills,
                Loadout(skills),
                equipment: unknownEquipmentEvidence
                    ? [UnknownEquipment()]
                    : [],
                Budgets(),
                GoldenAllocation,
                legendaryBookCostSlots: [],
                legendaryBookCostAssignments: [],
                SnapshotValue<InnerPowerStateSnapshot>.Available(
                    new InnerPowerStateSnapshot(
                        0,
                        SnapshotValue<string>.Available("sanitized inner"),
                        SnapshotValue<string>.Available("sanitized effect"),
                        ElementAdjustmentSet.None,
                        ElementAdjustmentSet.None,
                        CombatSkillElement.Earth))),
            new TargetCombatSnapshot(
                2,
                SnapshotValue<string>.Available("sanitized target"),
                SnapshotValue<int>.Unavailable("Not required."),
                features: [],
                learnedSkills: [],
                SnapshotValue<CombatLoadoutSnapshot>.Unavailable(
                    "Not required."),
                equipment: []),
            warnings: []);
    }

    private static EquipmentSnapshot UnknownEquipment() => new(
        0,
        SnapshotValue<long>.Unavailable("Unknown."),
        SnapshotValue<int>.Unavailable("Unknown."),
        SnapshotValue<string>.Unavailable("Unknown."),
        SnapshotValue<EquipmentKind>.Unavailable("Unknown."));

    private static TacticalExecutionProposal Proposal(
        bool includeUniversalAllocation = true,
        IEnumerable<int>? equippedWeaponTypeIds = null,
        IEnumerable<string>? confirmedManualConditionCodes = null,
        int activeAgilitySkillId = 134)
    {
        var equipped = GoldenSkills.Select(skill => skill.SkillId).ToArray();
        return new TacticalExecutionProposal(
            new CombatRequirementContext(
                equippedWeaponTypeIds: equippedWeaponTypeIds ?? [6, 9],
                trickCounts: [],
                SnapshotValue<int>.Available(4),
                resources:
                [
                    Resource(CombatResourceKind.Stance, 100),
                    Resource(CombatResourceKind.Breath, 100),
                    Resource(CombatResourceKind.DefenseTrueQi, 3)
                ],
                unlockedWeaponTypeIds: [6, 9],
                equippedSkillIds: equipped,
                activeDefenseSkillId: 295,
                activeAgilitySkillId: activeAgilitySkillId,
                confirmedManualConditionCodes:
                    confirmedManualConditionCodes
                    ??
                    [
                        "USABLE_BLADE_TRICKS",
                        "USABLE_WHISK_TRICKS",
                        "USABLE_WEAPON_ATTACK",
                        "CHARM_INPUT_AVAILABLE"
                    ]),
            Budgets(),
            includeUniversalAllocation ? GoldenAllocation : null,
            legendaryCostAssignments: []);
    }

    private static CompleteLoadoutFeasibilityFact ExecutionRequirement(
        TacticalCombatRecommendationResult result,
        int skillId) => Assert.Single(
        result.AuthoritativeCompleteLoadout!.ExactFeasibility.Facts,
        fact => fact.ReferenceSkillId == skillId
            && fact.GateKind
                == CompleteLoadoutHardGateKind.ExecutionRequirements);

    private static CombatLoadoutSnapshot Loadout(
        IEnumerable<CombatSkillSnapshot> skills)
    {
        var values = skills.ToArray();
        return new CombatLoadoutSnapshot(
            Ids(SkillCategory.Neigong),
            Ids(SkillCategory.Attack),
            Ids(SkillCategory.Agility),
            Ids(SkillCategory.Defense),
            Ids(SkillCategory.Assistance));

        IEnumerable<int> Ids(SkillCategory category) => values
            .Where(skill => skill.Category == category)
            .Select(skill => skill.SkillId);
    }

    private static SlotBudgetSet Budgets() => new(
    [
        new SlotBudget(SkillCategory.Neigong, 6, 6),
        new SlotBudget(SkillCategory.Attack, 9, 10),
        new SlotBudget(SkillCategory.Agility, 7, 7),
        new SlotBudget(SkillCategory.Defense, 8, 9),
        new SlotBudget(SkillCategory.Assistance, 4, 4)
    ]);

    private static CombatSkillSnapshot Skill(
        SkillSpec spec,
        bool unavailableReverse = false,
        PracticeDirection? directionOverride = null) => new(
        spec.SkillId,
        SnapshotValue<string>.Available($"sanitized skill {spec.SkillId}"),
        spec.Category,
        SnapshotValue<int>.Available(spec.Cost),
        SnapshotValue<bool>.Available(false),
        unavailableReverse
            ? SnapshotValue<PracticeDirection>.Unavailable(
                "Required Reverse breakthrough is not currently available.")
            : SnapshotValue<PracticeDirection>.Available(
                directionOverride ?? spec.Direction),
        spec.Contribution,
        SnapshotValue<int>.Available(spec.DirectEffectId),
        SnapshotValue<int>.Available(spec.ReverseEffectId),
        unavailableReverse
            ? SnapshotValue<BreakthroughDirectionAvailability>.Available(
                new BreakthroughDirectionAvailability(
                    isBrokenOut: false,
                    canBreakthroughNow: false,
                    completedDirections: [],
                    availableDirections: []))
            : null,
        SnapshotValue<CombatSkillElement>.Available(spec.Element));

    private static CombatResourceAmount Resource(
        CombatResourceKind kind,
        int amount) => new(kind, SnapshotValue<int>.Available(amount));

    private static TacticalRuleEvidenceObservation[] ConfirmedEvidence() =>
        Rules.Transitions.SelectMany(transition =>
                transition.EvidenceRequirements)
            .Concat(Rules.Roles.SelectMany(role =>
                role.EvidenceRequirements))
            .DistinctBy(requirement => (
                requirement.Identity.Code,
                requirement.Scope,
                requirement.Source))
            .Select((requirement, index) =>
                new TacticalRuleEvidenceObservation(
                    requirement.Identity,
                    requirement.Scope,
                    requirement.Source,
                    TacticalRuleEvidenceDisposition.Confirmed,
                    new TacticalEvidenceReference(
                        requirement.Source,
                        $"E9_GOLDEN_{index:000}",
                        Rules.SupportedGameDataVersions.Single(),
                        VerifiedTacticalCombatRuleSets.RuleVersion,
                        requirement.Scope
                            == TacticalRuleEvidenceScope.ExactTarget
                            ? "EXACT_TARGET"
                            : "BROAD_RULE")))
            .ToArray();

    private static void AssertContributionProvenance(
        CompleteLoadoutReference reference,
        PlayerCombatSnapshot player)
    {
        AssertIntent(reference, 0,
            (CompleteLoadoutRoleIntentKind.UniversalCapacity, null));
        AssertIntent(reference, 105,
            (CompleteLoadoutRoleIntentKind.CategoryCapacity,
                SkillCategory.Attack),
            (CompleteLoadoutRoleIntentKind.CategoryCapacity,
                SkillCategory.Agility));
        AssertIntent(reference, 5,
            (CompleteLoadoutRoleIntentKind.CategoryCapacity,
                SkillCategory.Attack),
            (CompleteLoadoutRoleIntentKind.CategoryCapacity,
                SkillCategory.Defense));
        AssertIntent(reference, 41,
            (CompleteLoadoutRoleIntentKind.CategoryCapacity,
                SkillCategory.Defense),
            (CompleteLoadoutRoleIntentKind.UniversalCapacity, null));
        AssertIntent(reference, 42,
            (CompleteLoadoutRoleIntentKind.CategoryCapacity,
                SkillCategory.Attack),
            (CompleteLoadoutRoleIntentKind.CategoryCapacity,
                SkillCategory.Defense));
        AssertIntent(reference, 40,
            (CompleteLoadoutRoleIntentKind.CategoryCapacity,
                SkillCategory.Attack),
            (CompleteLoadoutRoleIntentKind.CategoryCapacity,
                SkillCategory.Defense));

        var inner = player.LearnedSkills.Where(skill =>
            skill.Category == SkillCategory.Neigong).ToArray();
        Assert.Equal(6, inner.Sum(skill => skill.SlotContribution.Attack));
        Assert.Equal(1, inner.Sum(skill => skill.SlotContribution.Agility));
        Assert.Equal(7, inner.Sum(skill => skill.SlotContribution.Defense));
        Assert.Equal(0, inner.Sum(skill => skill.SlotContribution.Assistance));
        Assert.Equal(5, inner.Sum(skill => skill.SlotContribution.Generic));
        Assert.Equal(3, GoldenAllocation.TotalSlots
            - inner.Sum(skill => skill.SlotContribution.Generic));
    }

    private static void AssertIntent(
        CompleteLoadoutReference reference,
        int skillId,
        params (CompleteLoadoutRoleIntentKind Kind,
            SkillCategory? Category)[] expected)
    {
        var intents = reference.Items.Single(item => item.SkillId == skillId)
            .RoleIntents
            .Select(intent => (intent.Kind, intent.ContributionCategory))
            .OrderBy(intent => intent.Kind)
            .ThenBy(intent => intent.ContributionCategory);
        Assert.Equal(
            expected.OrderBy(intent => intent.Kind)
                .ThenBy(intent => intent.Category),
            intents);
    }

    private sealed record SkillSpec(
        int SkillId,
        SkillCategory Category,
        PracticeDirection Direction,
        int Cost,
        int DirectEffectId,
        int ReverseEffectId,
        CombatSkillElement Element,
        SkillSlotContribution? Contribution = null)
    {
        internal SkillSlotContribution Contribution { get; } =
            Contribution ?? SkillSlotContribution.None;
    }
}
