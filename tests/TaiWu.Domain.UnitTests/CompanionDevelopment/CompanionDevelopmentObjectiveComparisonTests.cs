using TaiWu.Domain.CompanionDevelopment;
using Xunit;

namespace TaiWu.Domain.UnitTests.CompanionDevelopment;

public sealed class CompanionDevelopmentObjectiveComparisonTests
{
    [Fact]
    public void Disjoint_exact_targets_produce_a_typed_capability_conflict()
    {
        var evidence = CompanionDevelopmentObjectiveTests.Evidence();
        var first = ObjectiveWithTarget(
            "FIRST",
            CompanionCapabilityTarget.Exact(
                CompanionDevelopmentObjectiveTests.Capability(),
                40,
                [evidence]));
        var second = ObjectiveWithTarget(
            "SECOND",
            CompanionCapabilityTarget.Exact(
                CompanionDevelopmentObjectiveTests.Capability(),
                60,
                [evidence]));

        var comparison = CompanionDevelopmentObjectiveComparer.Compare(
            first,
            second);

        Assert.Equal(
            CompanionDevelopmentObjectiveComparisonOutcome.Conflict,
            comparison.Outcome);
        Assert.Equal(
            CompanionDevelopmentConflictKind.Capability,
            Assert.Single(comparison.Conflicts).Kind);
        Assert.DoesNotContain(
            typeof(CompanionDevelopmentObjectiveComparison).GetProperties(),
            property => property.Name.Contains("Score", StringComparison.Ordinal)
                || property.Name.Contains("Weight", StringComparison.Ordinal));
    }

    [Fact]
    public void Compatible_minimum_and_overlapping_range_targets_do_not_conflict()
    {
        var evidence = CompanionDevelopmentObjectiveTests.Evidence();
        var minimumFirst = ObjectiveWithTarget(
            "MINIMUM_FIRST",
            CompanionCapabilityTarget.Minimum(
                CompanionDevelopmentObjectiveTests.Capability(),
                40,
                [evidence]));
        var minimumSecond = ObjectiveWithTarget(
            "MINIMUM_SECOND",
            CompanionCapabilityTarget.Minimum(
                CompanionDevelopmentObjectiveTests.Capability(),
                60,
                [evidence]));
        var range = ObjectiveWithTarget(
            "RANGE",
            CompanionCapabilityTarget.Range(
                CompanionDevelopmentObjectiveTests.Capability(),
                50,
                70,
                [evidence]));

        Assert.Empty(CompanionDevelopmentObjectiveComparer.Compare(
            minimumFirst,
            minimumSecond).Conflicts);
        Assert.Empty(CompanionDevelopmentObjectiveComparer.Compare(
            minimumSecond,
            range).Conflicts);
    }

    [Theory]
    [InlineData(
        CompanionDevelopmentPreferenceKind.ResourcePreference,
        CompanionDevelopmentConflictKind.Resource)]
    [InlineData(
        CompanionDevelopmentPreferenceKind.PhasePreference,
        CompanionDevelopmentConflictKind.Phase)]
    [InlineData(
        CompanionDevelopmentPreferenceKind.GapPriority,
        CompanionDevelopmentConflictKind.Priority)]
    public void Incompatible_declared_preferences_keep_typed_conflict_kinds(
        CompanionDevelopmentPreferenceKind preferenceKind,
        CompanionDevelopmentConflictKind expectedKind)
    {
        var evidence = CompanionDevelopmentObjectiveTests.Evidence();
        var target = CompanionCapabilityTarget.Minimum(
            CompanionDevelopmentObjectiveTests.Capability(),
            50,
            [evidence]);
        var first = CompanionDevelopmentObjectiveTests.Objective(
            $"FIRST_{preferenceKind}",
            [target],
            preferences:
            [
                CompanionDevelopmentObjectiveTests.Preference(
                    "PREFERENCE",
                    "SHARED_SUBJECT",
                    "VALUE_A",
                    evidence,
                    preferenceKind)
            ]);
        var second = CompanionDevelopmentObjectiveTests.Objective(
            $"SECOND_{preferenceKind}",
            [target],
            preferences:
            [
                CompanionDevelopmentObjectiveTests.Preference(
                    "PREFERENCE",
                    "SHARED_SUBJECT",
                    "VALUE_B",
                    evidence,
                    preferenceKind)
            ]);

        var conflict = Assert.Single(
            CompanionDevelopmentObjectiveComparer.Compare(first, second).Conflicts);

        Assert.Equal(expectedKind, conflict.Kind);
        Assert.Equal("SHARED_SUBJECT", conflict.SubjectIdentity);
    }

    [Fact]
    public void Comparison_order_and_fingerprint_are_input_order_independent()
    {
        var evidence = CompanionDevelopmentObjectiveTests.Evidence();
        var first = ObjectiveWithTarget(
            "FIRST",
            CompanionCapabilityTarget.Exact(
                CompanionDevelopmentObjectiveTests.Capability(),
                40,
                [evidence]));
        var second = ObjectiveWithTarget(
            "SECOND",
            CompanionCapabilityTarget.Exact(
                CompanionDevelopmentObjectiveTests.Capability(),
                60,
                [evidence]));

        var forward = CompanionDevelopmentObjectiveComparer.Compare(first, second);
        var reverse = CompanionDevelopmentObjectiveComparer.Compare(second, first);

        Assert.Equal(forward.Fingerprint, reverse.Fingerprint);
        Assert.Equal(forward.First.Fingerprint, reverse.First.Fingerprint);
        Assert.Equal(
            forward.Conflicts.Select(item => item.Kind),
            reverse.Conflicts.Select(item => item.Kind));
    }

    [Fact]
    public void Conflict_fingerprint_preserves_objective_requirement_association()
    {
        var evidence = CompanionDevelopmentObjectiveTests.Evidence();
        var target = CompanionCapabilityTarget.Minimum(
            CompanionDevelopmentObjectiveTests.Capability(),
            50,
            [evidence]);
        var first = ObjectiveWithTarget("FIRST", target);
        var second = ObjectiveWithTarget("SECOND", target);
        var firstAssociation = new CompanionDevelopmentObjectiveConflict(
            CompanionDevelopmentConflictKind.Resource,
            first,
            second,
            "RESOURCE",
            "FIRST_REQUIREMENT",
            "SECOND_REQUIREMENT",
            [evidence],
            [CompanionDevelopmentObjectiveTests.Limitation("CONFLICT")]);
        var swappedAssociation = new CompanionDevelopmentObjectiveConflict(
            CompanionDevelopmentConflictKind.Resource,
            first,
            second,
            "RESOURCE",
            "SECOND_REQUIREMENT",
            "FIRST_REQUIREMENT",
            [evidence],
            [CompanionDevelopmentObjectiveTests.Limitation("CONFLICT")]);

        var firstComparison = CompanionDevelopmentObjectiveComparer.Compare(
            first,
            second,
            [firstAssociation]);
        var swappedComparison = CompanionDevelopmentObjectiveComparer.Compare(
            first,
            second,
            [swappedAssociation]);

        Assert.NotEqual(firstComparison.Fingerprint, swappedComparison.Fingerprint);
    }

    [Fact]
    public void Duplicate_or_foreign_conflicts_are_rejected()
    {
        var evidence = CompanionDevelopmentObjectiveTests.Evidence();
        var target = CompanionCapabilityTarget.Minimum(
            CompanionDevelopmentObjectiveTests.Capability(),
            50,
            [evidence]);
        var first = ObjectiveWithTarget("FIRST", target);
        var second = ObjectiveWithTarget("SECOND", target);
        var third = ObjectiveWithTarget("THIRD", target);
        var foreign = new CompanionDevelopmentObjectiveConflict(
            CompanionDevelopmentConflictKind.Resource,
            first,
            third,
            "RESOURCE",
            "VALUE_A",
            "VALUE_B",
            [evidence],
            [CompanionDevelopmentObjectiveTests.Limitation("CONFLICT")]);

        Assert.Throws<ArgumentException>(() =>
            CompanionDevelopmentObjectiveComparer.Compare(
                first,
                second,
                [foreign]));
        Assert.Throws<ArgumentException>(() =>
            CompanionDevelopmentObjectiveComparer.Compare(first, first));
    }

    private static CompanionDevelopmentObjective ObjectiveWithTarget(
        string identity,
        CompanionCapabilityTarget target) =>
        CompanionDevelopmentObjectiveTests.Objective(identity, [target]);
}
