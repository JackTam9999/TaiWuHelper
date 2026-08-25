using TaiWu.Domain.CompanionDevelopment;

namespace TaiWu.Application.CompanionDevelopment;

public sealed class BuildCompanionDevelopmentBaseline
{
    public CompanionDevelopmentBaseline Execute(
        CompanionDevelopmentSnapshot snapshot,
        CompanionDevelopmentObjective objective,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(objective);
        cancellationToken.ThrowIfCancellationRequested();
        var facts = new List<CompanionDevelopmentBaselineFact>(
            objective.Targets.Length);
        foreach (var target in objective.Targets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var projected = snapshot.FindCurrentFact(target.Capability);
            facts.Add(new CompanionDevelopmentBaselineFact(
                target.Capability,
                BaselineKind(projected?.SourceKind),
                projected?.SourceFact));
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new CompanionDevelopmentBaseline(
            snapshot.SelectedCharacter,
            snapshot.Fingerprint,
            snapshot.SourceVersions,
            snapshot.SelectedProfile.UniverseState,
            CompanionDevelopmentSnapshot.CandidateSourceRuleIdentity,
            CompanionDevelopmentSnapshot.CandidateSourceRuleVersion,
            CompanionDevelopmentSnapshot.ProjectionRuleVersion,
            facts,
            [Evidence()],
            [new CompanionDevelopmentLimitation(
                "LIVE_MODIFIERS_NOT_AVAILABLE",
                CompanionDevelopmentLimitationKind.LiveModifierUnavailable)]);
    }

    private static CompanionDevelopmentBaselineFactKind BaselineKind(
        CompanionDevelopmentFactSourceKind? kind) => kind switch
        {
            CompanionDevelopmentFactSourceKind.SavedBase =>
                CompanionDevelopmentBaselineFactKind.SavedBase,
            CompanionDevelopmentFactSourceKind.CurrentSaved =>
                CompanionDevelopmentBaselineFactKind.CurrentSaved,
            CompanionDevelopmentFactSourceKind.LiveModified =>
                CompanionDevelopmentBaselineFactKind.LiveModified,
            CompanionDevelopmentFactSourceKind.Derived =>
                CompanionDevelopmentBaselineFactKind.Derived,
            CompanionDevelopmentFactSourceKind.Observed =>
                CompanionDevelopmentBaselineFactKind.Observed,
            CompanionDevelopmentFactSourceKind.VerifiedRule =>
                CompanionDevelopmentBaselineFactKind.VerifiedRule,
            _ => CompanionDevelopmentBaselineFactKind.Unknown
        };

    private static CompanionDevelopmentEvidenceReference Evidence() => new(
        "E10_001_SELECTED_SNAPSHOT",
        CompanionDevelopmentEvidenceSourceKind.EvidenceReport,
        CompanionDevelopmentSnapshot.ProjectionRuleIdentity,
        CompanionDevelopmentSnapshot.ProjectionRuleVersion,
        CompanionDevelopmentSnapshot.CandidateSourceRuleVersion);
}
