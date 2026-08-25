using TaiWu.Application.CompanionCandidates;
using TaiWu.Domain.CompanionCandidates;

namespace TaiWu.Application.CompanionDevelopment;

public interface IReadCompanionDevelopmentSnapshot
{
    Task<CompanionDevelopmentSnapshotReadResult> ExecuteAsync(
        CompanionDevelopmentSnapshotRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class BuildCompanionDevelopmentSnapshot
{
    private const int CancellationBatchSize = 32;

    public CompanionDevelopmentSnapshotReadResult Execute(
        CompanionCandidateSnapshotReadResult read,
        CompanionDevelopmentSnapshotRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        if (read.Snapshot is null)
        {
            return MapReadFailure(read.Status);
        }

        var source = read.Snapshot;
        if (source.Profiles.Length
            > CompanionDevelopmentSnapshotRequest.ProfileScanLimit)
        {
            return CompanionDevelopmentSnapshotReadResult.Failed(
                CompanionDevelopmentSnapshotReadStatus.ProfileLimitExceeded,
                read.Status,
                "COMPANION_DEVELOPMENT_PROFILE_LIMIT_EXCEEDED",
                "The selected-companion snapshot exceeds the verified profile scan limit.");
        }

        CandidateProfile? selected = null;
        for (var index = 0; index < source.Profiles.Length; index++)
        {
            if (index % CancellationBatchSize == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            var candidate = source.Profiles[index];
            if (candidate.Identity == request.SelectedCharacter)
            {
                selected = candidate;
                break;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (selected is null)
        {
            return CompanionDevelopmentSnapshotReadResult.Failed(
                CompanionDevelopmentSnapshotReadStatus.CandidateNotFound,
                read.Status,
                "COMPANION_DEVELOPMENT_CANDIDATE_NOT_FOUND",
                "The selected character is not present in the approved candidate snapshot.");
        }

        var snapshot = new CompanionDevelopmentSnapshot(source, selected);
        cancellationToken.ThrowIfCancellationRequested();
        return CompanionDevelopmentSnapshotReadResult.Complete(
            snapshot,
            read.Status);
    }

    private static CompanionDevelopmentSnapshotReadResult MapReadFailure(
        CompanionCandidateSnapshotReadStatus status) => status switch
        {
            CompanionCandidateSnapshotReadStatus.SaveUnavailable =>
                CompanionDevelopmentSnapshotReadResult.Failed(
                    CompanionDevelopmentSnapshotReadStatus.SaveUnavailable,
                    status,
                    "COMPANION_DEVELOPMENT_SAVE_UNAVAILABLE",
                    "The trusted configured save is unavailable."),
            CompanionCandidateSnapshotReadStatus.UnsupportedVersion =>
                CompanionDevelopmentSnapshotReadResult.Failed(
                    CompanionDevelopmentSnapshotReadStatus.UnsupportedVersion,
                    status,
                    "COMPANION_DEVELOPMENT_SOURCE_VERSION_UNSUPPORTED",
                    "The configured source version is not supported."),
            CompanionCandidateSnapshotReadStatus.ChangedRevision =>
                CompanionDevelopmentSnapshotReadResult.Failed(
                    CompanionDevelopmentSnapshotReadStatus.ChangedRevision,
                    status,
                    "COMPANION_DEVELOPMENT_SOURCE_REVISION_CHANGED",
                    "The configured save changed during the read; retry after it is stable."),
            CompanionCandidateSnapshotReadStatus.ReadFailed =>
                CompanionDevelopmentSnapshotReadResult.Failed(
                    CompanionDevelopmentSnapshotReadStatus.ReadFailed,
                    status,
                    "COMPANION_DEVELOPMENT_SOURCE_READ_FAILED",
                    "The configured save could not be read safely."),
            _ => throw new InvalidOperationException(
                $"Candidate snapshot status '{status}' has no failure mapping.")
        };
}

public sealed class ReadCompanionDevelopmentSnapshot
    : IReadCompanionDevelopmentSnapshot
{
    private readonly ICompanionCandidateSnapshotReader _snapshotReader;
    private readonly BuildCompanionDevelopmentSnapshot _builder;

    public ReadCompanionDevelopmentSnapshot(
        ICompanionCandidateSnapshotReader snapshotReader)
        : this(snapshotReader, new BuildCompanionDevelopmentSnapshot())
    {
    }

    public ReadCompanionDevelopmentSnapshot(
        ICompanionCandidateSnapshotReader snapshotReader,
        BuildCompanionDevelopmentSnapshot builder)
    {
        _snapshotReader = snapshotReader
            ?? throw new ArgumentNullException(nameof(snapshotReader));
        _builder = builder ?? throw new ArgumentNullException(nameof(builder));
    }

    public async Task<CompanionDevelopmentSnapshotReadResult> ExecuteAsync(
        CompanionDevelopmentSnapshotRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        var read = await _snapshotReader.ReadAsync(
                CompanionCandidateSnapshotReadRequest.Current,
                cancellationToken)
            .ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return _builder.Execute(read, request, cancellationToken);
    }
}
