namespace TaiWu.Domain.CombatSnapshots;

public static class CombatSnapshotObservationMerger
{
    public const string PlayerEquippedSkillsField =
        "player.equippedSkills";

    public const string PlayerGenericSlotAllocationField =
        "player.genericSlotAllocation";

    public const string PlayerSlotBudgetsField =
        "player.slotBudgets";

    public const string PlayerUnallocatedUniversalSlotsField =
        "player.unallocatedUniversalSlots";

    public const string PlayerLegendaryBookCostSlotsField =
        "player.legendaryBookCostSlots";

    public const string PlayerLegendaryBookCostAssignmentsField =
        "player.legendaryBookCostAssignments";

    public static CombatSnapshot Merge(
        CombatSnapshot snapshot,
        PlayerLoadoutObservation observation)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(observation);

        if (snapshot.Metadata.SaveLastWriteTimeUtc.IsAvailable
            && observation.ObservedAtUtc
                <= snapshot.Metadata.SaveLastWriteTimeUtc.Value)
        {
            return CopyWithWarning(
                snapshot,
                new SnapshotWarning(
                    "CURRENT_SCREEN_OBSERVATION_NOT_NEWER",
                    "The current-screen observation was not applied because "
                    + "it is not newer than the disk save."));
        }

        ValidateObservedSkills(snapshot.Player, observation.EquippedSkills);

        var player = new PlayerCombatSnapshot(
            snapshot.Player.CharacterId,
            snapshot.Player.DisplayName,
            snapshot.Player.LearnedSkills,
            observation.EquippedSkills,
            snapshot.Player.Equipment,
            observation.DisplayedSlotBudgets
                ?? snapshot.Player.SlotBudgets,
            observation.GenericSlotAllocation,
            observation.LegendaryBookCostSlots
                ?? snapshot.Player.LegendaryBookCostSlots,
            observation.LegendaryBookCostAssignments
                ?? snapshot.Player.LegendaryBookCostAssignments);

        var observedFields = new List<string>
        {
            PlayerEquippedSkillsField,
            PlayerGenericSlotAllocationField
        };
        if (observation.DisplayedSlotBudgets is not null)
        {
            observedFields.Add(PlayerSlotBudgetsField);
        }

        if (observation.DisplayedUnallocatedUniversalSlots.HasValue)
        {
            observedFields.Add(PlayerUnallocatedUniversalSlotsField);
        }

        if (observation.LegendaryBookCostSlots is not null)
        {
            observedFields.Add(PlayerLegendaryBookCostSlotsField);
            observedFields.Add(PlayerLegendaryBookCostAssignmentsField);
        }

        var retainedSources = snapshot.FieldSources
            .Where(source => !observedFields.Contains(source.FieldPath));
        var observationSources = observedFields.Select(
            fieldPath => new SnapshotFieldSource(
                fieldPath,
                SnapshotDataSource.CurrentScreenObservation,
                observation.ObservedAtUtc,
                observation.EvidenceReference));

        var warnings = observation.DisplayedSlotBudgets is null
            ? snapshot.Warnings
            : snapshot.Warnings.RemoveAll(warning =>
                warning.Code
                == "RUNTIME_SLOT_CAPACITY_MODIFIERS_NOT_EVALUATED");
        if (!snapshot.Metadata.SaveLastWriteTimeUtc.IsAvailable)
        {
            warnings = warnings.Add(
                new SnapshotWarning(
                    "SAVE_TIMESTAMP_UNAVAILABLE",
                    "The current-screen observation was applied using source "
                    + "precedence because the save timestamp is unavailable."));
        }

        var slotBudgetConflict = observation.DisplayedSlotBudgets is not null
            && !SlotBudgetsEqual(
                snapshot.Player.SlotBudgets,
                observation.DisplayedSlotBudgets);
        var universalConflict =
            snapshot.Player.GenericSlotAllocation
                != observation.GenericSlotAllocation;
        if (slotBudgetConflict || universalConflict)
        {
            warnings = warnings.Add(
                new SnapshotWarning(
                    CombatSnapshotWarningCodes.PlayerObservationSaveConflict,
                    ConflictMessage(
                        snapshot.Player,
                        observation,
                        slotBudgetConflict,
                        universalConflict)));
        }

        return new CombatSnapshot(
            snapshot.Metadata,
            player,
            snapshot.Target,
            warnings,
            retainedSources.Concat(observationSources));
    }

    private static void ValidateObservedSkills(
        PlayerCombatSnapshot player,
        CombatLoadoutSnapshot observedLoadout)
    {
        var learnedById =
            player.LearnedSkills.ToDictionary(skill => skill.SkillId);

        foreach (var category in Enum.GetValues<SkillCategory>())
        {
            foreach (var skillId in observedLoadout.Get(category))
            {
                if (!learnedById.TryGetValue(skillId, out var skill))
                {
                    throw new ArgumentException(
                        $"Observed skill {skillId} is not learned by the player.",
                        nameof(observedLoadout));
                }

                if (skill.Category != category)
                {
                    throw new ArgumentException(
                        $"Observed skill {skillId} belongs to "
                        + $"{skill.Category}, not {category}.",
                        nameof(observedLoadout));
                }
            }
        }
    }

    private static bool SlotBudgetsEqual(
        SlotBudgetSet first,
        SlotBudgetSet second) => Enum.GetValues<SkillCategory>().All(
        category =>
        {
            var left = first[category];
            var right = second[category];
            return left.Capacity == right.Capacity
                && left.Used.IsAvailable == right.Used.IsAvailable
                && (!left.Used.IsAvailable
                    || left.Used.Value == right.Used.Value);
        });

    private static string ConflictMessage(
        PlayerCombatSnapshot saved,
        PlayerLoadoutObservation observed,
        bool slotBudgetConflict,
        bool universalConflict)
    {
        var differences = new List<string>();
        if (slotBudgetConflict)
        {
            differences.Add(
                $"save slot budgets [{Format(saved.SlotBudgets)}], "
                + "current-screen slot budgets "
                + $"[{Format(observed.DisplayedSlotBudgets!)}]");
        }

        if (universalConflict)
        {
            differences.Add(
                $"save universal slots [{Format(saved.GenericSlotAllocation)}], "
                + "current-screen universal slots "
                + $"[{Format(observed.GenericSlotAllocation)}]");
        }

        return "The newer current-screen player observation replaced "
            + "different save values; both values remain inspectable: "
            + string.Join("; ", differences)
            + ".";
    }

    private static string Format(SlotBudgetSet budgets) => string.Join(
        ", ",
        budgets.Values.Select(budget =>
            $"{budget.Category}="
            + (budget.Used.IsAvailable
                ? budget.Used.Value.ToString(
                    System.Globalization.CultureInfo.InvariantCulture)
                : "Unavailable")
            + "/"
            + budget.Capacity.ToString(
                System.Globalization.CultureInfo.InvariantCulture)));

    private static string Format(GenericSlotAllocation slots) =>
        $"total={slots.TotalSlots},attack={slots.Attack},"
        + $"agility={slots.Agility},defense={slots.Defense},"
        + $"assistance={slots.Assistance},unallocated={slots.Unallocated}";

    private static CombatSnapshot CopyWithWarning(
        CombatSnapshot snapshot,
        SnapshotWarning warning)
    {
        return new CombatSnapshot(
            snapshot.Metadata,
            snapshot.Player,
            snapshot.Target,
            snapshot.Warnings.Add(warning),
            snapshot.FieldSources);
    }
}
