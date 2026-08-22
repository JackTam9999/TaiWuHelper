namespace TaiWu.Application.CombatSnapshots;

public class CombatSnapshotSourceChangedException : IOException
{
    public CombatSnapshotSourceChangedException()
        : base(
            "The combat snapshot source changed while it was being read; the guarded result was discarded.")
    {
    }
}
