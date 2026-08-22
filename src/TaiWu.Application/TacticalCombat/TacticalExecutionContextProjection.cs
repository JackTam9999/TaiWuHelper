using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.TacticalCombat;

namespace TaiWu.Application.TacticalCombat;

internal static class TacticalExecutionContextProjection
{
    internal static TacticalCombatRuleResolution ResolveRules(
        CombatSnapshot snapshot,
        TacticalExecutionContextReadRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var gameDataVersion = snapshot.Metadata.GameDataVersion.IsAvailable
            ? snapshot.Metadata.GameDataVersion.Value
            : TacticalContextGameDataVersions.Unavailable;
        if (request.UsesSnapshotVersionRegistry
            && VerifiedTacticalCombatRuleSets.FindExact(gameDataVersion)
                is { } registeredRules)
        {
            var knownEvidence = registeredRules.Transitions
                .SelectMany(item => item.EvidenceRequirements)
                .Concat(registeredRules.Roles.SelectMany(item =>
                    item.EvidenceRequirements))
                .Select(item => (item.Identity.Code, item.Scope, item.Source))
                .ToHashSet();
            if (request.Evidence.Any(item => !knownEvidence.Contains((
                    item.Identity.Code,
                    item.Scope,
                    item.Source))))
            {
                throw new ArgumentException(
                    "Every tactical observation must match the snapshot-version rule registry.",
                    nameof(request));
            }

            var ruleVersion =
                $"TACTICAL_COMBAT_RULES@{registeredRules.SemanticVersion}";
            var boundEvidence = request.Evidence.Select(item =>
                new TacticalRuleEvidenceObservation(
                    item.Identity,
                    item.Scope,
                    item.Source,
                    item.Disposition,
                    new TacticalEvidenceReference(
                        item.Source,
                        item.Evidence.EvidenceIdentity,
                        gameDataVersion,
                        ruleVersion,
                        item.Evidence.ScopeIdentity)));
            return registeredRules.Resolve(
                gameDataVersion,
                registeredRules.SupportedTargetGoalCodes,
                boundEvidence);
        }

        return VerifiedTacticalCombatRuleSets.ResolveExact(
            gameDataVersion,
            request.UsesSnapshotVersionRegistry
                ? VerifiedTacticalCombatRuleSets.HistoricalMagicSound
                    .SupportedTargetGoalCodes
                : request.TargetGoalCodes,
            request.Evidence);
    }

    internal static TacticalExecutionContextReadResult Project(
        CombatSnapshot snapshot,
        TacticalExecutionContextReadRequest request,
        TacticalCombatRuleResolution resolution,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(resolution);
        cancellationToken.ThrowIfCancellationRequested();
        ValidateObservationPrecedence(snapshot, request);

        var context = (request.Proposal, request.CurrentObservation) switch
        {
            (null, null) =>
                TacticalExecutionContextProjector.ProjectCurrentLoadout(
                    snapshot,
                    resolution,
                    cancellationToken),
            (null, { } observation) =>
                TacticalExecutionContextProjector.ProjectCurrentLoadout(
                    snapshot,
                    resolution,
                    observation,
                    cancellationToken),
            ({ } proposal, null) =>
                TacticalExecutionContextProjector.Project(
                    snapshot,
                    resolution,
                    proposal,
                    cancellationToken),
            ({ } proposal, { } observation) =>
                TacticalExecutionContextProjector.ProjectObserved(
                    snapshot,
                    resolution,
                    observation,
                    proposal,
                    cancellationToken)
        };
        var snapshotObservationAtUtc = snapshot.FieldSources
            .Where(item => item.Source
                == SnapshotDataSource.CurrentScreenObservation)
            .Select(item => (DateTimeOffset?)item.CapturedAtUtc)
            .Max();
        var latestObservationAtUtc = new[]
            {
                snapshotObservationAtUtc,
                request.CurrentObservationAtUtc
            }
            .Max();
        return new TacticalExecutionContextReadResult(
            context,
            snapshot.Metadata.CapturedAtUtc,
            latestObservationAtUtc);
    }

    private static void ValidateObservationPrecedence(
        CombatSnapshot snapshot,
        TacticalExecutionContextReadRequest request)
    {
        if (request.CurrentObservation is null
            || !request.CurrentObservationAtUtc.HasValue
            || !snapshot.Metadata.SaveLastWriteTimeUtc.IsAvailable)
        {
            return;
        }

        if (request.CurrentObservationAtUtc.Value
            <= snapshot.Metadata.SaveLastWriteTimeUtc.Value)
        {
            throw new ArgumentException(
                "A tactical execution observation must be newer than the save.",
                nameof(request));
        }
    }
}
