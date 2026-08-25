# Companion-development objective and gap Domain

| Field | Value |
|---|---|
| Status | Implemented for E10-002 |
| Epic | [EPIC-010](../roadmap/epic-010/EPIC.md) |
| Backlog item | [E10-002](../roadmap/epic-010/BACKLOG.md#e10-002--model-development-objectives-baselines-gaps-and-conflicts) |
| Evidence gate | [E10-000](../scenarios/E10-000-companion-development-evidence.md) |
| Snapshot input | [E10-001](COMPANION-DEVELOPMENT-SNAPSHOT.md) |

## Purpose

E10-002 provides immutable Domain vocabulary for comparing one selected
companion baseline with one versioned development objective. The implemented
verified objective is deliberately gap-only: it can state how far a confirmed
saved-base martial aptitude is below a requested minimum, but it cannot claim
that the target is reachable or that a development action exists.

The contracts do not train, teach, equip, assign, transfer, mutate, persist, or
read data. Later slices may consume these facts, but cannot use them to bypass
the E10-000 opportunity evidence gate.

## Versioned objective

`CompanionDevelopmentObjective` contains:

- a stable identity and semantic version;
- exact supported GameData, profile-mapping, discipline-catalog, and
  fingerprint-schema versions;
- one or more exact, minimum, range, categorical, or explicitly unsupported
  capability targets;
- hard prerequisites kept separately from optional ordered preferences;
- typed evidence references and limitations; and
- a deterministic SHA-256 semantic fingerprint.

`VerifiedCompanionDevelopmentObjectives.CreateMartialBaseAptitudeTarget`
accepts only one martial discipline identity in the verified 0-through-13
range. It declares a minimum target and the three hard prerequisites for the
approved candidate source, supported source versions, and a confirmed current
fact. It also declares that reachability is unknown, live modifiers are
unavailable, and no development opportunity has been verified.

The general target contract represents all required semantic shapes without
turning categorical or unsupported claims into numbers. A range whose minimum
exceeds its maximum is invalid. Every required evidence collection is
non-empty, and duplicate stable identities are rejected even when the duplicate
objects carry different metadata.

## Minimal baseline

`CompanionDevelopmentBaseline` identifies exactly one selected character and
one E10-001 snapshot fingerprint. It retains the complete typed
`CandidateProfileSourceVersions`, candidate-universe state, source-rule
identity/version, and projection-rule version.

Only the facts needed by the objective are copied into the baseline. Each
`CompanionDevelopmentBaselineFact` retains its exact
`CandidateProfileFieldIdentity`, fact-source kind, and optional original
`CandidateProfileFact`. A missing source fact remains `null`; it is not
manufactured as an incomplete fact or numeric zero.

Configured-save provenance must match the baseline save revision, and installed
GameData provenance must match the baseline GameData version. Duplicate
capabilities, malformed snapshot fingerprints, invalid enum values, and
incoherent provenance are rejected.

## Gap semantics

The analyzer emits exactly one canonical gap per objective target:

| State | Meaning | Numeric gap |
|---|---|---|
| `Satisfied` | Confirmed current value satisfies the target | None |
| `PositiveGap` | Confirmed numeric value is below a comparable lower bound | Positive integer |
| `CurrentUnavailable` | Fact is absent, incomplete, or unsupported | None |
| `CurrentStale` | Only a stale last-observed value exists | None |
| `CurrentConflicting` | Current sources conflict | None |
| `UnsupportedTarget` | Objective or source version does not support comparison | None |
| `NonComparable` | Values cannot be compared without inventing semantics | None |

Only confirmed `Int16` facts participate in arithmetic. Exact targets above the
current value and range/minimum lower bounds can produce positive gaps. Values
above an exact target or above a bounded range are non-comparable because the
gap-only evidence does not authorize downward-development assumptions.
Categorical targets remain non-comparable in this numeric baseline.

All numeric serialization and comparison is locale-independent. Missing,
incomplete, unsupported, stale, conflicting, non-numeric, and categorical data
never enters arithmetic and never becomes zero. A genuinely confirmed zero
remains a real numeric value.

## Objective conflicts

Pairwise objective comparison never merges or recomputes scores. Disjoint
numeric target intervals produce a typed capability conflict. Incompatible
declared preferences for the same subject retain typed resource, phase, or
priority conflicts. Compatible minimum targets and overlapping ranges remain
compatible.

Comparison order is canonical by objective fingerprint. Each conflict
fingerprint preserves the association between an objective and its requirement,
so reversing the caller's input order is stable while swapping semantic
requirements is not. Explicit conflicts must reference the exact compared
objective pair.

## Determinism and safety boundary

Objective, baseline, gap, conflict, evidence, limitation, and source-version
collections are copied to immutable arrays, validated for unique stable
identities, and sorted with ordinal keys. Fingerprints include every typed
semantic choice and version. They exclude display labels, localized text,
language choice, capture or elapsed time, local paths, process state, and raw
source content.

The implementation lives entirely in `TaiWu.Domain` and depends only on
existing companion-candidate Domain contracts and .NET base libraries. An
architecture test rejects outward Application, Infrastructure, API, GameData,
filesystem, process, network, mutation, action, path, label, language, display,
or time surfaces.

## Verification

Verification on 2026-08-25 produced:

- objective, baseline, gap, validation, fingerprint, and conflict coverage:
  **30 passed**;
- companion-development Domain safety: **1 passed**;
- complete Domain regression project: **779 passed**; and
- complete architecture regression project: **119 passed**.

There were no failures, errors, skips, or not-run tests. Release configuration
was used for architecture verification so the user's running Debug API process
was not disturbed.

Verification commands:

```powershell
dotnet build .\tests\TaiWu.Domain.UnitTests\TaiWu.Domain.UnitTests.csproj `
  -c Release --no-restore

.\tests\TaiWu.Domain.UnitTests\bin\Release\net10.0\TaiWu.Domain.UnitTests.exe `
  -namespace "TaiWu.Domain.UnitTests.CompanionDevelopment"

.\tests\TaiWu.Architecture.Tests\bin\Release\net10.0\TaiWu.Architecture.Tests.exe `
  -class "TaiWu.Architecture.Tests.CompanionDevelopmentDomainSafetyTests"
```
