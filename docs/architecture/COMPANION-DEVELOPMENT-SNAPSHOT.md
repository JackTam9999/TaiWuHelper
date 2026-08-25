# Selected-companion development snapshot

| Field | Value |
|---|---|
| Status | Implemented for E10-001 |
| Epic | [EPIC-010](../roadmap/epic-010/EPIC.md) |
| Backlog item | [E10-001](../roadmap/epic-010/BACKLOG.md#e10-001--read-one-immutable-development-baseline) |
| Evidence gate | [E10-000](../scenarios/E10-000-companion-development-evidence.md) |

## Purpose

E10-001 selects one stable companion identity from one existing immutable Epic
6 candidate snapshot and projects the exact current evidence authorized by the
gap-only evidence gate. It adds no GameData getter, archive open, current-value
fallback, opportunity, or action.

The projection can be built from an already-read
`CompanionCandidateSnapshotReadResult` or obtained through
`ReadCompanionDevelopmentSnapshot`, which performs exactly one call to the
existing configured-path-only candidate snapshot reader.

## Request and read states

`CompanionDevelopmentSnapshotRequest` contains only one positive
`CandidateIdentity`. Display name, shortlist position, local path, objective,
or raw source value cannot select a profile.

The read result preserves:

- `Complete` and `Partial` successful source states;
- `CandidateNotFound` when the stable identity is absent from the approved
  source union;
- `ProfileLimitExceeded` rather than silently scanning incomplete coverage;
- `SaveUnavailable`, `UnsupportedVersion`, `ChangedRevision`, and `ReadFailed`
  source failures; and
- the exact underlying candidate-snapshot read status.

A changed-revision source result never carries a development snapshot. The
existing archive session owns before/after revision checks and discards mixed
source data before this Application projection can run.

## Immutable projection

The selected snapshot retains the exact existing `CandidateProfile` object and
its `CandidateProfileSourceVersions`. It does not copy values into a second
availability model.

Five candidate-source facts are projected by reference:

1. group-roster membership;
2. Domain group membership;
3. character group membership;
4. living state; and
5. bounded village-work-candidate membership.

The current-fact projection has 103 canonical slots from the existing profile
contract:

- current saved age, location, feature identities, and learned/equipped skill
  identities;
- six saved-base main attributes;
- 14 saved-base martial qualifications plus the corresponding unsupported or
  otherwise typed live-modified qualification and attainment slots; and
- 16 saved-base life-skill qualifications plus the corresponding typed
  live-modified qualification and attainment slots.

Every projected slot references its exact `CandidateProfileFact`. If a
synthetic or future source profile omits a slot, the projection has
`SourceFact == null`, `IsMissing == true`, and no value or evidence state. It
does not manufacture an incomplete fact, confirmed absence, or numeric zero.

`CompanionDevelopmentFactSourceKind` keeps candidate-source, saved-base,
current-saved, live-modified, derived, observed, verified-rule, and unknown
claims distinguishable. E10-001 emits only the kinds backed by existing profile
facts; the other identities cannot authorize a value.

## Scope filtering

Only source-level or selected-character omissions and diagnostics enter the
selected snapshot. Source warnings remain visible. Another candidate's
omission, diagnostic, profile, display, or value is excluded.

The selected bilingual display object may be retained for later presentation,
but display name and location are excluded from every semantic identity.

## Determinism and bounds

- at most 512 profiles are scanned;
- cancellation is checked before reading, immediately after reading, at every
  32-profile scan batch, after selection, and before returning;
- candidate-source and current facts use fixed typed canonical order;
- source collections are copied to immutable arrays in stable order; and
- building from an already-read result performs no source read.

The semantic fingerprint includes projection and candidate-source rule
versions, stable selected identity, the exact profile fingerprint, canonical
fact presence, selected/source-level omissions, warning kinds, and stable
diagnostics. It excludes capture time, display text, safe message detail,
paths, exception text, and raw proprietary content.

## Safety boundary

The implementation is Application-only and depends on existing Application and
Domain contracts. It has no Infrastructure, GameData, filesystem, database,
network, process, runtime-memory, reflection, persistence, mutation, training,
teaching, equipment, assignment, transfer, or inheritance capability.

The guarded current-source scenario hashes the configured save, loaded
GameData assemblies, and resolved companion language sources before and after
the read. Reuse and warm reads must produce the same semantic fingerprint while
every guarded source remains unchanged.

## Verification

Focused verification on 2026-08-25 produced:

- Application contracts and workflow: **10 passed**;
- architecture and safety boundary: **3 passed**; and
- guarded current-source integration: **1 passed**.

The complete Application and Architecture regression projects also pass:
**257 Application tests** and **118 architecture tests**, with no failures or
skips.

The guarded representative returned `Complete`, 5 candidate-source facts, and
103 current-fact slots. Cold source reading completed in 24.612 seconds, pure
reuse in 7 milliseconds, and the warm read/project path in 2 milliseconds.
All 11 guarded save, GameData, and language sources were byte-identical before
and after. No local identity, name, value, path, or hash is recorded.

Verification commands:

```powershell
dotnet test .\tests\TaiWu.Application.UnitTests\TaiWu.Application.UnitTests.csproj `
  --no-restore -- `
  --filter-class "TaiWu.Application.UnitTests.CompanionDevelopment.CompanionDevelopmentSnapshotTests"

.\tests\TaiWu.Architecture.Tests\bin\Release\net10.0\TaiWu.Architecture.Tests.exe `
  -class "TaiWu.Architecture.Tests.CompanionDevelopmentSnapshotSafetyTests"

.\tests\TaiWu.Infrastructure.IntegrationTests\bin\Release\net10.0\TaiWu.Infrastructure.IntegrationTests.exe `
  -method "TaiWu.Infrastructure.IntegrationTests.CompanionCandidateSnapshotIntegrationTests.Development_snapshot_is_reusable_repeatable_bounded_and_read_only"
```
