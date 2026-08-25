using TaiWu.Domain.CompanionDevelopment;

namespace TaiWu.Application.CompanionDevelopment;

public interface IPlanCompanionDevelopment
{
    Task<CompanionDevelopmentPlanningResult> ExecuteAsync(
        CompanionDevelopmentPlanningRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class PlanCompanionDevelopment : IPlanCompanionDevelopment
{
    private readonly IReadCompanionDevelopmentSnapshot _snapshotReader;
    private readonly BuildCompanionDevelopmentBaseline _baselineBuilder;
    private readonly TimeProvider _timeProvider;

    public PlanCompanionDevelopment(
        IReadCompanionDevelopmentSnapshot snapshotReader)
        : this(
            snapshotReader,
            new BuildCompanionDevelopmentBaseline(),
            TimeProvider.System)
    {
    }

    public PlanCompanionDevelopment(
        IReadCompanionDevelopmentSnapshot snapshotReader,
        BuildCompanionDevelopmentBaseline baselineBuilder,
        TimeProvider timeProvider)
    {
        _snapshotReader = snapshotReader
            ?? throw new ArgumentNullException(nameof(snapshotReader));
        _baselineBuilder = baselineBuilder
            ?? throw new ArgumentNullException(nameof(baselineBuilder));
        _timeProvider = timeProvider
            ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<CompanionDevelopmentPlanningResult> ExecuteAsync(
        CompanionDevelopmentPlanningRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var invalid = ValidateRequestBoundary(request);
        if (invalid is not null)
        {
            return invalid;
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Cancelled(request, CompanionDevelopmentPlanningWorkCounts.Empty);
        }

        try
        {
            var read = await _snapshotReader.ExecuteAsync(
                    new CompanionDevelopmentSnapshotRequest(
                        request.SelectedCharacter),
                    cancellationToken)
                .ConfigureAwait(false);
            return ExecuteCore(
                request,
                read,
                snapshotReads: 1,
                snapshotReuses: 0,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return Cancelled(
                request,
                Counts(snapshotReads: 1, snapshotReuses: 0));
        }
    }

    public CompanionDevelopmentPlanningResult ExecuteFromSnapshot(
        CompanionDevelopmentPlanningRequest request,
        CompanionDevelopmentSnapshotReadResult reusedSnapshot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(reusedSnapshot);
        var invalid = ValidateRequestBoundary(request);
        if (invalid is not null)
        {
            return invalid;
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Cancelled(request, CompanionDevelopmentPlanningWorkCounts.Empty);
        }

        return ExecuteCore(
            request,
            reusedSnapshot,
            snapshotReads: 0,
            snapshotReuses: 1,
            cancellationToken);
    }

    private CompanionDevelopmentPlanningResult ExecuteCore(
        CompanionDevelopmentPlanningRequest request,
        CompanionDevelopmentSnapshotReadResult read,
        int snapshotReads,
        int snapshotReuses,
        CancellationToken cancellationToken)
    {
        if (read.Snapshot is null)
        {
            return SnapshotFailure(
                request,
                read,
                Counts(snapshotReads, snapshotReuses));
        }

        var snapshot = read.Snapshot;
        if (snapshot.SelectedCharacter != request.SelectedCharacter)
        {
            return CompanionDevelopmentPlanningResult.Failed(
                request,
                CompanionDevelopmentPlanningStatus.InvalidRequest,
                read.Status,
                "SELECTED_CHARACTER_SNAPSHOT_MISMATCH",
                Counts(snapshotReads, snapshotReuses));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Cancelled(
                request,
                Counts(snapshotReads, snapshotReuses));
        }

        var objectiveCount = 1;
        var objective = ResolveObjective(request.Objective);
        if (objective is null)
        {
            return CompanionDevelopmentPlanningResult.Failed(
                request,
                CompanionDevelopmentPlanningStatus.UnsupportedObjective,
                read.Status,
                "DEVELOPMENT_OBJECTIVE_UNSUPPORTED",
                Counts(
                    snapshotReads,
                    snapshotReuses,
                    objectiveResolutions: objectiveCount));
        }

        if (!objective.Supports(snapshot.SourceVersions))
        {
            return CompanionDevelopmentPlanningResult.Failed(
                request,
                CompanionDevelopmentPlanningStatus.UnsupportedSourceVersion,
                read.Status,
                "DEVELOPMENT_OBJECTIVE_SOURCE_VERSION_UNSUPPORTED",
                Counts(
                    snapshotReads,
                    snapshotReuses,
                    objectiveResolutions: objectiveCount));
        }

        CompanionDevelopmentObjectiveComparison? comparison = null;
        if (request.ComparisonObjective is not null)
        {
            objectiveCount++;
            var comparisonObjective = ResolveObjective(
                request.ComparisonObjective);
            if (comparisonObjective is null)
            {
                return CompanionDevelopmentPlanningResult.Failed(
                    request,
                    CompanionDevelopmentPlanningStatus.UnsupportedObjective,
                    read.Status,
                    "COMPARISON_DEVELOPMENT_OBJECTIVE_UNSUPPORTED",
                    Counts(
                        snapshotReads,
                        snapshotReuses,
                        objectiveResolutions: objectiveCount));
            }

            if (!comparisonObjective.Supports(snapshot.SourceVersions))
            {
                return CompanionDevelopmentPlanningResult.Failed(
                    request,
                    CompanionDevelopmentPlanningStatus.UnsupportedSourceVersion,
                    read.Status,
                    "COMPARISON_OBJECTIVE_SOURCE_VERSION_UNSUPPORTED",
                    Counts(
                        snapshotReads,
                        snapshotReuses,
                        objectiveResolutions: objectiveCount));
            }

            comparison = CompanionDevelopmentObjectiveComparer.Compare(
                objective,
                comparisonObjective);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Cancelled(
                request,
                Counts(
                    snapshotReads,
                    snapshotReuses,
                    objectiveResolutions: objectiveCount));
        }

        CompanionDevelopmentOpportunityRegistryResolution registryResolution;
        try
        {
            registryResolution = VerifiedCompanionDevelopmentOpportunityRegistry
                .Resolve(
                    request.RegistryIdentity,
                    request.RegistrySemanticVersion,
                    snapshot.SourceVersions,
                    cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return Cancelled(
                request,
                Counts(
                    snapshotReads,
                    snapshotReuses,
                    objectiveResolutions: objectiveCount));
        }

        if (registryResolution.Registry is null)
        {
            var status = registryResolution.State
                == CompanionDevelopmentOpportunityRegistryResolutionState
                    .RegistryVersionUnsupported
                    ? CompanionDevelopmentPlanningStatus.StaleRegistry
                    : CompanionDevelopmentPlanningStatus
                        .UnsupportedSourceVersion;
            return CompanionDevelopmentPlanningResult.Failed(
                request,
                status,
                read.Status,
                status == CompanionDevelopmentPlanningStatus.StaleRegistry
                    ? "DEVELOPMENT_OPPORTUNITY_REGISTRY_STALE"
                    : "DEVELOPMENT_OPPORTUNITY_SOURCE_VERSION_UNSUPPORTED",
                Counts(
                    snapshotReads,
                    snapshotReuses,
                    objectiveResolutions: objectiveCount,
                    registryResolutions: 1));
        }

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var baseline = _baselineBuilder.Execute(
                snapshot,
                objective,
                cancellationToken);
            var gaps = CompanionDevelopmentGapAnalyzer.Analyze(
                baseline,
                objective);
            var plan = CompanionDevelopmentPlanner.Plan(
                baseline,
                gaps,
                registryResolution.Registry,
                opportunityEvaluations: [],
                request.Bounds,
                comparison,
                _timeProvider,
                cancellationToken);
            var counts = Counts(
                snapshotReads,
                snapshotReuses,
                objectiveResolutions: objectiveCount,
                registryResolutions: 1,
                baselineConstructions: 1,
                gapEvaluations: gaps.Gaps.Length,
                opportunityEvaluations:
                    plan.Coverage.EvaluatedOpportunityCount,
                searches: plan.OpportunityEnumeration is null ? 0 : 1,
                selections: plan.Phases.Length + plan.Alternatives.Length);
            var diagnostics = SafeDiagnostics(read, plan);
            return CompanionDevelopmentPlanningResult.Completed(
                request,
                read.Status,
                plan,
                counts,
                diagnostics);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return Cancelled(
                request,
                Counts(
                    snapshotReads,
                    snapshotReuses,
                    objectiveResolutions: objectiveCount,
                    registryResolutions: 1));
        }
    }

    private static CompanionDevelopmentObjective? ResolveObjective(
        CompanionDevelopmentObjectiveSelection selection)
    {
        if (!string.Equals(
                selection.Identity.Value,
                VerifiedCompanionDevelopmentObjectives
                    .MartialBaseAptitudeTargetIdentity,
                StringComparison.Ordinal)
            || !string.Equals(
                selection.SemanticVersion,
                VerifiedCompanionDevelopmentObjectives.SemanticVersion,
                StringComparison.Ordinal)
            || selection.Discipline.Domain
                != TaiWu.Domain.CompanionCandidates.CandidateDisciplineDomain
                    .Martial
            || selection.Discipline.Type is < 0 or > 13)
        {
            return null;
        }

        return VerifiedCompanionDevelopmentObjectives
            .CreateMartialBaseAptitudeTarget(
                selection.Discipline,
                selection.MinimumValue);
    }

    private static CompanionDevelopmentPlanningResult? ValidateRequestBoundary(
        CompanionDevelopmentPlanningRequest request)
    {
        if (!string.Equals(
                request.CandidateSourceRuleIdentity,
                CompanionDevelopmentSnapshot.CandidateSourceRuleIdentity,
                StringComparison.Ordinal)
            || !string.Equals(
                request.CandidateSourceRuleVersion,
                CompanionDevelopmentSnapshot.CandidateSourceRuleVersion,
                StringComparison.Ordinal))
        {
            return CompanionDevelopmentPlanningResult.Failed(
                request,
                CompanionDevelopmentPlanningStatus.InvalidRequest,
                snapshotReadStatus: null,
                "CANDIDATE_SOURCE_RULE_UNSUPPORTED",
                CompanionDevelopmentPlanningWorkCounts.Empty);
        }

        return null;
    }

    private static CompanionDevelopmentPlanningResult SnapshotFailure(
        CompanionDevelopmentPlanningRequest request,
        CompanionDevelopmentSnapshotReadResult read,
        CompanionDevelopmentPlanningWorkCounts counts)
    {
        var status = read.Status switch
        {
            CompanionDevelopmentSnapshotReadStatus.CandidateNotFound =>
                CompanionDevelopmentPlanningStatus.CandidateNotFound,
            CompanionDevelopmentSnapshotReadStatus.ProfileLimitExceeded =>
                CompanionDevelopmentPlanningStatus.ProfileLimitExceeded,
            CompanionDevelopmentSnapshotReadStatus.SaveUnavailable =>
                CompanionDevelopmentPlanningStatus.SaveUnavailable,
            CompanionDevelopmentSnapshotReadStatus.UnsupportedVersion =>
                CompanionDevelopmentPlanningStatus.UnsupportedSourceVersion,
            CompanionDevelopmentSnapshotReadStatus.ChangedRevision =>
                CompanionDevelopmentPlanningStatus.ChangedRevision,
            _ => CompanionDevelopmentPlanningStatus.SourceFailure
        };
        return CompanionDevelopmentPlanningResult.Failed(
            request,
            status,
            read.Status,
            read.FailureIdentity ?? "DEVELOPMENT_SNAPSHOT_UNAVAILABLE",
            counts);
    }

    private static CompanionDevelopmentPlanningResult Cancelled(
        CompanionDevelopmentPlanningRequest request,
        CompanionDevelopmentPlanningWorkCounts counts) =>
        CompanionDevelopmentPlanningResult.Failed(
            request,
            CompanionDevelopmentPlanningStatus.Cancelled,
            snapshotReadStatus: null,
            "DEVELOPMENT_PLANNING_CANCELLED",
            counts);

    private static IEnumerable<CompanionDevelopmentPlanningDiagnostic>
        SafeDiagnostics(
            CompanionDevelopmentSnapshotReadResult read,
            CompanionDevelopmentPlan plan)
    {
        try
        {
            var diagnostics = new List<CompanionDevelopmentPlanningDiagnostic>();
            if (read.Status == CompanionDevelopmentSnapshotReadStatus.Partial)
            {
                diagnostics.Add(new CompanionDevelopmentPlanningDiagnostic(
                    "DEVELOPMENT_SNAPSHOT_PARTIAL",
                    CompanionDevelopmentPlanningDiagnosticSeverity.Warning));
            }

            if (plan.Registry.Opportunities.IsEmpty)
            {
                diagnostics.Add(new CompanionDevelopmentPlanningDiagnostic(
                    "DEVELOPMENT_OPPORTUNITY_REGISTRY_EMPTY",
                    CompanionDevelopmentPlanningDiagnosticSeverity.Information));
            }

            if (plan.Outcome == CompanionDevelopmentPlanOutcome.GapReported)
            {
                diagnostics.Add(new CompanionDevelopmentPlanningDiagnostic(
                    "DEVELOPMENT_GAP_DOES_NOT_PROVE_REACHABILITY",
                    CompanionDevelopmentPlanningDiagnosticSeverity.Warning));
            }

            return diagnostics;
        }
        catch
        {
            return
            [
                new CompanionDevelopmentPlanningDiagnostic(
                    "DEVELOPMENT_DIAGNOSTIC_COLLECTION_FAILED",
                    CompanionDevelopmentPlanningDiagnosticSeverity.Warning)
            ];
        }
    }

    private static CompanionDevelopmentPlanningWorkCounts Counts(
        int snapshotReads,
        int snapshotReuses,
        int objectiveResolutions = 0,
        int registryResolutions = 0,
        int baselineConstructions = 0,
        int gapEvaluations = 0,
        int opportunityEvaluations = 0,
        int searches = 0,
        int selections = 0) => new(
        snapshotReads,
        snapshotReuses,
        objectiveResolutions,
        registryResolutions,
        baselineConstructions,
        gapEvaluations,
        opportunityEvaluations,
        searches,
        selections);
}
