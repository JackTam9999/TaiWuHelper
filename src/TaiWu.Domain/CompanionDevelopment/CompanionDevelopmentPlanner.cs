namespace TaiWu.Domain.CompanionDevelopment;

public static class CompanionDevelopmentPlanner
{
    public static CompanionDevelopmentPlan Plan(
        CompanionDevelopmentBaseline baseline,
        CompanionDevelopmentGapAnalysis gapAnalysis,
        CompanionDevelopmentOpportunityRegistry registry,
        IEnumerable<CompanionDevelopmentOpportunityEvaluation> opportunityEvaluations,
        CompanionDevelopmentPlanBounds bounds,
        CompanionDevelopmentObjectiveComparison? objectiveComparison = null,
        TimeProvider? timeProvider = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(gapAnalysis);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(opportunityEvaluations);
        ArgumentNullException.ThrowIfNull(bounds);
        ValidateCoherence(
            baseline,
            gapAnalysis,
            registry,
            objectiveComparison);
        var evaluations = opportunityEvaluations
            .OrderBy(
                item => item.Opportunity.StableKey,
                StringComparer.Ordinal)
            .ToArray();
        ValidateEvaluations(evaluations, registry);
        var clock = timeProvider ?? TimeProvider.System;
        var start = clock.GetTimestamp();

        if (cancellationToken.IsCancellationRequested)
        {
            return Result(
                baseline,
                gapAnalysis,
                registry,
                opportunityEnumeration: null,
                objectiveComparison,
                CompanionDevelopmentPlanOutcome.Cancelled,
                bounds,
                examinedCount: 0,
                evaluatedCount: 0,
                CompanionDevelopmentPlanTerminator.Cancelled,
                reachedBounds: [],
                clock.GetElapsedTime(start),
                new CompanionDevelopmentLimitation(
                    "DEVELOPMENT_PLANNING_CANCELLED",
                    CompanionDevelopmentLimitationKind.PlanCancelled));
        }

        if (objectiveComparison?.Outcome
            == CompanionDevelopmentObjectiveComparisonOutcome.Conflict)
        {
            return Result(
                baseline,
                gapAnalysis,
                registry,
                opportunityEnumeration: null,
                objectiveComparison,
                CompanionDevelopmentPlanOutcome.Conflict,
                bounds,
                examinedCount: 0,
                evaluatedCount: 0,
                CompanionDevelopmentPlanTerminator.Completed,
                reachedBounds: [],
                clock.GetElapsedTime(start),
                objectiveComparison.Conflicts
                    .SelectMany(item => item.Limitations)
                    .First());
        }

        var decisiveGap = SelectDecisiveGap(gapAnalysis.Gaps);
        var directOutcome = decisiveGap.State switch
        {
            CompanionCapabilityGapState.CurrentConflicting =>
                CompanionDevelopmentPlanOutcome.Conflict,
            CompanionCapabilityGapState.CurrentStale =>
                CompanionDevelopmentPlanOutcome.Stale,
            CompanionCapabilityGapState.CurrentUnavailable =>
                CompanionDevelopmentPlanOutcome.EvidenceIncomplete,
            CompanionCapabilityGapState.UnsupportedTarget
                or CompanionCapabilityGapState.NonComparable =>
                CompanionDevelopmentPlanOutcome.Unsupported,
            _ => (CompanionDevelopmentPlanOutcome?)null
        };
        if (directOutcome.HasValue)
        {
            return Result(
                baseline,
                gapAnalysis,
                registry,
                opportunityEnumeration: null,
                objectiveComparison,
                directOutcome.Value,
                bounds,
                examinedCount: 0,
                evaluatedCount: 0,
                CompanionDevelopmentPlanTerminator.Completed,
                reachedBounds: [],
                clock.GetElapsedTime(start),
                GapLimitation(decisiveGap));
        }

        if (gapAnalysis.Gaps.All(item =>
                item.State == CompanionCapabilityGapState.Satisfied))
        {
            return Result(
                baseline,
                gapAnalysis,
                registry,
                opportunityEnumeration: null,
                objectiveComparison,
                CompanionDevelopmentPlanOutcome.AlreadySatisfied,
                bounds,
                examinedCount: 0,
                evaluatedCount: 0,
                CompanionDevelopmentPlanTerminator.Completed,
                reachedBounds: [],
                clock.GetElapsedTime(start));
        }

        if (Elapsed(clock, start, bounds))
        {
            return Bounded(
                baseline,
                gapAnalysis,
                registry,
                objectiveComparison,
                bounds,
                examinedCount: 0,
                evaluatedCount: 0,
                CompanionDevelopmentPlanBoundKind.Elapsed,
                clock.GetElapsedTime(start));
        }

        if (registry.Opportunities.Length
            > bounds.MaximumOpportunityEvaluations)
        {
            return Bounded(
                baseline,
                gapAnalysis,
                registry,
                objectiveComparison,
                bounds,
                examinedCount: 0,
                evaluatedCount: 0,
                CompanionDevelopmentPlanBoundKind.OpportunityEvaluations,
                clock.GetElapsedTime(start));
        }

        if (registry.Opportunities.IsEmpty)
        {
            var enumeration = Enumerate(
                registry,
                gapAnalysis.Objective,
                cancellationToken);
            if (enumeration is null)
            {
                return Cancelled(
                    baseline,
                    gapAnalysis,
                    registry,
                    objectiveComparison,
                    bounds,
                    examinedCount: 0,
                    evaluatedCount: 0,
                    clock.GetElapsedTime(start));
            }

            return Result(
                baseline,
                gapAnalysis,
                registry,
                enumeration,
                objectiveComparison,
                CompanionDevelopmentPlanOutcome.GapReported,
                bounds,
                enumeration.ExaminedCount,
                evaluatedCount: 0,
                CompanionDevelopmentPlanTerminator.Completed,
                reachedBounds: [],
                clock.GetElapsedTime(start),
                new CompanionDevelopmentLimitation(
                    "GAP_DOES_NOT_PROVE_REACHABILITY",
                    CompanionDevelopmentLimitationKind.OpportunityUnavailable));
        }

        var examined = 0;
        var evaluated = 0;
        foreach (var opportunity in registry.Opportunities)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return Result(
                    baseline,
                    gapAnalysis,
                    registry,
                    opportunityEnumeration: null,
                    objectiveComparison,
                    CompanionDevelopmentPlanOutcome.Cancelled,
                    bounds,
                    examined,
                    evaluated,
                    CompanionDevelopmentPlanTerminator.Cancelled,
                    reachedBounds: [],
                    clock.GetElapsedTime(start),
                    new CompanionDevelopmentLimitation(
                        "DEVELOPMENT_PLANNING_CANCELLED",
                        CompanionDevelopmentLimitationKind.PlanCancelled));
            }

            if (Elapsed(clock, start, bounds))
            {
                return Bounded(
                    baseline,
                    gapAnalysis,
                    registry,
                    objectiveComparison,
                    bounds,
                    examined,
                    evaluated,
                    CompanionDevelopmentPlanBoundKind.Elapsed,
                    clock.GetElapsedTime(start));
            }

            examined++;
            var evaluation = evaluations.SingleOrDefault(item => string.Equals(
                item.Opportunity.Fingerprint,
                opportunity.Fingerprint,
                StringComparison.Ordinal));
            if (evaluation is null)
            {
                return Result(
                    baseline,
                    gapAnalysis,
                    registry,
                    opportunityEnumeration: null,
                    objectiveComparison,
                    CompanionDevelopmentPlanOutcome.EvidenceIncomplete,
                    bounds,
                    examined,
                    evaluated,
                    CompanionDevelopmentPlanTerminator.Completed,
                    reachedBounds: [],
                    clock.GetElapsedTime(start),
                    new CompanionDevelopmentLimitation(
                        "OPPORTUNITY_REQUIREMENT_EVALUATION_MISSING",
                        CompanionDevelopmentLimitationKind.RequirementUnknown));
            }

            evaluated++;
            var gateOutcome = GateOutcome(evaluation);
            if (gateOutcome.HasValue)
            {
                return Result(
                    baseline,
                    gapAnalysis,
                    registry,
                    opportunityEnumeration: null,
                    objectiveComparison,
                    gateOutcome.Value,
                    bounds,
                    examined,
                    evaluated,
                    CompanionDevelopmentPlanTerminator.Completed,
                    reachedBounds: [],
                    clock.GetElapsedTime(start),
                    GateLimitation(evaluation, gateOutcome.Value));
            }
        }

        var candidates = Enumerate(
            registry,
            gapAnalysis.Objective,
            cancellationToken);
        if (candidates is null)
        {
            return Cancelled(
                baseline,
                gapAnalysis,
                registry,
                objectiveComparison,
                bounds,
                examined,
                evaluated,
                clock.GetElapsedTime(start));
        }

        if (candidates.State
            == CompanionDevelopmentOpportunityEnumerationState.BoundReached)
        {
            return Bounded(
                baseline,
                gapAnalysis,
                registry,
                objectiveComparison,
                bounds,
                examined,
                evaluated,
                CompanionDevelopmentPlanBoundKind.OpportunityEvaluations,
                clock.GetElapsedTime(start),
                candidates);
        }

        return Result(
            baseline,
            gapAnalysis,
            registry,
            candidates,
            objectiveComparison,
            CompanionDevelopmentPlanOutcome.Unsupported,
            bounds,
            examined,
            evaluated,
            CompanionDevelopmentPlanTerminator.Completed,
            reachedBounds: [],
            clock.GetElapsedTime(start),
            new CompanionDevelopmentLimitation(
                "ACTIONABLE_PLANNING_NOT_AUTHORIZED_BY_E10_000",
                CompanionDevelopmentLimitationKind.PlanUnavailable));
    }

    private static CompanionCapabilityGap SelectDecisiveGap(
        IEnumerable<CompanionCapabilityGap> gaps)
    {
        var ordered = gaps.OrderBy(
            item => item.Target.Capability.StableKey,
            StringComparer.Ordinal);
        foreach (var state in new[]
                 {
                     CompanionCapabilityGapState.CurrentConflicting,
                     CompanionCapabilityGapState.CurrentStale,
                     CompanionCapabilityGapState.CurrentUnavailable,
                     CompanionCapabilityGapState.UnsupportedTarget,
                     CompanionCapabilityGapState.NonComparable,
                     CompanionCapabilityGapState.PositiveGap,
                     CompanionCapabilityGapState.Satisfied
                 })
        {
            var match = ordered.FirstOrDefault(item => item.State == state);
            if (match is not null)
            {
                return match;
            }
        }

        throw new ArgumentException("A gap analysis must contain a decisive gap.");
    }

    private static CompanionDevelopmentPlanOutcome? GateOutcome(
        CompanionDevelopmentOpportunityEvaluation evaluation)
    {
        if (evaluation.Gates.Any(item =>
                item.State == CompanionOpportunityGateState.Unsupported))
        {
            return CompanionDevelopmentPlanOutcome.Unsupported;
        }

        if (evaluation.Gates.Any(item =>
                item.State == CompanionOpportunityGateState.Conflicting))
        {
            return CompanionDevelopmentPlanOutcome.Conflict;
        }

        if (evaluation.Gates.Any(item =>
                item.State == CompanionOpportunityGateState.Unknown
                && item.Requirement.Kind
                    != CompanionDevelopmentRequirementKind.ManualConfirmation))
        {
            return CompanionDevelopmentPlanOutcome.EvidenceIncomplete;
        }

        if (evaluation.Gates.Any(item =>
                item.State == CompanionOpportunityGateState.Unknown))
        {
            return CompanionDevelopmentPlanOutcome.ManualConfirmationRequired;
        }

        if (evaluation.Gates.Any(item => item.State
                is CompanionOpportunityGateState.Unsatisfied
                    or CompanionOpportunityGateState.FuturePrerequisite))
        {
            return CompanionDevelopmentPlanOutcome.Blocked;
        }

        return null;
    }

    private static CompanionDevelopmentLimitation GateLimitation(
        CompanionDevelopmentOpportunityEvaluation evaluation,
        CompanionDevelopmentPlanOutcome outcome)
    {
        var retained = evaluation.Gates
            .Select(item => item.Limitation)
            .FirstOrDefault(item => item is not null);
        if (retained is not null)
        {
            return retained;
        }

        return outcome switch
        {
            CompanionDevelopmentPlanOutcome.Blocked =>
                new CompanionDevelopmentLimitation(
                    "OPPORTUNITY_REQUIREMENT_UNSATISFIED",
                    CompanionDevelopmentLimitationKind.PlanBlocked),
            CompanionDevelopmentPlanOutcome.ManualConfirmationRequired =>
                new CompanionDevelopmentLimitation(
                    "OPPORTUNITY_MANUAL_CONFIRMATION_REQUIRED",
                    CompanionDevelopmentLimitationKind
                        .ManualConfirmationRequired),
            _ => evaluation.Opportunity.Limitation
        };
    }

    private static CompanionDevelopmentLimitation GapLimitation(
        CompanionCapabilityGap gap)
    {
        var expected = gap.State switch
        {
            CompanionCapabilityGapState.CurrentConflicting =>
                CompanionDevelopmentLimitationKind.CurrentEvidenceConflicting,
            CompanionCapabilityGapState.CurrentStale =>
                CompanionDevelopmentLimitationKind.CurrentEvidenceStale,
            CompanionCapabilityGapState.CurrentUnavailable =>
                CompanionDevelopmentLimitationKind.CurrentEvidenceUnavailable,
            _ => CompanionDevelopmentLimitationKind.NonComparableTarget
        };
        return gap.Limitations.FirstOrDefault(item => item.Kind == expected)
        ?? new CompanionDevelopmentLimitation(
            "DEVELOPMENT_GAP_UNAVAILABLE",
            expected);
    }

    private static CompanionDevelopmentPlan Cancelled(
        CompanionDevelopmentBaseline baseline,
        CompanionDevelopmentGapAnalysis gapAnalysis,
        CompanionDevelopmentOpportunityRegistry registry,
        CompanionDevelopmentObjectiveComparison? objectiveComparison,
        CompanionDevelopmentPlanBounds bounds,
        int examinedCount,
        int evaluatedCount,
        TimeSpan elapsed) => Result(
        baseline,
        gapAnalysis,
        registry,
        opportunityEnumeration: null,
        objectiveComparison,
        CompanionDevelopmentPlanOutcome.Cancelled,
        bounds,
        examinedCount,
        evaluatedCount,
        CompanionDevelopmentPlanTerminator.Cancelled,
        reachedBounds: [],
        elapsed,
        new CompanionDevelopmentLimitation(
            "DEVELOPMENT_PLANNING_CANCELLED",
            CompanionDevelopmentLimitationKind.PlanCancelled));

    private static CompanionDevelopmentPlan Bounded(
        CompanionDevelopmentBaseline baseline,
        CompanionDevelopmentGapAnalysis gapAnalysis,
        CompanionDevelopmentOpportunityRegistry registry,
        CompanionDevelopmentObjectiveComparison? objectiveComparison,
        CompanionDevelopmentPlanBounds bounds,
        int examinedCount,
        int evaluatedCount,
        CompanionDevelopmentPlanBoundKind reachedBound,
        TimeSpan elapsed,
        CompanionDevelopmentOpportunityEnumeration? enumeration = null) =>
        Result(
            baseline,
            gapAnalysis,
            registry,
            enumeration,
            objectiveComparison,
            CompanionDevelopmentPlanOutcome.Bounded,
            bounds,
            examinedCount,
            evaluatedCount,
            CompanionDevelopmentPlanTerminator.BoundReached,
            [reachedBound],
            elapsed,
            new CompanionDevelopmentLimitation(
                "DEVELOPMENT_PLANNING_BOUND_REACHED",
                CompanionDevelopmentLimitationKind.PlanBounded));

    private static CompanionDevelopmentPlan Result(
        CompanionDevelopmentBaseline baseline,
        CompanionDevelopmentGapAnalysis gapAnalysis,
        CompanionDevelopmentOpportunityRegistry registry,
        CompanionDevelopmentOpportunityEnumeration? opportunityEnumeration,
        CompanionDevelopmentObjectiveComparison? objectiveComparison,
        CompanionDevelopmentPlanOutcome outcome,
        CompanionDevelopmentPlanBounds bounds,
        int examinedCount,
        int evaluatedCount,
        CompanionDevelopmentPlanTerminator terminator,
        IEnumerable<CompanionDevelopmentPlanBoundKind> reachedBounds,
        TimeSpan elapsed,
        params CompanionDevelopmentLimitation[] additionalLimitations)
    {
        var limitations = CanonicalLimitations(
            gapAnalysis.Gaps.SelectMany(item => item.Limitations)
                .Concat(registry.Limitations)
                .Concat(additionalLimitations));
        var evidence = CanonicalEvidence(
            gapAnalysis.Objective.Evidence.Concat(registry.Evidence));
        var coverage = new CompanionDevelopmentPlanCoverage(
            bounds,
            registry.Opportunities.Length,
            examinedCount,
            evaluatedCount,
            phaseCount: 0,
            stepCount: 0,
            exploredCombinationCount: 0,
            retainedAlternativeCount: 0,
            terminator,
            reachedBounds,
            elapsed);
        return new CompanionDevelopmentPlan(
            baseline,
            gapAnalysis,
            registry,
            opportunityEnumeration,
            objectiveComparison,
            outcome,
            phases: [],
            alternatives: [],
            coverage,
            evidence,
            limitations);
    }

    private static IEnumerable<CompanionDevelopmentEvidenceReference>
        CanonicalEvidence(
            IEnumerable<CompanionDevelopmentEvidenceReference> evidence) =>
        evidence
            .GroupBy(item => item.Identity, StringComparer.Ordinal)
            .Select(group => SingleSemantic(group, item => item.StableKey));

    private static IEnumerable<CompanionDevelopmentLimitation>
        CanonicalLimitations(
            IEnumerable<CompanionDevelopmentLimitation> limitations) =>
        limitations
            .GroupBy(item => item.Identity, StringComparer.Ordinal)
            .Select(group => SingleSemantic(group, item => item.StableKey));

    private static T SingleSemantic<T>(
        IEnumerable<T> values,
        Func<T, string> stableKey)
        where T : class
    {
        var copied = values.ToArray();
        if (copied.Select(stableKey).Distinct(StringComparer.Ordinal).Count() != 1)
        {
            throw new ArgumentException(
                "A development-plan identity cannot carry conflicting semantics.");
        }

        return copied[0];
    }

    private static bool Elapsed(
        TimeProvider clock,
        long start,
        CompanionDevelopmentPlanBounds bounds) =>
        clock.GetElapsedTime(start) >= bounds.MaximumElapsed;

    private static CompanionDevelopmentOpportunityEnumeration? Enumerate(
        CompanionDevelopmentOpportunityRegistry registry,
        CompanionDevelopmentObjective objective,
        CancellationToken cancellationToken)
    {
        try
        {
            return registry.EnumerateCandidates(objective, cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private static void ValidateCoherence(
        CompanionDevelopmentBaseline baseline,
        CompanionDevelopmentGapAnalysis gapAnalysis,
        CompanionDevelopmentOpportunityRegistry registry,
        CompanionDevelopmentObjectiveComparison? objectiveComparison)
    {
        if (!string.Equals(
                baseline.Fingerprint,
                gapAnalysis.Baseline.Fingerprint,
                StringComparison.Ordinal)
            || baseline.SourceVersions != registry.ResolvedSourceVersions)
        {
            throw new ArgumentException(
                "Development planning requires one coherent baseline, gap, and registry revision.");
        }

        if (objectiveComparison is not null
            && !string.Equals(
                objectiveComparison.First.Fingerprint,
                gapAnalysis.Objective.Fingerprint,
                StringComparison.Ordinal)
            && !string.Equals(
                objectiveComparison.Second.Fingerprint,
                gapAnalysis.Objective.Fingerprint,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "An objective comparison must include the planned objective.",
                nameof(objectiveComparison));
        }
    }

    private static void ValidateEvaluations(
        IEnumerable<CompanionDevelopmentOpportunityEvaluation> evaluations,
        CompanionDevelopmentOpportunityRegistry registry)
    {
        var copied = evaluations.ToArray();
        if (copied.GroupBy(
                item => item.Opportunity.Identity.Value,
                StringComparer.Ordinal)
            .Any(group => group.Count() > 1)
            || copied.Any(item =>
                item.SourceVersions != registry.ResolvedSourceVersions
                || registry.Opportunities.All(opportunity => !string.Equals(
                    opportunity.Fingerprint,
                    item.Opportunity.Fingerprint,
                    StringComparison.Ordinal))))
        {
            throw new ArgumentException(
                "Opportunity evaluations must uniquely reference this registry and snapshot version.",
                nameof(evaluations));
        }
    }
}
