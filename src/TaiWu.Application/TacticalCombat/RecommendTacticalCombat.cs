using TaiWu.Application.CombatRecommendations;
using TaiWu.Application.CombatSnapshots;
using TaiWu.Application.LoadoutComparisons;
using TaiWu.Domain.CompleteLoadouts;
using TaiWu.Domain.TacticalCombat;

namespace TaiWu.Application.TacticalCombat;

public sealed class RecommendTacticalCombat(
    ICombatSnapshotReader reader,
    TimeProvider timeProvider,
    ITacticalCombatRecommendationFaultReporter faultReporter)
    : IRecommendTacticalCombat
{
    public async Task<TacticalCombatRecommendationResult> ExecuteAsync(
        TacticalCombatRecommendationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var work = new WorkTracker();
        var stage = PipelineStage.Source;
        CombatLoadoutRecommendation? legacy = null;
        Domain.LoadoutComparisons.LoadoutComparison? comparison = null;
        TacticalExecutionContextReadResult? contextRead = null;
        TacticalCombatRuleResolution? resolution = null;
        TacticalCandidateDiscoveryResult? discovery = null;
        TacticalLoadoutSearchResult? search = null;
        TacticalCombatScoringResult? scoring = null;
        TacticalCompiledCombatPlan? plan = null;
        CompleteLoadoutReference? completeReference = null;
        CompleteLoadoutSearchResult? completeSearch = null;
        CompleteLoadoutSelectionEvaluation? completeSelection = null;
        int? resolvedPlayerCharacterId = null;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            work.SnapshotReads++;
            var snapshot = await reader.ReadAsync(
                request.SearchRequest.ContextRequest.SnapshotRequest,
                cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            resolvedPlayerCharacterId = snapshot.Player.CharacterId;
            if ((request.PlayerCharacterId.HasValue
                    && snapshot.Player.CharacterId
                        != request.PlayerCharacterId.Value)
                || snapshot.Target.CharacterId != request.TargetCharacterId)
            {
                return Result(
                    TacticalCombatRecommendationStatus.SourceFailure,
                    "REQUESTED_CHARACTER_IDENTITY_MISMATCH");
            }

            if (request.CompleteLoadoutObjective is null)
            {
                stage = PipelineStage.Context;
                work.LegacyRecommendationBuilds++;
                legacy = RecommendCombatLoadout.Build(
                    snapshot,
                    request.Policy,
                    targetObservation: null,
                    cancellationToken);
                work.ComparisonBuilds++;
                comparison = CombatLoadoutComparisonBuilder.Build(legacy);
                cancellationToken.ThrowIfCancellationRequested();
            }

            stage = PipelineStage.Rule;
            work.RuleResolutions++;
            var contextRequest = request.CompleteLoadoutObjective is null
                ? request.SearchRequest.ContextRequest
                : BindToSnapshotVersionRegistry(
                    request.SearchRequest.ContextRequest);
            resolution = TacticalExecutionContextProjection.ResolveRules(
                snapshot,
                contextRequest,
                cancellationToken);

            if (request.CompleteLoadoutObjective is not null
                && resolution.IsResolved)
            {
                stage = PipelineStage.Reference;
                work.ReferenceResolutions++;
                completeReference = CompleteLoadoutReferenceCatalogue.Resolve(
                    resolution.GameDataVersion,
                    request.CompleteLoadoutObjective,
                    resolution);
            }

            stage = PipelineStage.Context;
            work.ContextProjections++;
            contextRead = TacticalExecutionContextProjection.Project(
                snapshot,
                contextRequest,
                resolution,
                cancellationToken);
            var context = contextRead.Context;

            if (legacy is null)
            {
                work.LegacyRecommendationBuilds++;
                legacy = RecommendCombatLoadout.Build(
                    snapshot,
                    request.Policy,
                    targetObservation: null,
                    cancellationToken);
                work.ComparisonBuilds++;
                comparison = CombatLoadoutComparisonBuilder.Build(legacy);
                cancellationToken.ThrowIfCancellationRequested();
            }

            if (!resolution.IsResolved)
            {
                return Result(
                    TacticalCombatRecommendationStatus.UnsupportedChain,
                    resolution.Status
                        == TacticalRuleSetResolutionStatus
                            .UnsupportedGameDataVersion
                        ? "UNSUPPORTED_GAME_DATA_VERSION"
                        : "UNSUPPORTED_GAME_DATA_RULE_CHAIN");
            }

            stage = PipelineStage.Discovery;
            work.CandidateDiscoveries++;
            discovery = TacticalCandidateDiscovery.Discover(
                snapshot.Player,
                context,
                resolution,
                request.SearchRequest.DiscoveryLimits,
                cancellationToken);

            if (completeReference is not null)
            {
                stage = PipelineStage.CompleteSearch;
                work.CompleteSearches++;
                completeSearch = CompleteLoadoutSearch.Search(
                    new CompleteLoadoutSearchRequest(
                        completeReference,
                        snapshot.Player,
                        context,
                        resolution,
                        discovery,
                        request.CompleteLoadoutBounds,
                        request.SearchRequest.DiscoveryLimits),
                    timeProvider,
                    cancellationToken);
                stage = PipelineStage.Selection;
                work.CompleteSelections++;
                completeSelection = CompleteLoadoutSelector.Select(
                    completeReference,
                    completeSearch,
                    snapshot.Player);
                if (completeSearch.SearchCompleteness.State
                    == CompleteLoadoutSearchCompletenessState.Cancelled)
                {
                    return Result(
                        TacticalCombatRecommendationStatus.Cancelled,
                        "COMPLETE_LOADOUT_SEARCH_CANCELLED");
                }

                if (completeSelection.Result.SelectionMode
                    == CompleteLoadoutSelectionMode
                        .NoFeasibleCompleteLoadout)
                {
                    return Result(
                        TacticalCombatRecommendationStatus
                            .NoFeasibleCompleteLoadout,
                        completeSelection.EarliestFailedInvariantCode
                            ?? "NO_FEASIBLE_COMPLETE_LOADOUT");
                }
            }

            var searchRequest = new TacticalLoadoutSearchRequest(
                snapshot.Player,
                context,
                resolution,
                discovery,
                request.SearchRequest.Bounds,
                request.SearchRequest.IrrelevanceProofs,
                request.SearchRequest.DominanceProofs);
            stage = PipelineStage.Search;
            work.Searches++;
            search = TacticalLoadoutSearch.Search(
                searchRequest,
                timeProvider,
                cancellationToken);

            var scoringRequest = new TacticalCombatScoringRequest(
                request.Policy,
                searchRequest,
                search,
                request.LayeringProofs,
                request.TriggerObservations,
                request.FinishProofs);
            stage = PipelineStage.Scoring;
            work.Scores++;
            scoring = TacticalCombatScorer.Score(
                scoringRequest,
                cancellationToken);

            var authoritativeSkills = completeSelection?.Result.SelectedLoadout
                ?.Skills.Select(item => (item.SkillId, item.Direction))
                .ToHashSet();
            var selected = scoring.RankedCandidates.FirstOrDefault(item =>
                !item.Candidate.SelectedCandidates.IsEmpty
                && (authoritativeSkills is null
                    || item.Candidate.SelectedCandidates.All(candidate =>
                        authoritativeSkills.Contains((
                            candidate.SkillId,
                            candidate.Direction)))));
            if (selected is not null)
            {
                stage = PipelineStage.Planning;
                work.PlanCompilations++;
                plan = TacticalCombatPlanCompiler.Compile(
                    new TacticalPlanCompilationRequest(
                        scoringRequest,
                        scoring,
                        selected.Candidate.StableKey),
                    cancellationToken);
                if (completeSelection?.Result.SelectedLoadout
                        is { } authoritative
                    && !PlanUsesOnlySelectedSkills(plan, authoritative))
                {
                    plan = null;
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (completeSearch is not null
                && !completeSearch.SearchCompleteness.IsExhaustive)
            {
                return Result(
                    TacticalCombatRecommendationStatus
                        .CompleteSearchTruncated,
                    completeSearch.SearchCompleteness.ReasonCode
                        ?? "COMPLETE_LOADOUT_SEARCH_BOUNDED");
            }

            if (completeSearch is null && !search.IsComplete)
            {
                return Result(
                    TacticalCombatRecommendationStatus.SearchTruncated,
                    "BOUNDED_SEARCH_TRUNCATED");
            }

            if (HasPartialEvidence(resolution))
            {
                return Result(
                    TacticalCombatRecommendationStatus.PartialEvidence,
                    "TACTICAL_EVIDENCE_PARTIAL");
            }

            return plan is null && completeSelection is null
                ? Result(
                    TacticalCombatRecommendationStatus.NoCandidate,
                    "NO_NONEMPTY_TACTICAL_LOADOUT")
                : Result(
                    TacticalCombatRecommendationStatus.Success,
                    "TACTICAL_PLAN_COMPILED");
        }
        catch (OperationCanceledException)
        {
            if (request.CompleteLoadoutObjective is null)
            {
                throw;
            }

            return Result(
                TacticalCombatRecommendationStatus.Cancelled,
                "TACTICAL_RECOMMENDATION_CANCELLED");
        }
        catch (CombatSnapshotSourceChangedException)
        {
            return Result(
                TacticalCombatRecommendationStatus.SourceChangedDuringRead,
                "SNAPSHOT_SOURCE_CHANGED_DURING_READ");
        }
        catch (Exception exception) when (IsSourceFailure(exception, stage))
        {
            return Result(
                TacticalCombatRecommendationStatus.SourceFailure,
                "SNAPSHOT_SOURCE_FAILURE");
        }
        catch (ArgumentException) when (stage == PipelineStage.Rule)
        {
            return Result(
                TacticalCombatRecommendationStatus.EvidenceFailure,
                "TACTICAL_EVIDENCE_REJECTED");
        }
        catch (Exception exception) when (stage == PipelineStage.Reference
            && exception is ArgumentException
                or KeyNotFoundException
                or NotSupportedException
                or InvalidOperationException)
        {
            return Result(
                TacticalCombatRecommendationStatus.InvalidReference,
                "COMPLETE_LOADOUT_REFERENCE_REJECTED");
        }
        catch (Exception exception) when (completeSelection is not null
            && (stage is PipelineStage.Search
                or PipelineStage.Scoring
                or PipelineStage.Planning)
            && exception is ArgumentException or InvalidOperationException)
        {
            return Result(
                AuthoritativeCompleteStatus(),
                AuthoritativeCompleteReason());
        }
        catch (InvalidOperationException) when (stage == PipelineStage.Rule)
        {
            return Result(
                TacticalCombatRecommendationStatus.RuleFailure,
                "TACTICAL_RULE_RESOLUTION_FAILED");
        }
        catch (Exception exception) when (
            IsStageFailure(exception, stage, PipelineStage.Context))
        {
            return Result(
                TacticalCombatRecommendationStatus.ContextFailure,
                "TACTICAL_CONTEXT_PROJECTION_FAILED");
        }
        catch (Exception exception) when (
            IsStageFailure(exception, stage, PipelineStage.Discovery))
        {
            return Result(
                exception is InvalidOperationException
                    ? TacticalCombatRecommendationStatus.RuleFailure
                    : TacticalCombatRecommendationStatus.ContextFailure,
                exception is InvalidOperationException
                    ? "TACTICAL_DISCOVERY_RULE_FAILURE"
                    : "TACTICAL_DISCOVERY_CONTEXT_FAILURE");
        }
        catch (Exception exception) when (
            IsStageFailure(exception, stage, PipelineStage.Search))
        {
            return Result(
                TacticalCombatRecommendationStatus.SearchFailure,
                "TACTICAL_SEARCH_FAILED");
        }
        catch (Exception exception) when (
            IsStageFailure(exception, stage, PipelineStage.CompleteSearch))
        {
            return Result(
                TacticalCombatRecommendationStatus.SearchFailure,
                "COMPLETE_LOADOUT_SEARCH_FAILED");
        }
        catch (Exception exception) when (
            IsStageFailure(exception, stage, PipelineStage.Selection))
        {
            return Result(
                TacticalCombatRecommendationStatus.ScoringFailure,
                "COMPLETE_LOADOUT_SELECTION_FAILED");
        }
        catch (Exception exception) when (
            IsStageFailure(exception, stage, PipelineStage.Scoring))
        {
            return Result(
                TacticalCombatRecommendationStatus.ScoringFailure,
                "TACTICAL_SCORING_FAILED");
        }
        catch (Exception exception) when (
            IsStageFailure(exception, stage, PipelineStage.Planning))
        {
            return Result(
                TacticalCombatRecommendationStatus.PlanningFailure,
                "TACTICAL_PLAN_COMPILATION_FAILED");
        }
        catch (Exception exception)
        {
            try
            {
                faultReporter.Report(
                    exception,
                    StageIdentity(stage));
            }
            catch
            {
                // Reporting must never make the safe client boundary fail.
            }

            return Result(
                TacticalCombatRecommendationStatus.UnexpectedFailure,
                "UNEXPECTED_TACTICAL_RECOMMENDATION_FAILURE");
        }

        TacticalCombatRecommendationResult Result(
            TacticalCombatRecommendationStatus status,
            string reasonIdentity)
        {
            var identity = contextRead is null || resolution is null
                ? null
                : new TacticalCombatRecommendationIdentity(
                    contextRead.Context.SourceRevisionFingerprint,
                    plan?.ObservationRevisionFingerprint
                        ?? contextRead.Context.ObservationRevisionFingerprint,
                    TacticalCombatRecommendationIdentity.TargetChain(
                        request,
                        resolution,
                        resolvedPlayerCharacterId!.Value),
                    resolution.RuleSetFingerprint,
                    completeSearch?.Fingerprint
                        ?? search?.SemanticFingerprint
                        ?? discovery?.SemanticFingerprint,
                    request.CompleteLoadoutBounds is null
                        ? TacticalCombatRecommendationIdentity.Bounds(
                            request.SearchRequest.Bounds)
                        : TacticalCombatRecommendationIdentity.Bounds(
                            request.CompleteLoadoutBounds),
                    TacticalCombatRecommendationIdentity.Policy(
                        request.Policy),
                    completeSelection?.Result.SelectedLoadout?.Fingerprint
                        ?? plan?.SelectedLoadoutFingerprint,
                    plan?.SemanticFingerprint,
                    completeReference?.Fingerprint,
                    completeSearch?.Fingerprint,
                    completeSelection?.Result.Fingerprint);
            return new TacticalCombatRecommendationResult(
                status,
                reasonIdentity,
                work.ToCounts(),
                legacy,
                comparison,
                contextRead,
                resolution,
                discovery,
                search,
                scoring,
                plan,
                identity,
                completeSearch,
                completeSelection);
        }

        TacticalCombatRecommendationStatus AuthoritativeCompleteStatus() =>
            !completeSearch!.SearchCompleteness.IsExhaustive
                ? TacticalCombatRecommendationStatus.CompleteSearchTruncated
                : HasPartialEvidence(resolution!)
                    ? TacticalCombatRecommendationStatus.PartialEvidence
                    : TacticalCombatRecommendationStatus.Success;

        string AuthoritativeCompleteReason() =>
            !completeSearch!.SearchCompleteness.IsExhaustive
                ? completeSearch.SearchCompleteness.ReasonCode
                    ?? "COMPLETE_LOADOUT_SEARCH_BOUNDED"
                : HasPartialEvidence(resolution!)
                    ? "TACTICAL_EVIDENCE_PARTIAL"
                    : "TACTICAL_PLAN_COMPILED";
    }

    private static bool HasPartialEvidence(
        TacticalCombatRuleResolution resolution) =>
        resolution.Transitions.Any(item => item.Applicability is
            TacticalRuleApplicability.Incomplete or
            TacticalRuleApplicability.Conflicting)
        || resolution.Roles.Any(item => item.Applicability is
            TacticalRuleApplicability.Incomplete or
            TacticalRuleApplicability.Conflicting);

    private static TacticalExecutionContextReadRequest
        BindToSnapshotVersionRegistry(
            TacticalExecutionContextReadRequest request) => new(
                request.SnapshotRequest,
                targetGoalCodes: [],
                request.Evidence,
                request.Proposal,
                request.CurrentObservation,
                request.CurrentObservationAtUtc,
                useSnapshotVersionRegistry: true);

    private static bool PlanUsesOnlySelectedSkills(
        TacticalCompiledCombatPlan plan,
        CompleteSelectedLoadout selectedLoadout)
    {
        var selected = selectedLoadout.Skills
            .Select(item => (item.SkillId, item.Direction))
            .ToHashSet();
        var selectedIds = selectedLoadout.Skills
            .Select(item => item.SkillId)
            .ToHashSet();
        return plan.SelectedLoadoutPlan.SelectedSkills
                .Concat(plan.SelectedLoadoutPlan.OptionalAlternatives)
                .All(item => selected.Contains((
                    item.Candidate.SkillId,
                    item.Candidate.Direction)))
            && plan.Plan.Roles.All(item => selectedIds.Contains(item.SkillId))
            && plan.Plan.Stages.SelectMany(item => item.Steps)
                .All(item => !item.SkillId.HasValue
                    || selectedIds.Contains(item.SkillId.Value))
            && plan.PreparationChecks.All(item =>
                !item.SkillId.HasValue
                || item.Kind == TacticalPreparationCheckKind.RemoveSkill
                || selectedIds.Contains(item.SkillId.Value));
    }

    private static bool IsSourceFailure(
        Exception exception,
        PipelineStage stage) =>
        stage == PipelineStage.Source
        && exception is CombatSnapshotTargetNotFoundException
            or IOException
            or UnauthorizedAccessException
            or InvalidDataException
            or ArgumentException;

    private static bool IsStageFailure(
        Exception exception,
        PipelineStage stage,
        PipelineStage expected) =>
        stage == expected
        && exception is ArgumentException or InvalidOperationException;

    private static string StageIdentity(PipelineStage stage) =>
        $"TACTICAL_RECOMMENDATION_{stage.ToString().ToUpperInvariant()}";

    private enum PipelineStage
    {
        Source,
        Rule,
        Context,
        Discovery,
        Reference,
        CompleteSearch,
        Selection,
        Search,
        Scoring,
        Planning
    }

    private sealed class WorkTracker
    {
        internal int SnapshotReads { get; set; }

        internal int LegacyRecommendationBuilds { get; set; }

        internal int ComparisonBuilds { get; set; }

        internal int RuleResolutions { get; set; }

        internal int ContextProjections { get; set; }

        internal int CandidateDiscoveries { get; set; }

        internal int Searches { get; set; }

        internal int Scores { get; set; }

        internal int PlanCompilations { get; set; }

        internal int ReferenceResolutions { get; set; }

        internal int CompleteSearches { get; set; }

        internal int CompleteSelections { get; set; }

        internal TacticalRecommendationWorkCounts ToCounts() => new(
            SnapshotReads,
            LegacyRecommendationBuilds,
            ComparisonBuilds,
            RuleResolutions,
            ContextProjections,
            CandidateDiscoveries,
            Searches,
            Scores,
            PlanCompilations,
            ReferenceResolutions,
            CompleteSearches,
            CompleteSelections);
    }
}
