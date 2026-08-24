using TaiWu.Domain.CombatSnapshots;
using TaiWuAPI.Contracts.CombatRecommendations;
using Xunit;

namespace TaiWu.API.UnitTests.Contracts;

public sealed class CurrentScreenLoadoutRequestTests
{
    [Fact]
    public void Complete_request_maps_all_budgets_and_explicit_unallocated_slots()
    {
        var request = ValidRequest();

        var observation = request.ToDomain();

        Assert.Equal(
            6,
            observation.DisplayedSlotBudgets![SkillCategory.Neigong]
                .Used.Value);
        Assert.Equal(
            10,
            observation.DisplayedSlotBudgets[SkillCategory.Attack].Capacity);
        Assert.Equal(8, observation.GenericSlotAllocation.TotalSlots);
        Assert.Equal(0, observation.DisplayedUnallocatedUniversalSlots);
    }

    [Fact]
    public void Incomplete_budget_set_is_rejected()
    {
        var request = ValidRequest(
            new DisplayedSlotBudgetSetRequest
            {
                Neigong = Budget(6, 6),
                Attack = Budget(9, 10),
                Agility = Budget(6, 7),
                Defense = Budget(8, 9),
                Assistance = null
            });

        Assert.Throws<ArgumentException>(() => request.ToDomain());
    }

    [Fact]
    public void Used_above_capacity_is_rejected()
    {
        var request = ValidRequest(
            new DisplayedSlotBudgetSetRequest
            {
                Neigong = Budget(6, 6),
                Attack = Budget(11, 10),
                Agility = Budget(6, 7),
                Defense = Budget(8, 9),
                Assistance = Budget(3, 4)
            });

        Assert.Throws<ArgumentException>(() => request.ToDomain());
    }

    [Fact]
    public void Inconsistent_explicit_unallocated_slots_are_rejected()
    {
        var request = ValidRequest(
            universal: new GenericSlotAllocationRequest
            {
                TotalSlots = 8,
                Attack = 2,
                Agility = 4,
                Defense = 0,
                Assistance = 2,
                Unallocated = 1
            });

        Assert.Throws<ArgumentException>(() => request.ToDomain());
    }

    [Fact]
    public void Omitted_unallocated_value_remains_unavailable()
    {
        var request = ValidRequest(
            universal: new GenericSlotAllocationRequest
            {
                TotalSlots = 8,
                Attack = 2,
                Agility = 4,
                Defense = 0,
                Assistance = 2,
                Unallocated = null
            });

        var observation = request.ToDomain();

        Assert.Null(observation.DisplayedUnallocatedUniversalSlots);
        Assert.Equal(0, observation.GenericSlotAllocation.Unallocated);
    }

    private static CurrentScreenLoadoutRequest ValidRequest(
        DisplayedSlotBudgetSetRequest? budgets = null,
        GenericSlotAllocationRequest? universal = null) => new()
    {
        ObservedAt = DateTimeOffset.Parse("2026-08-22T12:00:00Z"),
        EvidenceReference = "ui:test-current-screen",
        EquippedSkills = new CombatLoadoutRequest(),
        DisplayedSlotBudgets = budgets ?? new DisplayedSlotBudgetSetRequest
        {
            Neigong = Budget(6, 6),
            Attack = Budget(9, 10),
            Agility = Budget(6, 7),
            Defense = Budget(8, 9),
            Assistance = Budget(3, 4)
        },
        GenericSlotAllocation = universal ?? new GenericSlotAllocationRequest
        {
            TotalSlots = 8,
            Attack = 2,
            Agility = 4,
            Defense = 0,
            Assistance = 2,
            Unallocated = 0
        }
    };

    private static DisplayedSlotBudgetRequest Budget(
        int used,
        int capacity) => new()
    {
        Used = used,
        Capacity = capacity
    };
}
