using TaiWu.Domain.CombatSnapshots;
using TaiWu.Domain.CompleteLoadouts;
using TaiWu.Domain.TacticalCombat;

namespace TaiWu.Application.TacticalCombat;

public static class EvaluateCompleteLoadoutReference
{
    public static CompleteLoadoutExactReferenceEvaluation Execute(
        CompleteLoadoutReference reference,
        CombatSnapshot snapshot,
        TacticalExecutionContext context,
        TacticalCombatRuleResolution ruleResolution,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(ruleResolution);
        cancellationToken.ThrowIfCancellationRequested();
        if (!string.Equals(
                snapshot.Metadata.SaveSha256,
                context.SourceRevisionFingerprint,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Exact reference evaluation requires one coherent snapshot revision.",
                nameof(context));
        }

        return CompleteLoadoutExactReferenceEvaluator.Evaluate(
            reference,
            snapshot.Player,
            context,
            ruleResolution,
            cancellationToken);
    }
}
