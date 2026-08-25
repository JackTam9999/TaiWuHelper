using TaiWu.Application.CompanionDevelopment;
using TaiWu.Domain.CompanionCandidates;
using TaiWu.Domain.CompanionDevelopment;
using TaiWuAPI.Localization;

namespace TaiWuAPI.Contracts.CompanionDevelopment;

internal static class CompanionDevelopmentResponseMapper
{
    public static CompanionDevelopmentApiResponse Map(
        CompanionDevelopmentPlanningResult result,
        CompanionDevelopmentApiLanguage language)
    {
        ArgumentNullException.ThrowIfNull(result);
        var workCounts = Map(result.WorkCounts);
        if (result.Plan is null)
        {
            var failureIdentity = result.FailureIdentity
                ?? "COMPANION_DEVELOPMENT_PLANNING_FAILED";
            return new CompanionDevelopmentApiResponse(
                Map(result.Status),
                language,
                new CompanionDevelopmentApiFailureResponse(
                    failureIdentity,
                    CompanionDevelopmentApiText.Failure(
                        language,
                        failureIdentity)),
                result.Fingerprint,
                Baseline: null,
                Objective: null,
                Gaps: [],
                Readiness: null,
                Opportunities: [],
                Phases: [],
                Alternatives: [],
                Conflicts: [],
                Evidence: [],
                Limitations: [],
                Bounds: Map(result.Request.Bounds),
                Coverage: null,
                workCounts,
                Diagnostics: MapDiagnostics(result.Diagnostics, language),
                Fingerprints: null);
        }

        var plan = result.Plan;
        var outcome = Map(plan.Outcome);
        var outcomeMessage = CompanionDevelopmentApiText.Outcome(
            language,
            outcome);
        return new CompanionDevelopmentApiResponse(
            Map(result.Status),
            language,
            Failure: null,
            result.Fingerprint,
            Map(plan.Baseline, result.SnapshotReadStatus!.Value),
            Map(plan.Objective, language),
            [.. plan.GapAnalysis.Gaps.Select(item => Map(item, language))],
            new CompanionDevelopmentApiReadinessResponse(
                outcome,
                plan.Outcome == CompanionDevelopmentPlanOutcome.PlanAvailable
                    && !plan.Phases.IsEmpty,
                outcome.ToString(),
                outcomeMessage),
            [.. plan.Registry.Opportunities.Select(item => Map(item, language))],
            [.. plan.Phases.Select(item => Map(item, language))],
            [.. plan.Alternatives.Select(item => Map(item, language))],
            MapConflicts(plan.ObjectiveComparison),
            [.. plan.Evidence.Select(Map)],
            [.. plan.Limitations.Select(item => Map(item, language))],
            Map(plan.Coverage.Bounds),
            Map(plan.Coverage),
            workCounts,
            MapDiagnostics(result.Diagnostics, language),
            new CompanionDevelopmentApiFingerprintsResponse(
                result.Fingerprint,
                plan.Fingerprint,
                plan.Baseline.Fingerprint,
                plan.Objective.Fingerprint,
                plan.GapAnalysis.Fingerprint,
                plan.Registry.Fingerprint,
                plan.Coverage.Fingerprint,
                plan.ObjectiveComparison?.Fingerprint));
    }

    private static CompanionDevelopmentApiBaselineResponse Map(
        CompanionDevelopmentBaseline baseline,
        CompanionDevelopmentSnapshotReadStatus snapshotStatus) => new(
        $"companion:{baseline.SelectedCharacter.CharacterId}",
        baseline.SelectedCharacter.CharacterId,
        Map(baseline.CandidateState),
        Map(snapshotStatus),
        baseline.SourceVersions.GameDataVersion,
        baseline.SourceVersions.ProfileMappingVersion,
        baseline.SourceVersions.DisciplineCatalogVersion,
        baseline.SourceVersions.FingerprintSchemaVersion,
        baseline.SelectedSnapshotFingerprint,
        baseline.Fingerprint);

    private static CompanionDevelopmentApiObjectiveResponse Map(
        CompanionDevelopmentObjective objective,
        CompanionDevelopmentApiLanguage language) => new(
        $"objective:{objective.Identity.Value}",
        objective.Identity.Value,
        objective.SemanticVersion,
        [.. objective.Targets.Select(Map)],
        [.. objective.HardPrerequisites.Select(item => Map(item, language))],
        [.. objective.Preferences.Select(Map)],
        objective.Fingerprint);

    private static CompanionDevelopmentApiTargetResponse Map(
        CompanionCapabilityTarget target) => new(
        Map(target.Capability),
        Map(target.Kind),
        target.ExactValue,
        target.MinimumValue,
        target.MaximumValue,
        target.CategoricalValue);

    private static CompanionDevelopmentApiRequirementResponse Map(
        CompanionDevelopmentHardPrerequisite requirement,
        CompanionDevelopmentApiLanguage language) => new(
        requirement.Identity,
        Map(requirement.Kind),
        requirement.Capability is null ? null : Map(requirement.Capability),
        requirement.LimitationIdentity,
        CompanionDevelopmentApiText.IdentityMessage(
            language,
            requirement.Identity));

    private static CompanionDevelopmentApiRequirementResponse Map(
        CompanionDevelopmentRequirementRule requirement,
        CompanionDevelopmentApiLanguage language) => new(
        requirement.Identity,
        Map(requirement.Kind),
        Capability: null,
        requirement.Limitation.Identity,
        CompanionDevelopmentApiText.IdentityMessage(
            language,
            requirement.Identity));

    private static CompanionDevelopmentApiPreferenceResponse Map(
        CompanionDevelopmentPreference preference) => new(
        preference.Identity,
        Map(preference.Kind),
        preference.Priority,
        preference.SubjectIdentity,
        preference.PreferredValueIdentity);

    private static CompanionDevelopmentApiGapResponse Map(
        CompanionCapabilityGap gap,
        CompanionDevelopmentApiLanguage language)
    {
        var currentState = MapCurrentState(gap.Current);
        var gapState = Map(gap.State);
        return new CompanionDevelopmentApiGapResponse(
            Map(gap.Target.Capability),
            currentState,
            gap.Current?.ConfirmedNumericValue,
            gap.Current?.LastObservedNumericValue,
            Map(gap.Target.Kind),
            gap.Target.ExactValue
                ?? gap.Target.MinimumValue
                ?? gap.Target.MaximumValue,
            gapState,
            gap.NumericGap,
            CompanionDevelopmentApiText.Gap(language, gapState),
            CompanionDevelopmentApiText.Outcome(
                language,
                gapState == CompanionDevelopmentApiGapState.Satisfied
                    ? CompanionDevelopmentApiPlanOutcome.AlreadySatisfied
                    : CompanionDevelopmentApiPlanOutcome.GapReported),
            [.. gap.Evidence.Select(item => EvidenceReference(item.Identity))],
            [.. gap.Limitations.Select(item => item.Identity)]);
    }

    private static CompanionDevelopmentApiOpportunityResponse Map(
        CompanionDevelopmentOpportunityDefinition opportunity,
        CompanionDevelopmentApiLanguage language) => new(
        $"opportunity:{opportunity.Identity.Value}",
        opportunity.Identity.Value,
        opportunity.SemanticVersion,
        Map(opportunity.Kind),
        Map(opportunity.Contribution),
        [.. opportunity.Requirements.Select(item => new
            CompanionDevelopmentApiGateResponse(
                item.Identity,
                Map(item.Kind),
                CompanionDevelopmentApiGateState.Unknown,
                GateLabel(
                    language,
                    CompanionDevelopmentApiGateState.Unknown),
                item.Limitation.Identity))],
        CompanionDevelopmentApiGateState.Unknown,
        opportunity.Fingerprint);

    private static CompanionDevelopmentApiContributionResponse Map(
        CompanionDevelopmentContribution contribution) => new(
        Map(contribution.Capability),
        Map(contribution.Kind),
        contribution.NumericValue,
        contribution.CategoricalValueIdentity);

    private static CompanionDevelopmentApiPhaseResponse Map(
        CompanionDevelopmentPhase phase,
        CompanionDevelopmentApiLanguage language) => new(
        $"phase:{phase.Ordinal}:{phase.Identity}",
        phase.Identity,
        phase.Ordinal,
        phase.IsCurrentlyExecutable,
        [.. phase.EntryPrerequisites.Select(item => Map(item, language))],
        [.. phase.Steps.Select(item => Map(item, phase.Ordinal, language))],
        Map(phase.RereadCheckpoint, language),
        phase.Fingerprint);

    private static CompanionDevelopmentApiStepResponse Map(
        CompanionDevelopmentStep step,
        int phaseOrdinal,
        CompanionDevelopmentApiLanguage language) => new(
        $"step:{phaseOrdinal}:{step.Identity}",
        step.Identity,
        Map(step.TargetGap.Target.Capability),
        $"opportunity:{step.OpportunityEvaluation.Opportunity.Identity.Value}",
        [.. step.HardRequirements.Select(item => Map(item, language))],
        Map(step.ExpectedCheckpoint, language),
        step.Limitation.Identity,
        step.Fingerprint);

    private static CompanionDevelopmentApiGateResponse Map(
        CompanionOpportunityRequirementEvaluation gate,
        CompanionDevelopmentApiLanguage language)
    {
        var state = Map(gate.State);
        return new CompanionDevelopmentApiGateResponse(
            gate.Requirement.Identity,
            Map(gate.Requirement.Kind),
            state,
            GateLabel(language, state),
            gate.Limitation?.Identity);
    }

    private static CompanionDevelopmentApiCheckpointResponse Map(
        CompanionDevelopmentCheckpoint checkpoint,
        CompanionDevelopmentApiLanguage language) => new(
        checkpoint.Identity,
        Map(checkpoint.Kind),
        CompanionDevelopmentApiText.IdentityMessage(
            language,
            checkpoint.Identity));

    private static CompanionDevelopmentApiAlternativeResponse Map(
        CompanionDevelopmentAlternative alternative,
        CompanionDevelopmentApiLanguage language) => new(
        $"alternative:{alternative.Identity}",
        alternative.Identity,
        Map(alternative.TargetGap.Target.Capability),
        $"opportunity:{alternative.OpportunityEvaluation.Opportunity.Identity.Value}",
        alternative.ReasonIdentity,
        CompanionDevelopmentApiText.IdentityMessage(
            language,
            alternative.ReasonIdentity),
        alternative.Fingerprint);

    private static IReadOnlyList<CompanionDevelopmentApiConflictResponse>
        MapConflicts(CompanionDevelopmentObjectiveComparison? comparison) =>
        comparison is null
            ? []
            : [.. comparison.Conflicts.Select(item => new
                CompanionDevelopmentApiConflictResponse(
                    Map(item.Kind),
                    $"objective:{item.FirstObjective.Identity.Value}",
                    $"objective:{item.SecondObjective.Identity.Value}",
                    item.SubjectIdentity,
                    item.FirstRequirementIdentity,
                    item.SecondRequirementIdentity,
                    [.. item.Limitations.Select(value => value.Identity)]))];

    private static CompanionDevelopmentApiEvidenceResponse Map(
        CompanionDevelopmentEvidenceReference evidence) => new(
        EvidenceReference(evidence.Identity),
        Map(evidence.SourceKind),
        evidence.SourceIdentity,
        evidence.SourceVersion,
        evidence.RevisionIdentity);

    private static CompanionDevelopmentApiLimitationResponse Map(
        CompanionDevelopmentLimitation limitation,
        CompanionDevelopmentApiLanguage language) => new(
        limitation.Identity,
        Map(limitation.Kind),
        CompanionDevelopmentApiText.IdentityMessage(
            language,
            limitation.Identity));

    private static CompanionDevelopmentApiBoundsResponse Map(
        CompanionDevelopmentPlanBounds bounds) => new(
        bounds.MaximumOpportunityEvaluations,
        bounds.MaximumPhases,
        bounds.MaximumSteps,
        bounds.MaximumExploredCombinations,
        bounds.MaximumRetainedAlternatives,
        checked((int)bounds.MaximumElapsed.TotalMilliseconds));

    private static CompanionDevelopmentApiCoverageResponse Map(
        CompanionDevelopmentPlanCoverage coverage) => new(
        coverage.RegisteredOpportunityCount,
        coverage.ExaminedOpportunityCount,
        coverage.EvaluatedOpportunityCount,
        coverage.PhaseCount,
        coverage.StepCount,
        coverage.ExploredCombinationCount,
        coverage.RetainedAlternativeCount,
        Map(coverage.Terminator),
        [.. coverage.ReachedBounds.Select(Map)],
        coverage.Elapsed.TotalMilliseconds,
        coverage.Fingerprint);

    private static CompanionDevelopmentApiWorkCountsResponse Map(
        CompanionDevelopmentPlanningWorkCounts counts) => new(
        counts.SnapshotReads,
        counts.SnapshotReuses,
        counts.ObjectiveResolutions,
        counts.RegistryResolutions,
        counts.BaselineConstructions,
        counts.GapEvaluations,
        counts.OpportunityEvaluations,
        counts.Searches,
        counts.Selections);

    private static IReadOnlyList<CompanionDevelopmentApiDiagnosticResponse>
        MapDiagnostics(
            IEnumerable<CompanionDevelopmentPlanningDiagnostic> diagnostics,
            CompanionDevelopmentApiLanguage language) =>
        [.. diagnostics.Select(item => new
            CompanionDevelopmentApiDiagnosticResponse(
                item.Identity,
                Map(item.Severity),
                CompanionDevelopmentApiText.IdentityMessage(
                    language,
                    item.Identity)))];

    private static CompanionDevelopmentApiCapabilityResponse Map(
        CandidateProfileFieldIdentity capability)
    {
        if (capability.Field
                != CandidateProfileField.BaseMartialQualification
            || capability.Discipline is not
            {
                Domain: CandidateDisciplineDomain.Martial
            } discipline)
        {
            throw new InvalidOperationException(
                "The development API received an unsupported capability shape.");
        }

        return new CompanionDevelopmentApiCapabilityResponse(
            CompanionDevelopmentApiCapabilityField.BaseMartialQualification,
            CompanionDevelopmentApiDisciplineDomain.Martial,
            discipline.Type);
    }

    private static CompanionDevelopmentApiCurrentEvidenceState MapCurrentState(
        CompanionDevelopmentBaselineFact? current)
    {
        if (current?.SourceFact is null)
        {
            return CompanionDevelopmentApiCurrentEvidenceState.Missing;
        }

        return current.SourceFact.State switch
        {
            CandidateEvidenceState.Confirmed
                when current.ConfirmedNumericValue.HasValue =>
                    CompanionDevelopmentApiCurrentEvidenceState.Confirmed,
            CandidateEvidenceState.Confirmed =>
                CompanionDevelopmentApiCurrentEvidenceState.NonNumeric,
            CandidateEvidenceState.Incomplete =>
                CompanionDevelopmentApiCurrentEvidenceState.Incomplete,
            CandidateEvidenceState.Unsupported =>
                CompanionDevelopmentApiCurrentEvidenceState.Unsupported,
            CandidateEvidenceState.Stale =>
                CompanionDevelopmentApiCurrentEvidenceState.Stale,
            CandidateEvidenceState.Conflicting =>
                CompanionDevelopmentApiCurrentEvidenceState.Conflicting,
            _ => throw Unknown(current.SourceFact.State)
        };
    }

    private static string EvidenceReference(string identity) =>
        $"evidence:{identity}";

    private static string GateLabel(
        CompanionDevelopmentApiLanguage language,
        CompanionDevelopmentApiGateState state) =>
        language == CompanionDevelopmentApiLanguage.TraditionalChinese
            ? state switch
            {
                CompanionDevelopmentApiGateState.Satisfied => "已符合",
                CompanionDevelopmentApiGateState.Unsatisfied => "未符合",
                CompanionDevelopmentApiGateState.Unknown => "未知",
                CompanionDevelopmentApiGateState.Conflicting => "衝突",
                CompanionDevelopmentApiGateState.Unsupported => "不支援",
                _ => "未來先決條件"
            }
            : state.ToString();

    private static CompanionDevelopmentApiStatus Map(
        CompanionDevelopmentPlanningStatus value) => value switch
        {
            CompanionDevelopmentPlanningStatus.Complete =>
                CompanionDevelopmentApiStatus.Complete,
            CompanionDevelopmentPlanningStatus.InvalidRequest =>
                CompanionDevelopmentApiStatus.InvalidRequest,
            CompanionDevelopmentPlanningStatus.CandidateNotFound =>
                CompanionDevelopmentApiStatus.CandidateNotFound,
            CompanionDevelopmentPlanningStatus.ProfileLimitExceeded =>
                CompanionDevelopmentApiStatus.ProfileLimitExceeded,
            CompanionDevelopmentPlanningStatus.SaveUnavailable =>
                CompanionDevelopmentApiStatus.SaveUnavailable,
            CompanionDevelopmentPlanningStatus.UnsupportedObjective =>
                CompanionDevelopmentApiStatus.UnsupportedObjective,
            CompanionDevelopmentPlanningStatus.UnsupportedSourceVersion =>
                CompanionDevelopmentApiStatus.UnsupportedSourceVersion,
            CompanionDevelopmentPlanningStatus.StaleRegistry =>
                CompanionDevelopmentApiStatus.StaleRegistry,
            CompanionDevelopmentPlanningStatus.ChangedRevision =>
                CompanionDevelopmentApiStatus.ChangedRevision,
            CompanionDevelopmentPlanningStatus.SourceFailure =>
                CompanionDevelopmentApiStatus.SourceFailure,
            CompanionDevelopmentPlanningStatus.EvidenceIncomplete =>
                CompanionDevelopmentApiStatus.EvidenceIncomplete,
            CompanionDevelopmentPlanningStatus.Blocked =>
                CompanionDevelopmentApiStatus.Blocked,
            CompanionDevelopmentPlanningStatus.StaleEvidence =>
                CompanionDevelopmentApiStatus.StaleEvidence,
            CompanionDevelopmentPlanningStatus.UnsupportedPlan =>
                CompanionDevelopmentApiStatus.UnsupportedPlan,
            CompanionDevelopmentPlanningStatus.Conflict =>
                CompanionDevelopmentApiStatus.Conflict,
            CompanionDevelopmentPlanningStatus.Bounded =>
                CompanionDevelopmentApiStatus.Bounded,
            CompanionDevelopmentPlanningStatus.Cancelled =>
                CompanionDevelopmentApiStatus.Cancelled,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiSnapshotStatus Map(
        CompanionDevelopmentSnapshotReadStatus value) => value switch
        {
            CompanionDevelopmentSnapshotReadStatus.Complete =>
                CompanionDevelopmentApiSnapshotStatus.Complete,
            CompanionDevelopmentSnapshotReadStatus.Partial =>
                CompanionDevelopmentApiSnapshotStatus.Partial,
            CompanionDevelopmentSnapshotReadStatus.CandidateNotFound =>
                CompanionDevelopmentApiSnapshotStatus.CandidateNotFound,
            CompanionDevelopmentSnapshotReadStatus.ProfileLimitExceeded =>
                CompanionDevelopmentApiSnapshotStatus.ProfileLimitExceeded,
            CompanionDevelopmentSnapshotReadStatus.SaveUnavailable =>
                CompanionDevelopmentApiSnapshotStatus.SaveUnavailable,
            CompanionDevelopmentSnapshotReadStatus.UnsupportedVersion =>
                CompanionDevelopmentApiSnapshotStatus.UnsupportedVersion,
            CompanionDevelopmentSnapshotReadStatus.ChangedRevision =>
                CompanionDevelopmentApiSnapshotStatus.ChangedRevision,
            CompanionDevelopmentSnapshotReadStatus.ReadFailed =>
                CompanionDevelopmentApiSnapshotStatus.ReadFailed,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiCandidateState Map(
        CandidateUniverseState value) => value switch
        {
            CandidateUniverseState.Eligible =>
                CompanionDevelopmentApiCandidateState.Eligible,
            CandidateUniverseState.Ineligible =>
                CompanionDevelopmentApiCandidateState.Ineligible,
            CandidateUniverseState.Incomplete =>
                CompanionDevelopmentApiCandidateState.Incomplete,
            CandidateUniverseState.Unsupported =>
                CompanionDevelopmentApiCandidateState.Unsupported,
            CandidateUniverseState.Conflicting =>
                CompanionDevelopmentApiCandidateState.Conflicting,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiTargetKind Map(
        CompanionCapabilityTargetKind value) => value switch
        {
            CompanionCapabilityTargetKind.Exact =>
                CompanionDevelopmentApiTargetKind.Exact,
            CompanionCapabilityTargetKind.Minimum =>
                CompanionDevelopmentApiTargetKind.Minimum,
            CompanionCapabilityTargetKind.Range =>
                CompanionDevelopmentApiTargetKind.Range,
            CompanionCapabilityTargetKind.Categorical =>
                CompanionDevelopmentApiTargetKind.Categorical,
            CompanionCapabilityTargetKind.Unsupported =>
                CompanionDevelopmentApiTargetKind.Unsupported,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiGapState Map(
        CompanionCapabilityGapState value) => value switch
        {
            CompanionCapabilityGapState.Satisfied =>
                CompanionDevelopmentApiGapState.Satisfied,
            CompanionCapabilityGapState.PositiveGap =>
                CompanionDevelopmentApiGapState.PositiveGap,
            CompanionCapabilityGapState.CurrentUnavailable =>
                CompanionDevelopmentApiGapState.CurrentUnavailable,
            CompanionCapabilityGapState.CurrentStale =>
                CompanionDevelopmentApiGapState.CurrentStale,
            CompanionCapabilityGapState.CurrentConflicting =>
                CompanionDevelopmentApiGapState.CurrentConflicting,
            CompanionCapabilityGapState.UnsupportedTarget =>
                CompanionDevelopmentApiGapState.UnsupportedTarget,
            CompanionCapabilityGapState.NonComparable =>
                CompanionDevelopmentApiGapState.NonComparable,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiPlanOutcome Map(
        CompanionDevelopmentPlanOutcome value) => value switch
        {
            CompanionDevelopmentPlanOutcome.AlreadySatisfied =>
                CompanionDevelopmentApiPlanOutcome.AlreadySatisfied,
            CompanionDevelopmentPlanOutcome.GapReported =>
                CompanionDevelopmentApiPlanOutcome.GapReported,
            CompanionDevelopmentPlanOutcome.PlanAvailable =>
                CompanionDevelopmentApiPlanOutcome.PlanAvailable,
            CompanionDevelopmentPlanOutcome.ManualConfirmationRequired =>
                CompanionDevelopmentApiPlanOutcome.ManualConfirmationRequired,
            CompanionDevelopmentPlanOutcome.EvidenceIncomplete =>
                CompanionDevelopmentApiPlanOutcome.EvidenceIncomplete,
            CompanionDevelopmentPlanOutcome.Blocked =>
                CompanionDevelopmentApiPlanOutcome.Blocked,
            CompanionDevelopmentPlanOutcome.Stale =>
                CompanionDevelopmentApiPlanOutcome.Stale,
            CompanionDevelopmentPlanOutcome.Unsupported =>
                CompanionDevelopmentApiPlanOutcome.Unsupported,
            CompanionDevelopmentPlanOutcome.Conflict =>
                CompanionDevelopmentApiPlanOutcome.Conflict,
            CompanionDevelopmentPlanOutcome.Bounded =>
                CompanionDevelopmentApiPlanOutcome.Bounded,
            CompanionDevelopmentPlanOutcome.Cancelled =>
                CompanionDevelopmentApiPlanOutcome.Cancelled,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiRequirementKind Map(
        CompanionDevelopmentHardPrerequisiteKind value) => value switch
        {
            CompanionDevelopmentHardPrerequisiteKind.SupportedSourceVersion =>
                CompanionDevelopmentApiRequirementKind.SupportedSourceVersion,
            CompanionDevelopmentHardPrerequisiteKind.ApprovedCandidateSource =>
                CompanionDevelopmentApiRequirementKind.ApprovedCandidateSource,
            CompanionDevelopmentHardPrerequisiteKind.CurrentFactAvailable =>
                CompanionDevelopmentApiRequirementKind.CurrentFactAvailable,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiRequirementKind Map(
        CompanionDevelopmentRequirementKind value) => value switch
        {
            CompanionDevelopmentRequirementKind.Ownership =>
                CompanionDevelopmentApiRequirementKind.Ownership,
            CompanionDevelopmentRequirementKind.Eligibility =>
                CompanionDevelopmentApiRequirementKind.Eligibility,
            CompanionDevelopmentRequirementKind.Access =>
                CompanionDevelopmentApiRequirementKind.Access,
            CompanionDevelopmentRequirementKind.Relationship =>
                CompanionDevelopmentApiRequirementKind.Relationship,
            CompanionDevelopmentRequirementKind.BookOrPage =>
                CompanionDevelopmentApiRequirementKind.BookOrPage,
            CompanionDevelopmentRequirementKind.Resource =>
                CompanionDevelopmentApiRequirementKind.Resource,
            CompanionDevelopmentRequirementKind.Equipment =>
                CompanionDevelopmentApiRequirementKind.Equipment,
            CompanionDevelopmentRequirementKind.Qualification =>
                CompanionDevelopmentApiRequirementKind.Qualification,
            CompanionDevelopmentRequirementKind.CurrentState =>
                CompanionDevelopmentApiRequirementKind.CurrentState,
            CompanionDevelopmentRequirementKind.ManualConfirmation =>
                CompanionDevelopmentApiRequirementKind.ManualConfirmation,
            CompanionDevelopmentRequirementKind.FuturePrerequisite =>
                CompanionDevelopmentApiRequirementKind.FuturePrerequisite,
            CompanionDevelopmentRequirementKind.UnsupportedMechanic =>
                CompanionDevelopmentApiRequirementKind.UnsupportedMechanic,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiPreferenceKind Map(
        CompanionDevelopmentPreferenceKind value) => value switch
        {
            CompanionDevelopmentPreferenceKind.GapPriority =>
                CompanionDevelopmentApiPreferenceKind.GapPriority,
            CompanionDevelopmentPreferenceKind.ResourcePreference =>
                CompanionDevelopmentApiPreferenceKind.ResourcePreference,
            CompanionDevelopmentPreferenceKind.PhasePreference =>
                CompanionDevelopmentApiPreferenceKind.PhasePreference,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiOpportunityKind Map(
        CompanionDevelopmentOpportunityKind value) => value switch
        {
            CompanionDevelopmentOpportunityKind.Training =>
                CompanionDevelopmentApiOpportunityKind.Training,
            CompanionDevelopmentOpportunityKind.Study =>
                CompanionDevelopmentApiOpportunityKind.Study,
            CompanionDevelopmentOpportunityKind.Equipment =>
                CompanionDevelopmentApiOpportunityKind.Equipment,
            CompanionDevelopmentOpportunityKind.Teaching =>
                CompanionDevelopmentApiOpportunityKind.Teaching,
            CompanionDevelopmentOpportunityKind.VillageRoleLearning =>
                CompanionDevelopmentApiOpportunityKind.VillageRoleLearning,
            CompanionDevelopmentOpportunityKind.BuildingBookTeaching =>
                CompanionDevelopmentApiOpportunityKind.BuildingBookTeaching,
            CompanionDevelopmentOpportunityKind.FeatureChange =>
                CompanionDevelopmentApiOpportunityKind.FeatureChange,
            CompanionDevelopmentOpportunityKind.Transfer =>
                CompanionDevelopmentApiOpportunityKind.Transfer,
            CompanionDevelopmentOpportunityKind.Inheritance =>
                CompanionDevelopmentApiOpportunityKind.Inheritance,
            CompanionDevelopmentOpportunityKind.Other =>
                CompanionDevelopmentApiOpportunityKind.Other,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiContributionKind Map(
        CompanionDevelopmentContributionKind value) => value switch
        {
            CompanionDevelopmentContributionKind.ExactNumericIncrease =>
                CompanionDevelopmentApiContributionKind.ExactNumericIncrease,
            CompanionDevelopmentContributionKind.MinimumNumericIncrease =>
                CompanionDevelopmentApiContributionKind.MinimumNumericIncrease,
            CompanionDevelopmentContributionKind.CategoricalChange =>
                CompanionDevelopmentApiContributionKind.CategoricalChange,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiGateState Map(
        CompanionOpportunityGateState value) => value switch
        {
            CompanionOpportunityGateState.Satisfied =>
                CompanionDevelopmentApiGateState.Satisfied,
            CompanionOpportunityGateState.Unsatisfied =>
                CompanionDevelopmentApiGateState.Unsatisfied,
            CompanionOpportunityGateState.Unknown =>
                CompanionDevelopmentApiGateState.Unknown,
            CompanionOpportunityGateState.Conflicting =>
                CompanionDevelopmentApiGateState.Conflicting,
            CompanionOpportunityGateState.Unsupported =>
                CompanionDevelopmentApiGateState.Unsupported,
            CompanionOpportunityGateState.FuturePrerequisite =>
                CompanionDevelopmentApiGateState.FuturePrerequisite,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiConflictKind Map(
        CompanionDevelopmentConflictKind value) => value switch
        {
            CompanionDevelopmentConflictKind.Capability =>
                CompanionDevelopmentApiConflictKind.Capability,
            CompanionDevelopmentConflictKind.Resource =>
                CompanionDevelopmentApiConflictKind.Resource,
            CompanionDevelopmentConflictKind.Phase =>
                CompanionDevelopmentApiConflictKind.Phase,
            CompanionDevelopmentConflictKind.Priority =>
                CompanionDevelopmentApiConflictKind.Priority,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiEvidenceSourceKind Map(
        CompanionDevelopmentEvidenceSourceKind value) => value switch
        {
            CompanionDevelopmentEvidenceSourceKind.ConfiguredSave =>
                CompanionDevelopmentApiEvidenceSourceKind.ConfiguredSave,
            CompanionDevelopmentEvidenceSourceKind.InstalledGameData =>
                CompanionDevelopmentApiEvidenceSourceKind.InstalledGameData,
            CompanionDevelopmentEvidenceSourceKind.HelperRule =>
                CompanionDevelopmentApiEvidenceSourceKind.HelperRule,
            CompanionDevelopmentEvidenceSourceKind.EvidenceReport =>
                CompanionDevelopmentApiEvidenceSourceKind.EvidenceReport,
            CompanionDevelopmentEvidenceSourceKind.ManualObservation =>
                CompanionDevelopmentApiEvidenceSourceKind.ManualObservation,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiLimitationKind Map(
        CompanionDevelopmentLimitationKind value) => value switch
        {
            CompanionDevelopmentLimitationKind.ReachabilityUnknown => CompanionDevelopmentApiLimitationKind.ReachabilityUnknown,
            CompanionDevelopmentLimitationKind.OpportunityUnavailable => CompanionDevelopmentApiLimitationKind.OpportunityUnavailable,
            CompanionDevelopmentLimitationKind.LiveModifierUnavailable => CompanionDevelopmentApiLimitationKind.LiveModifierUnavailable,
            CompanionDevelopmentLimitationKind.SourceVersionUnsupported => CompanionDevelopmentApiLimitationKind.SourceVersionUnsupported,
            CompanionDevelopmentLimitationKind.CurrentEvidenceUnavailable => CompanionDevelopmentApiLimitationKind.CurrentEvidenceUnavailable,
            CompanionDevelopmentLimitationKind.CurrentEvidenceStale => CompanionDevelopmentApiLimitationKind.CurrentEvidenceStale,
            CompanionDevelopmentLimitationKind.CurrentEvidenceConflicting => CompanionDevelopmentApiLimitationKind.CurrentEvidenceConflicting,
            CompanionDevelopmentLimitationKind.NonComparableTarget => CompanionDevelopmentApiLimitationKind.NonComparableTarget,
            CompanionDevelopmentLimitationKind.RegistryVersionUnsupported => CompanionDevelopmentApiLimitationKind.RegistryVersionUnsupported,
            CompanionDevelopmentLimitationKind.OpportunityUnsupported => CompanionDevelopmentApiLimitationKind.OpportunityUnsupported,
            CompanionDevelopmentLimitationKind.RequirementUnsatisfied => CompanionDevelopmentApiLimitationKind.RequirementUnsatisfied,
            CompanionDevelopmentLimitationKind.RequirementUnknown => CompanionDevelopmentApiLimitationKind.RequirementUnknown,
            CompanionDevelopmentLimitationKind.RequirementConflicting => CompanionDevelopmentApiLimitationKind.RequirementConflicting,
            CompanionDevelopmentLimitationKind.RequirementUnsupported => CompanionDevelopmentApiLimitationKind.RequirementUnsupported,
            CompanionDevelopmentLimitationKind.FuturePrerequisite => CompanionDevelopmentApiLimitationKind.FuturePrerequisite,
            CompanionDevelopmentLimitationKind.CandidateBoundReached => CompanionDevelopmentApiLimitationKind.CandidateBoundReached,
            CompanionDevelopmentLimitationKind.PlanCancelled => CompanionDevelopmentApiLimitationKind.PlanCancelled,
            CompanionDevelopmentLimitationKind.PlanBounded => CompanionDevelopmentApiLimitationKind.PlanBounded,
            CompanionDevelopmentLimitationKind.PlanBlocked => CompanionDevelopmentApiLimitationKind.PlanBlocked,
            CompanionDevelopmentLimitationKind.ManualConfirmationRequired => CompanionDevelopmentApiLimitationKind.ManualConfirmationRequired,
            CompanionDevelopmentLimitationKind.PlanUnavailable => CompanionDevelopmentApiLimitationKind.PlanUnavailable,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiBoundKind Map(
        CompanionDevelopmentPlanBoundKind value) => value switch
        {
            CompanionDevelopmentPlanBoundKind.OpportunityEvaluations => CompanionDevelopmentApiBoundKind.OpportunityEvaluations,
            CompanionDevelopmentPlanBoundKind.Phases => CompanionDevelopmentApiBoundKind.Phases,
            CompanionDevelopmentPlanBoundKind.Steps => CompanionDevelopmentApiBoundKind.Steps,
            CompanionDevelopmentPlanBoundKind.ExploredCombinations => CompanionDevelopmentApiBoundKind.ExploredCombinations,
            CompanionDevelopmentPlanBoundKind.RetainedAlternatives => CompanionDevelopmentApiBoundKind.RetainedAlternatives,
            CompanionDevelopmentPlanBoundKind.Elapsed => CompanionDevelopmentApiBoundKind.Elapsed,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiTerminator Map(
        CompanionDevelopmentPlanTerminator value) => value switch
        {
            CompanionDevelopmentPlanTerminator.Completed => CompanionDevelopmentApiTerminator.Completed,
            CompanionDevelopmentPlanTerminator.BoundReached => CompanionDevelopmentApiTerminator.BoundReached,
            CompanionDevelopmentPlanTerminator.Cancelled => CompanionDevelopmentApiTerminator.Cancelled,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiCheckpointKind Map(
        CompanionDevelopmentCheckpointKind value) => value switch
        {
            CompanionDevelopmentCheckpointKind.ManualConfirmation => CompanionDevelopmentApiCheckpointKind.ManualConfirmation,
            CompanionDevelopmentCheckpointKind.FreshSnapshot => CompanionDevelopmentApiCheckpointKind.FreshSnapshot,
            CompanionDevelopmentCheckpointKind.PhaseCompletion => CompanionDevelopmentApiCheckpointKind.PhaseCompletion,
            _ => throw Unknown(value)
        };

    private static CompanionDevelopmentApiDiagnosticSeverity Map(
        CompanionDevelopmentPlanningDiagnosticSeverity value) => value switch
        {
            CompanionDevelopmentPlanningDiagnosticSeverity.Information => CompanionDevelopmentApiDiagnosticSeverity.Information,
            CompanionDevelopmentPlanningDiagnosticSeverity.Warning => CompanionDevelopmentApiDiagnosticSeverity.Warning,
            CompanionDevelopmentPlanningDiagnosticSeverity.Error => CompanionDevelopmentApiDiagnosticSeverity.Error,
            _ => throw Unknown(value)
        };

    private static ArgumentOutOfRangeException Unknown<T>(T value)
        where T : struct, Enum => new(
        nameof(value),
        value,
        "Unknown companion-development mapping value.");
}
