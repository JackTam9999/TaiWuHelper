using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using TaiWu.Domain.CompanionCandidates;
using TaiWu.Domain.CompanionDevelopment;

namespace TaiWu.Application.CompanionDevelopment;

public sealed class CompanionDevelopmentObjectiveSelection
{
    public CompanionDevelopmentObjectiveSelection(
        CompanionDevelopmentObjectiveIdentity identity,
        string semanticVersion,
        CandidateDisciplineIdentity discipline,
        short minimumValue)
    {
        Identity = identity ?? throw new ArgumentNullException(nameof(identity));
        SemanticVersion = CompanionDevelopmentPlanningText.Stable(
            semanticVersion,
            nameof(semanticVersion));
        Discipline = discipline
            ?? throw new ArgumentNullException(nameof(discipline));
        MinimumValue = minimumValue;
        Fingerprint = CompanionDevelopmentPlanningText.Fingerprint(string.Join('|',
            Identity.Value,
            SemanticVersion,
            ((int)Discipline.Domain).ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            Discipline.Type.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            MinimumValue.ToString(
                System.Globalization.CultureInfo.InvariantCulture)));
    }

    public CompanionDevelopmentObjectiveIdentity Identity { get; }

    public string SemanticVersion { get; }

    public CandidateDisciplineIdentity Discipline { get; }

    public short MinimumValue { get; }

    public string Fingerprint { get; }

    public static CompanionDevelopmentObjectiveSelection MartialBaseAptitude(
        CandidateDisciplineIdentity discipline,
        short minimumValue) => new(
        new CompanionDevelopmentObjectiveIdentity(
            VerifiedCompanionDevelopmentObjectives
                .MartialBaseAptitudeTargetIdentity),
        VerifiedCompanionDevelopmentObjectives.SemanticVersion,
        discipline,
        minimumValue);
}

public sealed class CompanionDevelopmentPlanningRequest
{
    public CompanionDevelopmentPlanningRequest(
        CandidateIdentity selectedCharacter,
        string candidateSourceRuleIdentity,
        string candidateSourceRuleVersion,
        CompanionDevelopmentObjectiveSelection objective,
        CompanionDevelopmentOpportunityRegistryIdentity registryIdentity,
        string registrySemanticVersion,
        CompanionDevelopmentPlanBounds bounds,
        CompanionDevelopmentObjectiveSelection? comparisonObjective = null)
    {
        SelectedCharacter = selectedCharacter
            ?? throw new ArgumentNullException(nameof(selectedCharacter));
        CandidateSourceRuleIdentity = CompanionDevelopmentPlanningText.Stable(
            candidateSourceRuleIdentity,
            nameof(candidateSourceRuleIdentity));
        CandidateSourceRuleVersion = CompanionDevelopmentPlanningText.Stable(
            candidateSourceRuleVersion,
            nameof(candidateSourceRuleVersion));
        Objective = objective ?? throw new ArgumentNullException(nameof(objective));
        RegistryIdentity = registryIdentity
            ?? throw new ArgumentNullException(nameof(registryIdentity));
        RegistrySemanticVersion = CompanionDevelopmentPlanningText.Stable(
            registrySemanticVersion,
            nameof(registrySemanticVersion));
        Bounds = bounds ?? throw new ArgumentNullException(nameof(bounds));
        if (comparisonObjective is not null
            && string.Equals(
                objective.Fingerprint,
                comparisonObjective.Fingerprint,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "A comparison development objective must be semantically different.",
                nameof(comparisonObjective));
        }

        ComparisonObjective = comparisonObjective;
        Fingerprint = CreateFingerprint();
    }

    public CandidateIdentity SelectedCharacter { get; }

    public string CandidateSourceRuleIdentity { get; }

    public string CandidateSourceRuleVersion { get; }

    public CompanionDevelopmentObjectiveSelection Objective { get; }

    public CompanionDevelopmentOpportunityRegistryIdentity RegistryIdentity
    {
        get;
    }

    public string RegistrySemanticVersion { get; }

    public CompanionDevelopmentPlanBounds Bounds { get; }

    public CompanionDevelopmentObjectiveSelection? ComparisonObjective { get; }

    public string Fingerprint { get; }

    public static CompanionDevelopmentPlanningRequest CurrentGapOnly(
        CandidateIdentity selectedCharacter,
        CandidateDisciplineIdentity discipline,
        short minimumValue) => new(
        selectedCharacter,
        CompanionDevelopmentSnapshot.CandidateSourceRuleIdentity,
        CompanionDevelopmentSnapshot.CandidateSourceRuleVersion,
        CompanionDevelopmentObjectiveSelection.MartialBaseAptitude(
            discipline,
            minimumValue),
        new CompanionDevelopmentOpportunityRegistryIdentity(
            VerifiedCompanionDevelopmentOpportunityRegistry.Identity),
        VerifiedCompanionDevelopmentOpportunityRegistry.SemanticVersion,
        CompanionDevelopmentPlanBounds.GapOnly());

    private string CreateFingerprint()
    {
        var canonical = string.Join('|',
            "COMPANION_DEVELOPMENT_PLANNING_REQUEST",
            "1",
            SelectedCharacter.CharacterId.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            CandidateSourceRuleIdentity,
            CandidateSourceRuleVersion,
            Objective.Fingerprint,
            RegistryIdentity.Value,
            RegistrySemanticVersion,
            Bounds.MaximumOpportunityEvaluations.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            Bounds.MaximumPhases.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            Bounds.MaximumSteps.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            Bounds.MaximumExploredCombinations.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            Bounds.MaximumRetainedAlternatives.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            Bounds.MaximumElapsed.Ticks.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            ComparisonObjective?.Fingerprint ?? "NO_COMPARISON");
        return CompanionDevelopmentPlanningText.Fingerprint(canonical);
    }
}

public enum CompanionDevelopmentPlanningStatus
{
    Complete = 0,
    InvalidRequest = 1,
    CandidateNotFound = 2,
    ProfileLimitExceeded = 3,
    SaveUnavailable = 4,
    UnsupportedObjective = 5,
    UnsupportedSourceVersion = 6,
    StaleRegistry = 7,
    ChangedRevision = 8,
    SourceFailure = 9,
    EvidenceIncomplete = 10,
    Blocked = 11,
    StaleEvidence = 12,
    UnsupportedPlan = 13,
    Conflict = 14,
    Bounded = 15,
    Cancelled = 16
}

public enum CompanionDevelopmentPlanningDiagnosticSeverity
{
    Information = 0,
    Warning = 1,
    Error = 2
}

public sealed class CompanionDevelopmentPlanningDiagnostic
{
    public CompanionDevelopmentPlanningDiagnostic(
        string identity,
        CompanionDevelopmentPlanningDiagnosticSeverity severity)
    {
        Identity = CompanionDevelopmentPlanningText.Stable(
            identity,
            nameof(identity));
        if (!Enum.IsDefined(severity))
        {
            throw new ArgumentOutOfRangeException(
                nameof(severity),
                severity,
                "Unknown development-planning diagnostic severity.");
        }

        Severity = severity;
    }

    public string Identity { get; }

    public CompanionDevelopmentPlanningDiagnosticSeverity Severity { get; }

    internal string StableKey => $"{Identity}|{(int)Severity}";
}

public sealed class CompanionDevelopmentPlanningWorkCounts
{
    public CompanionDevelopmentPlanningWorkCounts(
        int snapshotReads,
        int snapshotReuses,
        int objectiveResolutions,
        int registryResolutions,
        int baselineConstructions,
        int gapEvaluations,
        int opportunityEvaluations,
        int searches,
        int selections)
    {
        SnapshotReads = NonNegative(snapshotReads, nameof(snapshotReads));
        SnapshotReuses = NonNegative(snapshotReuses, nameof(snapshotReuses));
        if (SnapshotReads + SnapshotReuses > 1)
        {
            throw new ArgumentException(
                "A development-planning execution can read or reuse at most one snapshot.");
        }

        ObjectiveResolutions = NonNegative(
            objectiveResolutions,
            nameof(objectiveResolutions));
        RegistryResolutions = NonNegative(
            registryResolutions,
            nameof(registryResolutions));
        BaselineConstructions = NonNegative(
            baselineConstructions,
            nameof(baselineConstructions));
        GapEvaluations = NonNegative(gapEvaluations, nameof(gapEvaluations));
        OpportunityEvaluations = NonNegative(
            opportunityEvaluations,
            nameof(opportunityEvaluations));
        Searches = NonNegative(searches, nameof(searches));
        Selections = NonNegative(selections, nameof(selections));
    }

    public int SnapshotReads { get; }

    public int SnapshotReuses { get; }

    public int ObjectiveResolutions { get; }

    public int RegistryResolutions { get; }

    public int BaselineConstructions { get; }

    public int GapEvaluations { get; }

    public int OpportunityEvaluations { get; }

    public int Searches { get; }

    public int Selections { get; }

    public static CompanionDevelopmentPlanningWorkCounts Empty { get; } = new(
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0);

    private static int NonNegative(int value, string parameterName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                "A development-planning work count cannot be negative.");
        }

        return value;
    }
}

public sealed class CompanionDevelopmentPlanningResult
{
    private CompanionDevelopmentPlanningResult(
        CompanionDevelopmentPlanningRequest request,
        CompanionDevelopmentPlanningStatus status,
        CompanionDevelopmentSnapshotReadStatus? snapshotReadStatus,
        CompanionDevelopmentPlan? plan,
        string? failureIdentity,
        CompanionDevelopmentPlanningWorkCounts workCounts,
        IEnumerable<CompanionDevelopmentPlanningDiagnostic> diagnostics)
    {
        Request = request ?? throw new ArgumentNullException(nameof(request));
        if (!Enum.IsDefined(status)
            || snapshotReadStatus.HasValue
                && !Enum.IsDefined(snapshotReadStatus.Value))
        {
            throw new ArgumentOutOfRangeException(
                nameof(status),
                status,
                "Unknown development-planning result state.");
        }

        var complete = plan is not null;
        if (complete != (failureIdentity is null)
            || complete && snapshotReadStatus is null)
        {
            throw new ArgumentException(
                "Development-planning result state and payload are incoherent.");
        }

        Status = status;
        SnapshotReadStatus = snapshotReadStatus;
        Plan = plan;
        FailureIdentity = failureIdentity is null
            ? null
            : CompanionDevelopmentPlanningText.Stable(
                failureIdentity,
                nameof(failureIdentity));
        WorkCounts = workCounts
            ?? throw new ArgumentNullException(nameof(workCounts));
        ArgumentNullException.ThrowIfNull(diagnostics);
        var copiedDiagnostics = diagnostics.ToImmutableArray();
        if (copiedDiagnostics.Any(item => item is null)
            || copiedDiagnostics.GroupBy(
                    item => item.Identity,
                    StringComparer.Ordinal)
                .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Development-planning diagnostics must be non-null and unique.",
                nameof(diagnostics));
        }

        Diagnostics =
        [
            .. copiedDiagnostics.OrderBy(
                item => item.StableKey,
                StringComparer.Ordinal)
        ];
        Fingerprint = CreateFingerprint();
    }

    public CompanionDevelopmentPlanningRequest Request { get; }

    public CompanionDevelopmentPlanningStatus Status { get; }

    public CompanionDevelopmentSnapshotReadStatus? SnapshotReadStatus { get; }

    public CompanionDevelopmentPlan? Plan { get; }

    public string? FailureIdentity { get; }

    public CompanionDevelopmentPlanningWorkCounts WorkCounts { get; }

    public ImmutableArray<CompanionDevelopmentPlanningDiagnostic> Diagnostics
    {
        get;
    }

    public string Fingerprint { get; }

    internal static CompanionDevelopmentPlanningResult Completed(
        CompanionDevelopmentPlanningRequest request,
        CompanionDevelopmentSnapshotReadStatus snapshotReadStatus,
        CompanionDevelopmentPlan plan,
        CompanionDevelopmentPlanningWorkCounts workCounts,
        IEnumerable<CompanionDevelopmentPlanningDiagnostic> diagnostics) => new(
        request,
        StatusFor(plan.Outcome),
        snapshotReadStatus,
        plan,
        failureIdentity: null,
        workCounts,
        diagnostics);

    internal static CompanionDevelopmentPlanningResult Failed(
        CompanionDevelopmentPlanningRequest request,
        CompanionDevelopmentPlanningStatus status,
        CompanionDevelopmentSnapshotReadStatus? snapshotReadStatus,
        string failureIdentity,
        CompanionDevelopmentPlanningWorkCounts workCounts,
        IEnumerable<CompanionDevelopmentPlanningDiagnostic>? diagnostics = null)
        => new(
            request,
            status,
            snapshotReadStatus,
            plan: null,
            failureIdentity,
            workCounts,
            diagnostics ?? []);

    private static CompanionDevelopmentPlanningStatus StatusFor(
        CompanionDevelopmentPlanOutcome outcome) => outcome switch
        {
            CompanionDevelopmentPlanOutcome.AlreadySatisfied
                or CompanionDevelopmentPlanOutcome.GapReported
                or CompanionDevelopmentPlanOutcome.PlanAvailable =>
                    CompanionDevelopmentPlanningStatus.Complete,
            CompanionDevelopmentPlanOutcome.ManualConfirmationRequired
                or CompanionDevelopmentPlanOutcome.EvidenceIncomplete =>
                    CompanionDevelopmentPlanningStatus.EvidenceIncomplete,
            CompanionDevelopmentPlanOutcome.Blocked =>
                CompanionDevelopmentPlanningStatus.Blocked,
            CompanionDevelopmentPlanOutcome.Stale =>
                CompanionDevelopmentPlanningStatus.StaleEvidence,
            CompanionDevelopmentPlanOutcome.Unsupported =>
                CompanionDevelopmentPlanningStatus.UnsupportedPlan,
            CompanionDevelopmentPlanOutcome.Conflict =>
                CompanionDevelopmentPlanningStatus.Conflict,
            CompanionDevelopmentPlanOutcome.Bounded =>
                CompanionDevelopmentPlanningStatus.Bounded,
            CompanionDevelopmentPlanOutcome.Cancelled =>
                CompanionDevelopmentPlanningStatus.Cancelled,
            _ => throw new ArgumentOutOfRangeException(
                nameof(outcome),
                outcome,
                "Unknown development-plan outcome.")
        };

    private string CreateFingerprint()
    {
        var canonical = new StringBuilder()
            .Append("COMPANION_DEVELOPMENT_PLANNING_RESULT|1\n")
            .Append(Request.Fingerprint)
            .Append('\n')
            .Append((int)Status)
            .Append('|')
            .Append(SnapshotReadStatus.HasValue
                ? ((int)SnapshotReadStatus.Value).ToString(
                    System.Globalization.CultureInfo.InvariantCulture)
                : "NO_SNAPSHOT_STATUS")
            .Append('|')
            .Append(Plan?.Fingerprint ?? "NO_PLAN")
            .Append('|')
            .Append(FailureIdentity ?? "NO_FAILURE")
            .Append('\n');
        foreach (var diagnostic in Diagnostics)
        {
            canonical
                .Append("DIAGNOSTIC|")
                .Append(diagnostic.StableKey)
                .Append('\n');
        }

        return CompanionDevelopmentPlanningText.Fingerprint(
            canonical.ToString());
    }
}

internal static class CompanionDevelopmentPlanningText
{
    public static string Stable(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "A development-planning identity cannot be blank.",
                parameterName);
        }

        var normalized = value.Trim();
        if (normalized.Length > 160
            || normalized.IndexOfAny(['|', '/', '\\', '\r', '\n']) >= 0)
        {
            throw new ArgumentException(
                "A development-planning identity cannot contain delimiters, paths, or line breaks.",
                parameterName);
        }

        return normalized;
    }

    public static string Fingerprint(string canonical) => Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
}
