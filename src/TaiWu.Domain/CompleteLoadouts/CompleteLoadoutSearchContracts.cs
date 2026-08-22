using System.Collections.Immutable;
using System.Globalization;
using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.TacticalCombat;

namespace TaiWu.Domain.CompleteLoadouts;

public sealed record CompleteLoadoutSearchBounds
{
    public CompleteLoadoutSearchBounds(
        int maximumReferenceItems =
            CompleteLoadoutReferenceLimits.DefaultMaximumItems,
        int maximumDeterministicVariants = 128,
        int maximumOptions = 32,
        int maximumExploredCombinations = 65_536,
        TimeSpan? maximumElapsed = null,
        int maximumResults = 256)
    {
        if (maximumReferenceItems is <= 0 or > 256)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumReferenceItems));
        }

        if (maximumDeterministicVariants is <= 0 or > 4_096)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumDeterministicVariants));
        }

        if (maximumOptions is <= 0 or > 32)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumOptions));
        }

        if (maximumExploredCombinations is <= 0 or > 1_000_000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumExploredCombinations));
        }

        var elapsed = maximumElapsed ?? TimeSpan.FromSeconds(2);
        if (elapsed <= TimeSpan.Zero || elapsed > TimeSpan.FromMinutes(10))
        {
            throw new ArgumentOutOfRangeException(nameof(maximumElapsed));
        }

        if (maximumResults is <= 0 or > 10_000)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumResults));
        }

        MaximumReferenceItems = maximumReferenceItems;
        MaximumDeterministicVariants = maximumDeterministicVariants;
        MaximumOptions = maximumOptions;
        MaximumExploredCombinations = maximumExploredCombinations;
        MaximumElapsed = elapsed;
        MaximumResults = maximumResults;
    }

    public int MaximumReferenceItems { get; }

    public int MaximumDeterministicVariants { get; }

    public int MaximumOptions { get; }

    public int MaximumExploredCombinations { get; }

    public TimeSpan MaximumElapsed { get; }

    public int MaximumResults { get; }

    public static CompleteLoadoutSearchBounds Default { get; } = new();

    internal string StableKey => string.Join(':',
        CompleteLoadoutText.Number(MaximumReferenceItems),
        CompleteLoadoutText.Number(MaximumDeterministicVariants),
        CompleteLoadoutText.Number(MaximumOptions),
        CompleteLoadoutText.Number(MaximumExploredCombinations),
        MaximumElapsed.Ticks.ToString(CultureInfo.InvariantCulture),
        CompleteLoadoutText.Number(MaximumResults));
}

public sealed record CompleteLoadoutCandidateAdmission
{
    public CompleteLoadoutCandidateAdmission(
        int skillId,
        SkillCategory category,
        PracticeDirection direction,
        IEnumerable<CompleteLoadoutCandidateAdmissionKind> kinds,
        IEnumerable<string>? evidenceReferences = null)
    {
        if (skillId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(skillId));
        }

        SkillId = skillId;
        Category = CompleteLoadoutText.Defined(category, nameof(category));
        Direction = CompleteLoadoutText.Defined(direction, nameof(direction));
        ArgumentNullException.ThrowIfNull(kinds);
        var values = kinds.ToImmutableArray();
        if (values.IsEmpty
            || values.Any(value => !Enum.IsDefined(value))
            || values.Distinct().Count() != values.Length)
        {
            throw new ArgumentException(
                "A complete-loadout candidate requires unique typed admission reasons.",
                nameof(kinds));
        }

        Kinds = [.. values.Order()];
        EvidenceReferences = CompleteLoadoutText.Evidence(
            evidenceReferences,
            nameof(evidenceReferences));
    }

    public int SkillId { get; }

    public SkillCategory Category { get; }

    public PracticeDirection Direction { get; }

    public ImmutableArray<CompleteLoadoutCandidateAdmissionKind> Kinds
    { get; }

    public ImmutableArray<string> EvidenceReferences { get; }

    internal string IdentityKey => string.Join(':',
        CompleteLoadoutText.Number(SkillId),
        CompleteLoadoutText.EnumKey(Direction));

    internal string StableKey => string.Join('|',
        IdentityKey,
        CompleteLoadoutText.EnumKey(Category),
        string.Join(',', Kinds.Select(CompleteLoadoutText.EnumKey)),
        string.Join("||", EvidenceReferences));
}

public sealed record CompleteLoadoutPruningRecord
{
    public CompleteLoadoutPruningRecord(
        int skillId,
        PracticeDirection direction,
        CompleteLoadoutPruningRuleKind rule,
        string reasonCode,
        int? dominatorSkillId = null,
        PracticeDirection? dominatorDirection = null)
    {
        if (skillId < 0 || dominatorSkillId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(skillId));
        }

        SkillId = skillId;
        Direction = CompleteLoadoutText.Defined(direction, nameof(direction));
        Rule = CompleteLoadoutText.Defined(rule, nameof(rule));
        ReasonCode = CompleteLoadoutText.Code(reasonCode, nameof(reasonCode));
        if (dominatorDirection.HasValue)
        {
            _ = CompleteLoadoutText.Defined(
                dominatorDirection.Value,
                nameof(dominatorDirection));
        }

        if (dominatorSkillId.HasValue != dominatorDirection.HasValue
            || (Rule == CompleteLoadoutPruningRuleKind
                    .DominatedRoleAndContribution)
                != dominatorSkillId.HasValue)
        {
            throw new ArgumentException(
                "Only dominance pruning requires one complete dominator identity.");
        }

        DominatorSkillId = dominatorSkillId;
        DominatorDirection = dominatorDirection;
    }

    public int SkillId { get; }

    public PracticeDirection Direction { get; }

    public CompleteLoadoutPruningRuleKind Rule { get; }

    public string ReasonCode { get; }

    public int? DominatorSkillId { get; }

    public PracticeDirection? DominatorDirection { get; }

    internal string IdentityKey => string.Join(':',
        CompleteLoadoutText.Number(SkillId),
        CompleteLoadoutText.EnumKey(Direction));

    internal string StableKey => string.Join('|',
        IdentityKey,
        CompleteLoadoutText.EnumKey(Rule),
        ReasonCode,
        DominatorSkillId.HasValue
            ? CompleteLoadoutText.Number(DominatorSkillId.Value)
            : "NO_DOMINATOR",
        DominatorDirection.HasValue
            ? CompleteLoadoutText.EnumKey(DominatorDirection.Value)
            : "NO_DOMINATOR_DIRECTION");
}

public sealed record CompleteLoadoutPruningCount
{
    internal CompleteLoadoutPruningCount(
        CompleteLoadoutPruningRuleKind rule,
        int count)
    {
        Rule = CompleteLoadoutText.Defined(rule, nameof(rule));
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        Count = count;
    }

    public CompleteLoadoutPruningRuleKind Rule { get; }

    public int Count { get; }

    internal string StableKey => string.Join(':',
        CompleteLoadoutText.EnumKey(Rule),
        CompleteLoadoutText.Number(Count));
}

public sealed record CompleteLoadoutSearchCandidate
{
    public CompleteLoadoutSearchCandidate(
        CompleteLoadoutSearchPhase phase,
        CompleteSelectedLoadout loadout,
        CompleteLoadoutExecutionReadiness executionReadiness,
        IEnumerable<CompleteLoadoutCandidateAdmission> admissions)
    {
        Phase = CompleteLoadoutText.Defined(phase, nameof(phase));
        Loadout = loadout ?? throw new ArgumentNullException(nameof(loadout));
        ExecutionReadiness = executionReadiness
            ?? throw new ArgumentNullException(nameof(executionReadiness));
        if (ExecutionReadiness.State
            == CompleteLoadoutExecutionReadinessState.NotFeasible)
        {
            throw new ArgumentException(
                "A retained search candidate must be executable.",
                nameof(executionReadiness));
        }

        Admissions = CompleteLoadoutText.CopyUnique(
            admissions,
            item => item.IdentityKey,
            "candidate admission",
            nameof(admissions));
        var selectedKeys = Loadout.Skills.Select(item => string.Join(':',
                CompleteLoadoutText.Number(item.SkillId),
                CompleteLoadoutText.EnumKey(item.Direction)))
            .Order(StringComparer.Ordinal);
        if (!selectedKeys.SequenceEqual(
                Admissions.Select(item => item.IdentityKey)
                    .Order(StringComparer.Ordinal),
                StringComparer.Ordinal))
        {
            throw new ArgumentException(
                "Candidate admissions must cover every selected skill direction exactly once.",
                nameof(admissions));
        }

        Fingerprint = CompleteLoadoutText.Fingerprint(SemanticKey);
    }

    public CompleteLoadoutSearchPhase Phase { get; }

    public CompleteSelectedLoadout Loadout { get; }

    public CompleteLoadoutExecutionReadiness ExecutionReadiness { get; }

    public ImmutableArray<CompleteLoadoutCandidateAdmission> Admissions
    { get; }

    public string Fingerprint { get; }

    internal string SemanticKey => string.Join('|',
        "COMPLETE_LOADOUT_SEARCH_CANDIDATE_V1",
        CompleteLoadoutText.EnumKey(Phase),
        Loadout.Fingerprint,
        ExecutionReadiness.Fingerprint,
        string.Join("||", Admissions.Select(item => item.StableKey)));
}

public sealed record CompleteLoadoutSearchCoverage
{
    public CompleteLoadoutSearchCoverage(
        CompleteLoadoutSearchBounds bounds,
        int referenceItemCount,
        bool exactReferenceEvaluated,
        bool candidateDiscoveryCompleted,
        int generatedDeterministicVariantCount,
        int evaluatedDeterministicVariantCount,
        int candidateUniverseCount,
        int searchedOptionCount,
        int exploredCombinationCount,
        int feasibleCandidateCount,
        int retainedCandidateCount,
        IEnumerable<CompleteLoadoutSearchTerminationKind>? terminations,
        TimeSpan elapsed)
    {
        Bounds = bounds ?? throw new ArgumentNullException(nameof(bounds));
        ReferenceItemCount = NonNegative(
            referenceItemCount,
            nameof(referenceItemCount));
        ExactReferenceEvaluated = exactReferenceEvaluated;
        CandidateDiscoveryCompleted = candidateDiscoveryCompleted;
        GeneratedDeterministicVariantCount = NonNegative(
            generatedDeterministicVariantCount,
            nameof(generatedDeterministicVariantCount));
        EvaluatedDeterministicVariantCount = NonNegative(
            evaluatedDeterministicVariantCount,
            nameof(evaluatedDeterministicVariantCount));
        CandidateUniverseCount = NonNegative(
            candidateUniverseCount,
            nameof(candidateUniverseCount));
        SearchedOptionCount = NonNegative(
            searchedOptionCount,
            nameof(searchedOptionCount));
        ExploredCombinationCount = NonNegative(
            exploredCombinationCount,
            nameof(exploredCombinationCount));
        FeasibleCandidateCount = NonNegative(
            feasibleCandidateCount,
            nameof(feasibleCandidateCount));
        RetainedCandidateCount = NonNegative(
            retainedCandidateCount,
            nameof(retainedCandidateCount));
        var endings = (terminations ?? []).ToImmutableArray();
        if (endings.Any(value => !Enum.IsDefined(value))
            || endings.Distinct().Count() != endings.Length)
        {
            throw new ArgumentException(
                "Search termination reasons must be unique defined values.",
                nameof(terminations));
        }

        Terminations = [.. endings.Order()];
        if (elapsed < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsed));
        }

        Elapsed = elapsed;
        ValidateCounts();
        Fingerprint = CompleteLoadoutText.Fingerprint(SemanticKey);
    }

    public CompleteLoadoutSearchBounds Bounds { get; }

    public int ReferenceItemCount { get; }

    public bool ExactReferenceEvaluated { get; }

    public bool CandidateDiscoveryCompleted { get; }

    public int GeneratedDeterministicVariantCount { get; }

    public int EvaluatedDeterministicVariantCount { get; }

    public int CandidateUniverseCount { get; }

    public int SearchedOptionCount { get; }

    public int ExploredCombinationCount { get; }

    public int FeasibleCandidateCount { get; }

    public int RetainedCandidateCount { get; }

    public ImmutableArray<CompleteLoadoutSearchTerminationKind> Terminations
    { get; }

    public TimeSpan Elapsed { get; }

    public bool IsComplete => Terminations.IsEmpty;

    public string Fingerprint { get; }

    internal string SemanticKey => string.Join('|',
        "COMPLETE_LOADOUT_SEARCH_COVERAGE_V1",
        Bounds.StableKey,
        CompleteLoadoutText.Number(ReferenceItemCount),
        ExactReferenceEvaluated ? "EXACT_EVALUATED" : "EXACT_NOT_EVALUATED",
        CandidateDiscoveryCompleted
            ? "DISCOVERY_COMPLETED"
            : "DISCOVERY_NOT_COMPLETED",
        CompleteLoadoutText.Number(GeneratedDeterministicVariantCount),
        CompleteLoadoutText.Number(EvaluatedDeterministicVariantCount),
        CompleteLoadoutText.Number(CandidateUniverseCount),
        CompleteLoadoutText.Number(SearchedOptionCount),
        CompleteLoadoutText.Number(ExploredCombinationCount),
        CompleteLoadoutText.Number(FeasibleCandidateCount),
        CompleteLoadoutText.Number(RetainedCandidateCount),
        string.Join(',', Terminations.Select(CompleteLoadoutText.EnumKey)));

    private void ValidateCounts()
    {
        if (ReferenceItemCount > Bounds.MaximumReferenceItems
            && !Terminations.Contains(
                CompleteLoadoutSearchTerminationKind.ReferenceItemLimit)
            || GeneratedDeterministicVariantCount
                > Bounds.MaximumDeterministicVariants
            || EvaluatedDeterministicVariantCount
                > GeneratedDeterministicVariantCount
            || SearchedOptionCount > CandidateUniverseCount
            || SearchedOptionCount > Bounds.MaximumOptions
            || ExploredCombinationCount
                > Bounds.MaximumExploredCombinations
            || RetainedCandidateCount > FeasibleCandidateCount
            || RetainedCandidateCount > Bounds.MaximumResults)
        {
            throw new ArgumentException(
                "Complete-loadout search counts exceed their stable bounds.");
        }

        if (!CandidateDiscoveryCompleted
            && (CandidateUniverseCount != 0
                || SearchedOptionCount != 0
                || GeneratedDeterministicVariantCount != 0
                || EvaluatedDeterministicVariantCount != 0
                || ExploredCombinationCount != 0))
        {
            throw new ArgumentException(
                "Candidate search cannot proceed before discovery completes.");
        }

        if (Terminations.Contains(
                CompleteLoadoutSearchTerminationKind.ReferenceItemLimit)
            && ReferenceItemCount <= Bounds.MaximumReferenceItems
            || Terminations.Contains(
                CompleteLoadoutSearchTerminationKind
                    .DeterministicVariantLimit)
            && GeneratedDeterministicVariantCount
                != Bounds.MaximumDeterministicVariants
            || Terminations.Contains(
                CompleteLoadoutSearchTerminationKind.OptionLimit)
            && SearchedOptionCount != Bounds.MaximumOptions
            || Terminations.Contains(
                CompleteLoadoutSearchTerminationKind.CombinationLimit)
            && ExploredCombinationCount
                != Bounds.MaximumExploredCombinations
            || Terminations.Contains(
                CompleteLoadoutSearchTerminationKind.ResultLimit)
            && RetainedCandidateCount != Bounds.MaximumResults
            || Terminations.Contains(
                CompleteLoadoutSearchTerminationKind.ElapsedLimit)
            && Elapsed < Bounds.MaximumElapsed)
        {
            throw new ArgumentException(
                "A reported search bound must be reached exactly.");
        }
    }

    private static int NonNegative(int value, string parameterName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }

        return value;
    }
}

public sealed record CompleteLoadoutSearchRequest
{
    public CompleteLoadoutSearchRequest(
        CompleteLoadoutReference reference,
        PlayerCombatSnapshot player,
        TacticalExecutionContext context,
        TacticalCombatRuleResolution ruleResolution,
        TacticalCandidateDiscoveryResult? discovery = null,
        CompleteLoadoutSearchBounds? bounds = null,
        TacticalCandidateDiscoveryLimits? discoveryLimits = null)
    {
        Reference = reference
            ?? throw new ArgumentNullException(nameof(reference));
        Player = player ?? throw new ArgumentNullException(nameof(player));
        Context = context ?? throw new ArgumentNullException(nameof(context));
        RuleResolution = ruleResolution
            ?? throw new ArgumentNullException(nameof(ruleResolution));
        Discovery = discovery;
        Bounds = bounds ?? CompleteLoadoutSearchBounds.Default;
        DiscoveryLimits = discoveryLimits
            ?? TacticalCandidateDiscoveryLimits.Default;
        if (!string.Equals(
                Context.RuleSetFingerprint,
                RuleResolution.RuleSetFingerprint,
                StringComparison.Ordinal)
            || Context.RuleResolutionStatus != RuleResolution.Status
            || Discovery is not null && !string.Equals(
                Context.SemanticFingerprint,
                Discovery.ContextSemanticFingerprint,
                StringComparison.Ordinal)
            || Discovery is not null
            && Discovery.LearnedSkillCount != Player.LearnedSkills.Length)
        {
            throw new ArgumentException(
                "Complete-loadout search inputs must come from one tactical projection.");
        }
    }

    public CompleteLoadoutReference Reference { get; }

    public PlayerCombatSnapshot Player { get; }

    public TacticalExecutionContext Context { get; }

    public TacticalCombatRuleResolution RuleResolution { get; }

    public TacticalCandidateDiscoveryResult? Discovery { get; }

    public CompleteLoadoutSearchBounds Bounds { get; }

    public TacticalCandidateDiscoveryLimits DiscoveryLimits { get; }
}

public sealed record CompleteLoadoutSearchResult
{
    public CompleteLoadoutSearchResult(
        string referenceFingerprint,
        CompleteLoadoutExactReferenceEvaluation? exactEvaluation,
        TacticalCandidateDiscoveryResult? discovery,
        TacticalCombatRuleResolution ruleResolution,
        IEnumerable<CompleteLoadoutCandidateAdmission> candidateAdmissions,
        IEnumerable<CompleteLoadoutPruningRecord> pruning,
        IEnumerable<CompleteLoadoutSearchCandidate> candidates,
        CompleteLoadoutSearchCoverage coverage)
    {
        ReferenceFingerprint = CompleteLoadoutText.ValidateFingerprint(
            referenceFingerprint,
            nameof(referenceFingerprint));
        ExactEvaluation = exactEvaluation;
        Discovery = discovery;
        RuleResolution = ruleResolution
            ?? throw new ArgumentNullException(nameof(ruleResolution));
        CandidateAdmissions = CompleteLoadoutText.CopyUnique(
            candidateAdmissions,
            item => item.IdentityKey,
            "search admission",
            nameof(candidateAdmissions));
        Pruning = CompleteLoadoutText.CopyUnique(
            pruning,
            item => item.IdentityKey,
            "search pruning record",
            nameof(pruning));
        PruningCounts =
        [
            .. Pruning.GroupBy(item => item.Rule)
                .OrderBy(group => group.Key)
                .Select(group => new CompleteLoadoutPruningCount(
                    group.Key,
                    group.Count()))
        ];
        ArgumentNullException.ThrowIfNull(candidates);
        var retained = candidates.ToImmutableArray();
        if (retained.Any(item => item is null)
            || retained.GroupBy(
                    item => item.Loadout.Fingerprint,
                    StringComparer.Ordinal)
                .Any(group => group.Count() > 1)
            || retained.Zip(retained.Skip(1)).Any(pair =>
                pair.First.Phase > pair.Second.Phase))
        {
            throw new ArgumentException(
                "Search candidates must be unique and retain exact, variant, then general phase order.",
                nameof(candidates));
        }

        Candidates = retained;
        Coverage = coverage ?? throw new ArgumentNullException(nameof(coverage));
        if (Coverage.ExactReferenceEvaluated != (ExactEvaluation is not null)
            || Coverage.CandidateDiscoveryCompleted != (Discovery is not null)
            || Coverage.CandidateUniverseCount != CandidateAdmissions.Length
            || Coverage.RetainedCandidateCount != Candidates.Length
            || ExactEvaluation is not null
            && !string.Equals(
                ExactEvaluation.Feasibility.ReferenceFingerprint,
                ReferenceFingerprint,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Complete-loadout search output does not match its coverage.");
        }

        SearchCompleteness = Coverage.Terminations.Contains(
                CompleteLoadoutSearchTerminationKind.Cancelled)
            ? CompleteLoadoutSearchCompleteness.Cancelled()
            : Coverage.IsComplete
                ? CompleteLoadoutSearchCompleteness.Exhaustive()
                : CompleteLoadoutSearchCompleteness.Bounded(
                    TerminationCode(Coverage.Terminations[0]));
        Fingerprint = CompleteLoadoutText.Fingerprint(SemanticKey);
    }

    public string ReferenceFingerprint { get; }

    public CompleteLoadoutExactReferenceEvaluation? ExactEvaluation { get; }

    public TacticalCandidateDiscoveryResult? Discovery { get; }

    public TacticalCombatRuleResolution RuleResolution { get; }

    public ImmutableArray<CompleteLoadoutCandidateAdmission>
        CandidateAdmissions
    { get; }

    public ImmutableArray<CompleteLoadoutPruningRecord> Pruning { get; }

    public ImmutableArray<CompleteLoadoutPruningCount> PruningCounts { get; }

    public ImmutableArray<CompleteLoadoutSearchCandidate> Candidates { get; }

    public CompleteLoadoutSearchCoverage Coverage { get; }

    public CompleteLoadoutSearchCompleteness SearchCompleteness { get; }

    public string Fingerprint { get; }

    internal string SemanticKey => string.Join('\n',
        "COMPLETE_LOADOUT_SEARCH_RESULT_V1",
        ReferenceFingerprint,
        ExactEvaluation?.Feasibility.Fingerprint ?? "NO_EXACT_EVALUATION",
        Discovery?.SemanticFingerprint ?? "DISCOVERY_NOT_COMPLETED",
        RuleResolution.RuleSetFingerprint,
        RuleResolution.GameDataVersion,
        CompleteLoadoutText.EnumKey(RuleResolution.Status),
        Coverage.Fingerprint,
        SearchCompleteness.Fingerprint,
        string.Join("\n", CandidateAdmissions.Select(item => item.StableKey)),
        string.Join("\n", PruningCounts.Select(item => item.StableKey)),
        string.Join("\n", Pruning.Select(item => item.StableKey)),
        string.Join("\n", Candidates.Select(item => item.SemanticKey)));

    private static string TerminationCode(
        CompleteLoadoutSearchTerminationKind kind) => kind switch
        {
            CompleteLoadoutSearchTerminationKind.ReferenceItemLimit =>
                "REFERENCE_ITEM_LIMIT",
            CompleteLoadoutSearchTerminationKind
                    .DeterministicVariantLimit =>
                "DETERMINISTIC_VARIANT_LIMIT",
            CompleteLoadoutSearchTerminationKind.OptionLimit =>
                "OPTION_LIMIT",
            CompleteLoadoutSearchTerminationKind.CombinationLimit =>
                "COMBINATION_LIMIT",
            CompleteLoadoutSearchTerminationKind.ElapsedLimit =>
                "ELAPSED_LIMIT",
            CompleteLoadoutSearchTerminationKind.ResultLimit =>
                "RESULT_LIMIT",
            CompleteLoadoutSearchTerminationKind.Cancelled =>
                "CANCELLED",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
}
