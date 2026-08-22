using TaiWu.Domain.CombatSnapshots;
using TaiWuAPI.Presentation;
using Xunit;

namespace TaiWu.API.UnitTests.Presentation;

public sealed class CurrentLoadoutObservationEditorStateTests
{
    private static readonly DateTimeOffset ObservedAt =
        DateTimeOffset.Parse("2026-08-22T12:00:00Z");

    [Fact]
    public void Complete_values_create_atomic_request_and_semantic_fingerprint()
    {
        var state = CompleteState();
        state.ToggleSkill(604);

        var created = state.TryCreateRequest(
            ObservedAt,
            Options(),
            out var request);

        Assert.True(created);
        Assert.NotNull(request);
        Assert.Equal(
            CurrentLoadoutObservationEditorStatus.Review,
            state.Status);
        Assert.Equal(64, state.SourceFingerprint!.Length);
        Assert.Equal(
            "ui:current-screen:sha256:" + state.SourceFingerprint,
            request.EvidenceReference);
        Assert.Equal([604], request.EquippedSkills.AttackSkillIds);
        Assert.Equal(6, request.DisplayedSlotBudgets!.Neigong!.Used);
        Assert.Equal(10, request.DisplayedSlotBudgets.Attack!.Capacity);
        Assert.Equal(0, request.GenericSlotAllocation.Unallocated);

        var domain = request.ToDomain();
        Assert.Equal(ObservedAt, domain.ObservedAtUtc);
        Assert.Equal(0, domain.DisplayedUnallocatedUniversalSlots);
        Assert.Equal(7, domain.DisplayedSlotBudgets![
            SkillCategory.Agility].Capacity);
    }

    [Fact]
    public void Fingerprint_excludes_capture_time_and_changes_with_values()
    {
        var first = CompleteState();
        Assert.True(first.TryCreateRequest(
            ObservedAt,
            Options(),
            out _));
        var second = CompleteState();
        Assert.True(second.TryCreateRequest(
            ObservedAt.AddMinutes(5),
            Options(),
            out _));

        Assert.Equal(first.SourceFingerprint, second.SourceFingerprint);

        second.Budget(SkillCategory.Agility).Used = "7";
        Assert.True(second.TryCreateRequest(
            ObservedAt.AddMinutes(5),
            Options(),
            out _));
        Assert.NotEqual(first.SourceFingerprint, second.SourceFingerprint);
    }

    [Fact]
    public void Empty_value_is_unavailable_and_zero_is_explicit()
    {
        var incomplete = CompleteState();
        incomplete.Budget(SkillCategory.Neigong).Used = string.Empty;

        Assert.False(incomplete.TryCreateRequest(
            ObservedAt,
            Options(),
            out var missing));
        Assert.Null(missing);
        Assert.Equal(
            "OBSERVATION_VALUE_REQUIRED",
            incomplete.ValidationCode);

        var zero = CompleteState(allZero: true);
        Assert.True(zero.TryCreateRequest(
            ObservedAt,
            Options(),
            out var explicitZero));
        Assert.Equal(0, explicitZero!.DisplayedSlotBudgets!.Attack!.Used);
        Assert.Equal(0, explicitZero.GenericSlotAllocation.Unallocated);
    }

    [Theory]
    [InlineData("-1", "OBSERVATION_VALUE_NEGATIVE")]
    [InlineData("1.5", "OBSERVATION_VALUE_INVALID")]
    [InlineData("1,000", "OBSERVATION_VALUE_INVALID")]
    public void Invalid_numeric_value_is_rejected(
        string value,
        string expectedCode)
    {
        var state = CompleteState();
        state.Budget(SkillCategory.Attack).Used = value;

        Assert.False(state.TryCreateRequest(
            ObservedAt,
            Options(),
            out _));
        Assert.Equal(expectedCode, state.ValidationCode);
    }

    [Fact]
    public void Used_above_capacity_and_inconsistent_universal_total_fail()
    {
        var over = CompleteState();
        over.Budget(SkillCategory.Attack).Used = "11";
        Assert.False(over.TryCreateRequest(
            ObservedAt,
            Options(),
            out _));
        Assert.Equal("USED_EXCEEDS_CAPACITY", over.ValidationCode);

        var universal = CompleteState();
        universal.UniversalUnallocated = "1";
        Assert.False(universal.TryCreateRequest(
            ObservedAt,
            Options(),
            out _));
        Assert.Equal("UNIVERSAL_TOTAL_MISMATCH", universal.ValidationCode);
    }

    [Fact]
    public void Applied_draft_becomes_stale_and_clear_removes_every_value()
    {
        var state = CompleteState();
        Assert.True(state.TryCreateRequest(
            ObservedAt,
            Options(),
            out var request));
        state.MarkApplied(request!);

        Assert.True(state.HasAppliedObservation);
        Assert.Equal(
            CurrentLoadoutObservationEditorStatus.Applied,
            state.Status);

        state.UniversalUnallocated = "1";
        state.MarkDraftChanged();

        Assert.Equal(
            CurrentLoadoutObservationEditorStatus.Stale,
            state.Status);
        Assert.True(state.HasAppliedObservation);
        Assert.Null(state.SourceFingerprint);

        state.Clear();

        Assert.False(state.IsEnabled);
        Assert.False(state.HasAppliedObservation);
        Assert.Empty(state.UniversalTotal);
        Assert.Empty(state.EquippedSkillIds);
        Assert.Equal(
            CurrentLoadoutObservationEditorStatus.Cleared,
            state.Status);
    }

    [Fact]
    public void Selected_skill_must_exist_in_current_snapshot_options()
    {
        var state = CompleteState();
        state.ToggleSkill(999);

        Assert.False(state.TryCreateRequest(
            ObservedAt,
            Options(),
            out _));
        Assert.Equal("SELECTED_SKILL_UNAVAILABLE", state.ValidationCode);
    }

    private static CurrentLoadoutObservationEditorState CompleteState(
        bool allZero = false)
    {
        var state = new CurrentLoadoutObservationEditorState();
        state.SetEnabled(enabled: true, hasInitialRecommendation: true);
        foreach (var category in Enum.GetValues<SkillCategory>())
        {
            state.Budget(category).Used = allZero ? "0" : category switch
            {
                SkillCategory.Neigong => "6",
                SkillCategory.Attack => "9",
                SkillCategory.Agility => "6",
                SkillCategory.Defense => "8",
                SkillCategory.Assistance => "3",
                _ => throw new InvalidOperationException(
                    "Unexpected skill category.")
            };
            state.Budget(category).Capacity = allZero ? "0" : category switch
            {
                SkillCategory.Neigong => "6",
                SkillCategory.Attack => "10",
                SkillCategory.Agility => "7",
                SkillCategory.Defense => "9",
                SkillCategory.Assistance => "4",
                _ => throw new InvalidOperationException(
                    "Unexpected skill category.")
            };
        }

        state.UniversalTotal = allZero ? "0" : "8";
        state.UniversalAttack = allZero ? "0" : "2";
        state.UniversalAgility = allZero ? "0" : "4";
        state.UniversalDefense = "0";
        state.UniversalAssistance = allZero ? "0" : "2";
        state.UniversalUnallocated = "0";
        return state;
    }

    private static CurrentLoadoutObservationSkillOption[] Options() =>
    [
        new(0, "Inner", SkillCategory.Neigong),
        new(604, "Attack", SkillCategory.Attack),
        new(134, "Agility", SkillCategory.Agility),
        new(303, "Defense", SkillCategory.Defense),
        new(267, "Assistance", SkillCategory.Assistance)
    ];
}
