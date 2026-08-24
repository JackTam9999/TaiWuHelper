using TaiWu.Application.TacticalCombat;
using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.CompleteLoadouts;
using TaiWu.Domain.TacticalCombat;
using Xunit;

namespace TaiWu.Application.UnitTests.TacticalCombat;

public sealed class EvaluateCompleteLoadoutReferenceTests
{
    private static readonly TacticalCombatRuleSet Rules =
        VerifiedTacticalCombatRuleSets.HistoricalMagicSound;

    [Fact]
    public void Evaluates_exact_reference_from_one_coherent_snapshot()
    {
        var fixture = Fixture(new string('A', 64));

        var result = EvaluateCompleteLoadoutReference.Execute(
            fixture.Reference,
            fixture.Snapshot,
            fixture.Context,
            fixture.Resolution,
            TestContext.Current.CancellationToken);

        Assert.Equal(
            CompleteLoadoutFeasibilityStatus.Satisfied,
            result.Feasibility.OverallStatus);
        Assert.Equal(
            CompleteLoadoutExecutionReadinessState.ReadyNow,
            result.ExecutionReadiness.State);
    }

    [Fact]
    public void Rejects_context_from_another_snapshot_revision()
    {
        var first = Fixture(new string('A', 64));
        var second = Fixture(new string('B', 64));

        Assert.Throws<ArgumentException>(() =>
            EvaluateCompleteLoadoutReference.Execute(
                first.Reference,
                second.Snapshot,
                first.Context,
                first.Resolution,
                TestContext.Current.CancellationToken));
    }

    private static FixtureData Fixture(string sha)
    {
        var skills = Enum.GetValues<SkillCategory>()
            .Select((category, index) => Skill(100 + index, category))
            .ToArray();
        var loadout = new CombatLoadoutSnapshot(
            [100],
            [101],
            [102],
            [103],
            [104]);
        var budgets = new SlotBudgetSet(
        [
            new SlotBudget(SkillCategory.Neigong, 1, 6),
            new SlotBudget(SkillCategory.Attack, 1, 2),
            new SlotBudget(SkillCategory.Agility, 1, 2),
            new SlotBudget(SkillCategory.Defense, 1, 2),
            new SlotBudget(SkillCategory.Assistance, 1, 2)
        ]);
        var allocation = new GenericSlotAllocation(0, 0, 0, 0, 0);
        var player = new PlayerCombatSnapshot(
            1,
            SnapshotValue<string>.Available("player"),
            skills,
            loadout,
            equipment: [],
            budgets,
            allocation,
            legendaryBookCostSlots: [],
            legendaryBookCostAssignments: []);
        var version = Rules.SupportedGameDataVersions[0];
        var snapshot = new CombatSnapshot(
            new CombatSnapshotMetadata(
                sha,
                DateTimeOffset.Parse("2026-08-22T10:00:00Z"),
                SnapshotValue<DateTimeOffset>.Available(
                    DateTimeOffset.Parse("2026-08-22T09:00:00Z")),
                SnapshotValue<string>.Available(version)),
            player,
            new TargetCombatSnapshot(
                2,
                SnapshotValue<string>.Unavailable("Not required."),
                SnapshotValue<int>.Unavailable("Not required."),
                features: [],
                learnedSkills: [],
                SnapshotValue<CombatLoadoutSnapshot>.Unavailable(
                    "Not required."),
                equipment: []),
            warnings: []);
        var resolution = Rules.Resolve(
            version,
            Rules.SupportedTargetGoalCodes,
            observations: []);
        var context = TacticalExecutionContextProjector.ProjectCurrentLoadout(
            snapshot,
            resolution,
            TestContext.Current.CancellationToken);
        var categories = Enum.GetValues<SkillCategory>().Select(category =>
        {
            var skill = skills.Single(item => item.Category == category);
            return new CompleteLoadoutCategoryObjective(
                category,
                CompleteLoadoutCategoryRequirement.Required,
                [new CompleteLoadoutReferenceItem(
                    skill.SkillId,
                    category,
                    CompleteLoadoutDirectionRequirement.Exact(
                        PracticeDirection.Direct),
                    CompleteLoadoutEffectiveCostExpectation.Known(1),
                    [CompleteLoadoutRoleIntent.ReferenceParityOnly(
                        "REFERENCE_PARITY")])],
                CompleteLoadoutBudgetTarget.Known(
                    1,
                    budgets[category].Capacity));
        });
        var reference = new CompleteLoadoutReference(
            new CompleteLoadoutReferenceSource(
                CompleteLoadoutReferenceSourceKind.SanitizedScenarioFixture,
                "E9-APPLICATION-FIXTURE",
                version),
            CompleteLoadoutPreparationHorizon.VerifiedManualPreparation,
            categories,
            CompleteLoadoutUniversalTarget.Known(allocation));
        return new FixtureData(snapshot, resolution, context, reference);
    }

    private static CombatSkillSnapshot Skill(
        int skillId,
        SkillCategory category) => new(
        skillId,
        SnapshotValue<string>.Available($"skill {skillId}"),
        category,
        SnapshotValue<int>.Available(1),
        SnapshotValue<bool>.Available(false),
        SnapshotValue<PracticeDirection>.Available(
            PracticeDirection.Direct),
        SkillSlotContribution.None,
        SnapshotValue<int>.Available(1),
        SnapshotValue<int>.Available(2));

    private sealed record FixtureData(
        CombatSnapshot Snapshot,
        TacticalCombatRuleResolution Resolution,
        TacticalExecutionContext Context,
        CompleteLoadoutReference Reference);
}
