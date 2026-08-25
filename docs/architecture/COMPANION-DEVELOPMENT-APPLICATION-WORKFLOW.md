# Companion-development Application workflow

| Field | Value |
|---|---|
| Status | Implemented for E10-005 |
| Epic | [EPIC-010](../roadmap/epic-010/EPIC.md) |
| Backlog item | [E10-005](../roadmap/epic-010/BACKLOG.md#e10-005--orchestrate-one-coherent-development-planning-request) |
| Selected snapshot | [E10-001](COMPANION-DEVELOPMENT-SNAPSHOT.md) |
| Objective and gap Domain | [E10-002](COMPANION-DEVELOPMENT-OBJECTIVE-GAP-DOMAIN.md) |
| Opportunity registry | [E10-003](COMPANION-DEVELOPMENT-OPPORTUNITY-REGISTRY.md) |
| Gap-only planner | [E10-004](COMPANION-DEVELOPMENT-GAP-ONLY-PLAN.md) |

## Purpose

`PlanCompanionDevelopment` is the single Application orchestration path for the
Epic 10 first vertical. It reads or reuses exactly one selected-companion
snapshot, resolves rules only after that snapshot's source version is known,
builds the minimal baseline, evaluates one objective gap, resolves the exact
empty opportunity registry, invokes the bounded Domain planner, and returns one
typed immutable result.

The workflow adds no GameData getter, archive open, source fallback,
observation replacement, persistence, or action. The existing E10-001 reader
remains the only configured-save read path.

## Request boundary

`CompanionDevelopmentPlanningRequest` binds:

- one positive stable `CandidateIdentity`;
- the approved candidate-source rule identity and version;
- one objective identity, semantic version, martial discipline identity, and
  explicit signed `Int16` minimum;
- one opportunity-registry identity and semantic version;
- all opportunity, phase, step, combination, alternative, and elapsed bounds;
  and
- one optional semantically different comparison objective.

`CurrentGapOnly` supplies only the current verified rule identities and zero
count bounds. Display names, shortlist rows, localized discipline labels, API
defaults, paths, raw values, or request ordering cannot choose a source,
objective, or registry.

An unapproved candidate-source identity/version returns `InvalidRequest` before
any source read. Unsupported objective identities, versions, domains, or
discipline indices are resolved only after a successful snapshot establishes
the source version.

## Read and reuse paths

`ExecuteAsync` calls `IReadCompanionDevelopmentSnapshot.ExecuteAsync` at most
once. It passes only the selected stable identity; the existing reader owns the
single underlying immutable candidate-snapshot read.

`ExecuteFromSnapshot` accepts one already-produced immutable E10-001 result and
performs no source call. The workflow verifies that the selected identity in a
successful reused snapshot matches the request.

Read and reuse work counts differ, but the semantic result fingerprint does
not. Repeating either path with the same request and snapshot produces the same
plan and Application result identity.

## Resolution order

For a successful snapshot the workflow performs these operations in order:

1. verify selected character and cancellation;
2. resolve the primary objective against the known snapshot source versions;
3. resolve an optional comparison objective against the same versions;
4. resolve the requested opportunity registry against the complete immutable
   `CandidateProfileSourceVersions`;
5. build a baseline containing only the objective target facts;
6. evaluate exactly one gap per target;
7. build the bounded Domain plan; and
8. add stable diagnostics without changing the authoritative plan outcome.

The baseline retains the exact original `CandidateProfileFact` reference for
the target capability. It copies no unrelated age, location, feature, skill,
equipment, or other current field. Missing remains missing.

The registry is never selected before source versions are known. A stale or
foreign registry identity/version returns `StaleRegistry`; an unsupported
source version returns `UnsupportedSourceVersion` without an old-rule fallback.

## Typed result states

Source and resolution failures carry no plan:

- `InvalidRequest`;
- `CandidateNotFound`;
- `ProfileLimitExceeded`;
- `SaveUnavailable`;
- `UnsupportedObjective`;
- `UnsupportedSourceVersion`;
- `StaleRegistry`;
- `ChangedRevision`;
- `SourceFailure`; and
- early `Cancelled`.

When a coherent Domain plan exists, the Application status preserves its
authoritative outcome:

- satisfied or gap-reported plans are `Complete`;
- manual or incomplete plans are `EvidenceIncomplete`;
- blocked, stale, unsupported, conflict, bounded, and cancelled plans retain
  corresponding typed statuses.

The first production vertical reaches satisfied, gap-reported, incomplete,
stale, conflict, unsupported, bounded, or cancellation states. No verified
opportunity exists, so blocked/manual/actionable production states and
observation replacement remain unreachable rather than fabricated.

## Coherence and identity

The returned Domain plan proves that baseline, gap analysis, registry,
opportunity enumeration, comparison, phases, alternatives, coverage, and
source versions are coherent. The Application result fingerprint includes:

- the complete typed request fingerprint;
- Application and snapshot-read states;
- the authoritative Domain plan fingerprint or one stable failure identity;
  and
- canonical stable diagnostics.

It excludes read-versus-reuse work counts, elapsed diagnostics, capture time,
paths, display values, exception text, raw source payloads, and mutable source
objects.

## Diagnostics and work counts

`CompanionDevelopmentPlanningWorkCounts` discloses:

- snapshot reads and reuses;
- objective and registry resolutions;
- baseline constructions and gap evaluations;
- opportunity evaluations and searches; and
- selected phases and alternatives.

At most one of snapshot reads or reuses can be one. Production version 1 has
one primary objective resolution, one registry resolution, one baseline, one
gap, zero opportunity evaluations, at most one empty search, and zero
selections.

Diagnostics contain only stable identity and severity. They can report a
partial snapshot, the empty registry, and the fact that a gap does not prove
reachability. Diagnostic collection runs after the Domain plan is established;
an unexpected diagnostic failure is contained and cannot replace the plan
status or payload.

## Cancellation and safety

Cancellation is checked before reading, after reading, between rule
resolutions, during baseline projection, during registry resolution, and
through Domain planning. Cancellation before or during a source call becomes a
typed result with correct read work count and no exception detail.

The workflow stores only its immutable reader, baseline-builder, and clock
dependencies. It stores no selected companion, snapshot, request, objective,
preference, observation, plan, diagnostic, or outcome between executions.

Architecture tests prove the one-call shape, post-snapshot resolution order,
immutable path-free contracts, lack of workflow state, and absence of
filesystem, network, process, reflection, raw GameData, command, input,
persistence, or mutation surfaces.

## Verification

Verification on 2026-08-25 produced:

- one-read/reuse coherence, resolution order, baseline projection, all
  production result families, bounds, cancellation, work counts, diagnostics,
  comparison, and repeatability: **23 passed**;
- focused planning architecture safety: **2 passed**;
- complete Application regression project: **280 passed**; and
- complete architecture regression project: **123 passed**.

There were no failures, errors, skips, or not-run tests. Release configuration
was used for architecture verification so the user's running Debug API process
was not disturbed.

Verification commands:

```powershell
dotnet build .\tests\TaiWu.Application.UnitTests\TaiWu.Application.UnitTests.csproj `
  -c Release --no-restore

.\tests\TaiWu.Application.UnitTests\bin\Release\net10.0\TaiWu.Application.UnitTests.exe `
  -class "TaiWu.Application.UnitTests.CompanionDevelopment.PlanCompanionDevelopmentTests"

.\tests\TaiWu.Architecture.Tests\bin\Release\net10.0\TaiWu.Architecture.Tests.exe `
  -class "TaiWu.Architecture.Tests.CompanionDevelopmentPlanningSafetyTests"
```
