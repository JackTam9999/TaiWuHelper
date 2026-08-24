using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using TaiWu.Domain.CombatSnapshots;
using TaiWuAPI.Contracts.CombatRecommendations;

namespace TaiWuAPI.Presentation;

public enum CurrentLoadoutObservationEditorStatus
{
    Initial,
    Editing,
    Invalid,
    Review,
    Applying,
    Applied,
    Stale,
    Error,
    Cleared
}

public sealed record CurrentLoadoutObservationSkillOption
{
    public CurrentLoadoutObservationSkillOption(
        int skillId,
        string name,
        SkillCategory category)
    {
        if (skillId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(skillId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "An observation skill option requires a display name.",
                nameof(name));
        }

        if (!Enum.IsDefined(category))
        {
            throw new ArgumentOutOfRangeException(nameof(category));
        }

        SkillId = skillId;
        Name = name.Trim();
        Category = category;
    }

    public int SkillId { get; }

    public string Name { get; }

    public SkillCategory Category { get; }
}

public sealed class CurrentSlotBudgetEditorValue
{
    public string Used { get; set; } = string.Empty;

    public string Capacity { get; set; } = string.Empty;
}

public sealed class CurrentLoadoutObservationEditorState
{
    private const string EvidencePrefix = "ui:current-screen:sha256:";
    private readonly Dictionary<SkillCategory, CurrentSlotBudgetEditorValue>
        _budgets = Enum.GetValues<SkillCategory>().ToDictionary(
            category => category,
            _ => new CurrentSlotBudgetEditorValue());
    private readonly HashSet<int> _equippedSkillIds = [];

    public bool IsEnabled { get; private set; }

    public bool HasAppliedObservation { get; private set; }

    public CurrentLoadoutObservationEditorStatus Status { get; private set; } =
        CurrentLoadoutObservationEditorStatus.Initial;

    public string? ValidationCode { get; private set; }

    public DateTimeOffset? ObservedAtUtc { get; private set; }

    public string? SourceFingerprint { get; private set; }

    public string? EvidenceReference { get; private set; }

    public IReadOnlySet<int> EquippedSkillIds => _equippedSkillIds;

    public string UniversalTotal { get; set; } = string.Empty;

    public string UniversalAttack { get; set; } = string.Empty;

    public string UniversalAgility { get; set; } = string.Empty;

    public string UniversalDefense { get; set; } = string.Empty;

    public string UniversalAssistance { get; set; } = string.Empty;

    public string UniversalUnallocated { get; set; } = string.Empty;

    public bool CanApply => IsEnabled
        && Status != CurrentLoadoutObservationEditorStatus.Applying;

    public bool CanClear => IsEnabled || HasAppliedObservation;

    public CurrentSlotBudgetEditorValue Budget(SkillCategory category)
    {
        if (!Enum.IsDefined(category))
        {
            throw new ArgumentOutOfRangeException(nameof(category));
        }

        return _budgets[category];
    }

    public void SetEnabled(bool enabled, bool hasInitialRecommendation)
    {
        if (!enabled)
        {
            IsEnabled = false;
            Status = HasAppliedObservation
                ? CurrentLoadoutObservationEditorStatus.Stale
                : CurrentLoadoutObservationEditorStatus.Editing;
            return;
        }

        if (!hasInitialRecommendation)
        {
            IsEnabled = false;
            ValidationCode = "INITIAL_RECOMMENDATION_REQUIRED";
            Status = CurrentLoadoutObservationEditorStatus.Error;
            return;
        }

        IsEnabled = true;
        ValidationCode = null;
        Status = HasAppliedObservation
            ? CurrentLoadoutObservationEditorStatus.Stale
            : CurrentLoadoutObservationEditorStatus.Editing;
    }

    public void ToggleSkill(int skillId)
    {
        if (skillId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(skillId));
        }

        if (!_equippedSkillIds.Add(skillId))
        {
            _equippedSkillIds.Remove(skillId);
        }

        MarkDraftChanged();
    }

    public void PruneSkills(IEnumerable<int> availableSkillIds)
    {
        ArgumentNullException.ThrowIfNull(availableSkillIds);
        var available = availableSkillIds.ToHashSet();
        _equippedSkillIds.RemoveWhere(skillId => !available.Contains(skillId));
    }

    public void MarkDraftChanged()
    {
        ValidationCode = null;
        ObservedAtUtc = null;
        SourceFingerprint = null;
        EvidenceReference = null;
        Status = HasAppliedObservation
            ? CurrentLoadoutObservationEditorStatus.Stale
            : CurrentLoadoutObservationEditorStatus.Editing;
    }

    public bool TryCreateRequest(
        DateTimeOffset observedAt,
        IEnumerable<CurrentLoadoutObservationSkillOption> skillOptions,
        out CurrentScreenLoadoutRequest? request)
    {
        request = null;
        if (!IsEnabled)
        {
            return Invalid("OBSERVATION_NOT_ENABLED");
        }

        if (observedAt == default)
        {
            return Invalid("OBSERVATION_TIME_REQUIRED");
        }

        ArgumentNullException.ThrowIfNull(skillOptions);
        var options = skillOptions.ToArray();
        if (options.Any(option => option is null))
        {
            throw new ArgumentException(
                "Observation skill options cannot contain nulls.",
                nameof(skillOptions));
        }

        var optionById = options.ToDictionary(option => option.SkillId);
        if (_equippedSkillIds.Any(skillId => !optionById.ContainsKey(skillId)))
        {
            return Invalid("SELECTED_SKILL_UNAVAILABLE");
        }

        var parsedBudgets = new Dictionary<SkillCategory, (int Used, int Cap)>();
        foreach (var category in Enum.GetValues<SkillCategory>())
        {
            var budget = _budgets[category];
            if (!TryNumber(budget.Used, out var used)
                || !TryNumber(budget.Capacity, out var capacity))
            {
                return false;
            }

            if (used > capacity)
            {
                return Invalid("USED_EXCEEDS_CAPACITY");
            }

            parsedBudgets.Add(category, (used, capacity));
        }

        if (!TryNumber(UniversalTotal, out var total)
            || !TryNumber(UniversalAttack, out var attack)
            || !TryNumber(UniversalAgility, out var agility)
            || !TryNumber(UniversalDefense, out var defense)
            || !TryNumber(UniversalAssistance, out var assistance)
            || !TryNumber(UniversalUnallocated, out var unallocated))
        {
            return false;
        }

        if ((long)attack + agility + defense + assistance + unallocated
            != total)
        {
            return Invalid("UNIVERSAL_TOTAL_MISMATCH");
        }

        var equipped = new CombatLoadoutRequest
        {
            NeigongSkillIds = Selected(
                SkillCategory.Neigong,
                optionById),
            AttackSkillIds = Selected(SkillCategory.Attack, optionById),
            AgilitySkillIds = Selected(SkillCategory.Agility, optionById),
            DefenseSkillIds = Selected(SkillCategory.Defense, optionById),
            AssistanceSkillIds = Selected(
                SkillCategory.Assistance,
                optionById)
        };
        var displayedBudgets = new DisplayedSlotBudgetSetRequest
        {
            Neigong = BudgetRequest(
                parsedBudgets[SkillCategory.Neigong]),
            Attack = BudgetRequest(parsedBudgets[SkillCategory.Attack]),
            Agility = BudgetRequest(parsedBudgets[SkillCategory.Agility]),
            Defense = BudgetRequest(parsedBudgets[SkillCategory.Defense]),
            Assistance = BudgetRequest(
                parsedBudgets[SkillCategory.Assistance])
        };
        var universal = new GenericSlotAllocationRequest
        {
            TotalSlots = total,
            Attack = attack,
            Agility = agility,
            Defense = defense,
            Assistance = assistance,
            Unallocated = unallocated
        };
        SourceFingerprint = Fingerprint(
            equipped,
            displayedBudgets,
            universal);
        EvidenceReference = EvidencePrefix + SourceFingerprint;
        request = new CurrentScreenLoadoutRequest
        {
            ObservedAt = observedAt.ToUniversalTime(),
            EvidenceReference = EvidenceReference,
            EquippedSkills = equipped,
            GenericSlotAllocation = universal,
            DisplayedSlotBudgets = displayedBudgets
        };

        try
        {
            _ = request.ToDomain();
        }
        catch (ArgumentException)
        {
            request = null;
            return Invalid("OBSERVATION_VALUES_INVALID");
        }

        ObservedAtUtc = request.ObservedAt;
        ValidationCode = null;
        Status = CurrentLoadoutObservationEditorStatus.Review;
        return true;
    }

    public void MarkApplying()
    {
        Status = CurrentLoadoutObservationEditorStatus.Applying;
        ValidationCode = null;
    }

    public void MarkApplied(CurrentScreenLoadoutRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        _ = request.ToDomain();
        IsEnabled = true;
        HasAppliedObservation = true;
        ObservedAtUtc = request.ObservedAt.ToUniversalTime();
        EvidenceReference = request.EvidenceReference;
        SourceFingerprint = request.EvidenceReference.StartsWith(
            EvidencePrefix,
            StringComparison.Ordinal)
            ? request.EvidenceReference[EvidencePrefix.Length..]
            : null;
        ValidationCode = null;
        Status = CurrentLoadoutObservationEditorStatus.Applied;
    }

    public void LoadApplied(PlayerLoadoutObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (observation.DisplayedSlotBudgets is null
            || !observation.DisplayedUnallocatedUniversalSlots.HasValue)
        {
            throw new ArgumentException(
                "The editor can load only a complete current-screen observation.",
                nameof(observation));
        }

        _equippedSkillIds.Clear();
        foreach (var category in Enum.GetValues<SkillCategory>())
        {
            foreach (var skillId in observation.EquippedSkills.Get(category))
            {
                _equippedSkillIds.Add(skillId);
            }

            var source = observation.DisplayedSlotBudgets[category];
            if (!source.Used.IsAvailable)
            {
                throw new ArgumentException(
                    "Displayed slot usage must be available.",
                    nameof(observation));
            }

            var target = _budgets[category];
            target.Used = Text(source.Used.Value);
            target.Capacity = Text(source.Capacity);
        }

        var universal = observation.GenericSlotAllocation;
        UniversalTotal = Text(universal.TotalSlots);
        UniversalAttack = Text(universal.Attack);
        UniversalAgility = Text(universal.Agility);
        UniversalDefense = Text(universal.Defense);
        UniversalAssistance = Text(universal.Assistance);
        UniversalUnallocated = Text(
            observation.DisplayedUnallocatedUniversalSlots.Value);
        IsEnabled = true;
        HasAppliedObservation = true;
        ObservedAtUtc = observation.ObservedAtUtc;
        EvidenceReference = observation.EvidenceReference;
        SourceFingerprint = observation.EvidenceReference.StartsWith(
            EvidencePrefix,
            StringComparison.Ordinal)
            ? observation.EvidenceReference[EvidencePrefix.Length..]
            : null;
        ValidationCode = null;
        Status = CurrentLoadoutObservationEditorStatus.Applied;
    }

    public void MarkError(string validationCode)
    {
        ValidationCode = Defined(validationCode, nameof(validationCode));
        Status = CurrentLoadoutObservationEditorStatus.Error;
    }

    public void Clear()
    {
        ResetValues();
        Status = CurrentLoadoutObservationEditorStatus.Cleared;
    }

    public void ResetForTarget()
    {
        ResetValues();
        Status = CurrentLoadoutObservationEditorStatus.Initial;
    }

    private bool TryNumber(string value, out int result)
    {
        result = 0;
        if (string.IsNullOrWhiteSpace(value))
        {
            return Invalid("OBSERVATION_VALUE_REQUIRED");
        }

        if (!int.TryParse(
            value,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out result))
        {
            return Invalid("OBSERVATION_VALUE_INVALID");
        }

        return result >= 0 || Invalid("OBSERVATION_VALUE_NEGATIVE");
    }

    private bool Invalid(string code)
    {
        ValidationCode = code;
        Status = CurrentLoadoutObservationEditorStatus.Invalid;
        return false;
    }

    private int[] Selected(
        SkillCategory category,
        IReadOnlyDictionary<int, CurrentLoadoutObservationSkillOption>
            optionById) =>
    [
        .. _equippedSkillIds
            .Where(skillId => optionById[skillId].Category == category)
            .Order()
    ];

    private static DisplayedSlotBudgetRequest BudgetRequest(
        (int Used, int Cap) value) => new()
        {
            Used = value.Used,
            Capacity = value.Cap
        };

    private static string Fingerprint(
        CombatLoadoutRequest equipped,
        DisplayedSlotBudgetSetRequest budgets,
        GenericSlotAllocationRequest universal)
    {
        var canonical = new StringBuilder(
            "CURRENT_LOADOUT_OBSERVATION_V1\n");
        AppendSkills("Neigong", equipped.NeigongSkillIds);
        AppendSkills("Attack", equipped.AttackSkillIds);
        AppendSkills("Agility", equipped.AgilitySkillIds);
        AppendSkills("Defense", equipped.DefenseSkillIds);
        AppendSkills("Assistance", equipped.AssistanceSkillIds);
        AppendBudget("Neigong", budgets.Neigong!);
        AppendBudget("Attack", budgets.Attack!);
        AppendBudget("Agility", budgets.Agility!);
        AppendBudget("Defense", budgets.Defense!);
        AppendBudget("Assistance", budgets.Assistance!);
        canonical.Append("UNIVERSAL|")
            .Append(universal.TotalSlots).Append('|')
            .Append(universal.Attack).Append('|')
            .Append(universal.Agility).Append('|')
            .Append(universal.Defense).Append('|')
            .Append(universal.Assistance).Append('|')
            .Append(universal.Unallocated).Append('\n');
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(canonical.ToString())));

        void AppendSkills(string category, IEnumerable<int> skillIds)
        {
            canonical.Append("SKILLS|").Append(category).Append('|')
                .AppendJoin(',', skillIds.Order())
                .Append('\n');
        }

        void AppendBudget(
            string category,
            DisplayedSlotBudgetRequest budget)
        {
            canonical.Append("BUDGET|").Append(category).Append('|')
                .Append(budget.Used).Append('|')
                .Append(budget.Capacity).Append('\n');
        }
    }

    private void ResetValues()
    {
        IsEnabled = false;
        HasAppliedObservation = false;
        ValidationCode = null;
        ObservedAtUtc = null;
        SourceFingerprint = null;
        EvidenceReference = null;
        _equippedSkillIds.Clear();
        foreach (var budget in _budgets.Values)
        {
            budget.Used = string.Empty;
            budget.Capacity = string.Empty;
        }

        UniversalTotal = string.Empty;
        UniversalAttack = string.Empty;
        UniversalAgility = string.Empty;
        UniversalDefense = string.Empty;
        UniversalAssistance = string.Empty;
        UniversalUnallocated = string.Empty;
    }

    private static string Text(int value) => value.ToString(
        CultureInfo.InvariantCulture);

    private static string Defined(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "A validation code is required.",
                parameterName);
        }

        return value.Trim();
    }
}
