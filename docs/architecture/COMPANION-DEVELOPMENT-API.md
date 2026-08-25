# Companion-development read-only API

| Field | Value |
|---|---|
| Status | Implemented for E10-006 |
| Epic | [EPIC-010](../roadmap/epic-010/EPIC.md) |
| Backlog item | [E10-006](../roadmap/epic-010/BACKLOG.md#e10-006--expose-typed-read-only-development-planning-contracts) |
| Application workflow | [E10-005](COMPANION-DEVELOPMENT-APPLICATION-WORKFLOW.md) |

## Boundary

`POST /api/companion-development/plan` is the only companion-development API
route. The process remains bound through `ListenLocalhost(5056)`. The endpoint
accepts stable character, source-rule, objective, registry, comparison, bound,
and language values. It accepts no path, source archive, save payload,
screenshot, upload, command, or mutable runtime handle.

The controller invokes `IPlanCompanionDevelopment.ExecuteAsync` once and maps
the returned immutable result once. It cannot recruit, train, teach, equip,
move, assign, persist, control, or modify a character. Opportunity and phase
records are explanatory output only. Version 1's verified registry is empty,
so its successful production response has no opportunity, phase, step, or
alternative and never claims a reachable development path.

## Request

The API owns every public request type and enum. Numeric enum JSON is rejected;
named tokens such as `Martial`, `English`, and `TraditionalChinese` are
required. Validation rejects unknown enums, invalid discipline indices,
non-positive character identities, unsupported bound ranges, delimiters,
paths, line breaks, invalid invariant registry tokens, and a comparison
objective identical to the primary objective.

The stable public example is
[E10-006-companion-development-request.json](../scenarios/evidence/E10-006-companion-development-request.json).
The request does not choose or disclose the configured save location.

## Response

The API-owned response maps:

- the selected baseline and immutable source versions;
- the resolved objective, target, hard prerequisites, and preferences;
- current evidence, target, typed gap, numeric delta, evidence, and limitations;
- readiness and whether a verified plan exists;
- registered opportunities and gate states;
- phases, steps, reread checkpoints, alternatives, and objective conflicts;
- aggregate evidence and limitations;
- requested bounds, coverage, reached bounds, and elapsed diagnostic;
- orchestration work counts; and
- result, plan, baseline, objective, gap, registry, coverage, and comparison
  fingerprints.

Missing current evidence maps to `Missing` with a null current value. A
confirmed numeric zero maps to `Confirmed` with value `0`; the two states are
never collapsed. English and Traditional Chinese change labels and messages,
not identities, references, ordering, numeric facts, states, or fingerprints.

All public properties and constructor parameters use API types or ordinary
framework primitives/collections. No Domain, Application, Infrastructure,
GameData, filesystem, process, reflection, exception, or raw source type is
serialized.

## HTTP outcomes

| Result | HTTP | Payload |
|---|---:|---|
| Complete coherent result | 200 | Typed planning response |
| Evidence incomplete, blocked, stale, unsupported plan, conflict, bounded, or coherent cancelled plan | 206 | Authoritative typed planning response |
| Invalid request or unsupported candidate-source rule | 400 | Safe `ProblemDetails` |
| Candidate or configured save unavailable | 404 | Safe `ProblemDetails` |
| Cancellation before a coherent plan exists | 408 | Safe `ProblemDetails` |
| Source revision changed | 409 | Safe `ProblemDetails` |
| Profile limit, unsupported objective/source version, or stale registry | 422 | Safe `ProblemDetails` |
| Source read failure or unknown failure | 500 | Safe `ProblemDetails` |

Every problem carries a stable `code` extension and a localized safe detail.
It never copies the reader's source message or exception text. The public
problem fixture is
[E10-006-companion-development-invalid-problem.json](../scenarios/evidence/E10-006-companion-development-invalid-problem.json).

## Determinism and diagnostics

The response preserves Domain and Application fingerprints. Repeated mapping
of the same result serializes byte-identically with the configured JSON
options. `coverage.elapsedMilliseconds` is explicitly diagnostic and excluded
from semantic fingerprints; callers comparing independently executed requests
must exclude that field from byte comparison.

Work counts report source reads/reuses, objective and registry resolution,
baseline and gap work, opportunity evaluation, searches, and retained
selection. They are diagnostic and do not alter the stable semantic result.

## Verification

Verification on 2026-08-25 produced:

- focused controller and contract matrix: **16 passed**;
- focused API architecture safety: **4 passed**;
- complete API regression project, including existing companion finder:
  **484 passed**; and
- complete architecture regression project: **127 passed**.

There were no failures, errors, skips, or not-run tests. Release configuration
was used so the user's running Debug API process was not disturbed.
