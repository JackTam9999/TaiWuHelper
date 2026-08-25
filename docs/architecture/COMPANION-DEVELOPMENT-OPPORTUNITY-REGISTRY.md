# Companion-development opportunity registry

| Field | Value |
|---|---|
| Status | Implemented for E10-003 |
| Epic | [EPIC-010](../roadmap/epic-010/EPIC.md) |
| Backlog item | [E10-003](../roadmap/epic-010/BACKLOG.md#e10-003--register-versioned-development-opportunities-and-requirements) |
| Evidence gate | [E10-000](../scenarios/E10-000-companion-development-evidence.md) |
| Objective and gap Domain | [E10-002](COMPANION-DEVELOPMENT-OBJECTIVE-GAP-DOMAIN.md) |

## Decision

The version-1 production registry is deliberately empty. E10-000 found no
training, study, equipment, teaching, village-role, building/book, feature,
transfer, inheritance, or other proposal with independently verified effect,
requirements, current availability, cost, timing, and exact-version evidence.

`VerifiedCompanionDevelopmentOpportunityRegistry.ResolveCurrent` is the
production resolution path. For the exact supported snapshot versions it
returns registry identity `COMPANION_DEVELOPMENT_OPPORTUNITIES`, semantic
version `1`, candidate limit `0`, zero opportunity definitions, and the typed
`NO_VERIFIED_DEVELOPMENT_OPPORTUNITY` limitation. Every typed opportunity-kind
lookup therefore returns `Unsupported` with evidence rather than an empty
success that could be mistaken for current unavailability.

A future non-empty production registry requires a new evidence-gate version
and code review. The general contracts and sanitized unit fixtures model how
such an entry must be validated, but those fixtures are not production
opportunities.

## Opportunity definition boundary

A definition contains all of the following before it can enter a registry:

- stable invariant identity and semantic version;
- typed opportunity kind and exact supported source versions;
- one typed verified contribution with non-empty evidence;
- one or more typed requirement rules with non-empty evidence;
- definition-level evidence; and
- an explicit limitation.

Numeric contributions must be positive. Categorical contributions retain a
stable value identity. Every contribution must carry a
`ReachabilityUnknown` limitation: a verified effect shape cannot promise that
the selected companion can reach a target or that execution will succeed.

Opportunity identities, registry identities, requirement subjects, and
required values use invariant token characters. Localized or free-form text
cannot select a rule. Duplicate opportunity or requirement identities,
ambiguous definitions for one kind and capability, unsupported source
versions, empty evidence, contradictory contribution shapes, and out-of-range
bounds are rejected.

## Requirement and gate states

The requirement vocabulary keeps these concepts distinct:

1. ownership;
2. eligibility;
3. access;
4. relationship;
5. book or page state;
6. resources;
7. equipment;
8. qualification;
9. current state;
10. manual confirmation;
11. future prerequisite; and
12. unsupported mechanic.

Each evaluated requirement retains one of `Satisfied`, `Unsatisfied`,
`Unknown`, `Conflicting`, `Unsupported`, or `FuturePrerequisite`. Unresolved
states require a typed limitation. An opportunity evaluation is valid only
when it has exactly one semantically matching gate for every declared rule and
uses an immutable snapshot version supported by the definition.

A definition has no availability property. Only a complete, version-bound set
of current gate evaluations can produce an evaluation state. Requirements are
combined by deterministic hard-gate precedence; there is no score, fallback,
or contribution-based override.

## Exact-version resolution

Registry resolution receives a typed registry identity, semantic version, and
the complete `CandidateProfileSourceVersions` from one immutable snapshot.

- exact registry and supported source versions produce `Resolved`;
- a foreign or stale registry identity/version produces
  `RegistryVersionUnsupported`; and
- a GameData, profile-mapping, discipline-catalog, or fingerprint-schema
  mismatch produces `SourceVersionUnsupported`.

The registry and resolution fingerprints include the full snapshot versions,
including the save revision. Two save revisions therefore cannot share a
semantic registry resolution identity even though the same verified rule set
supports both. No API default, localized label, path, or raw source value enters
resolution.

## Bounded candidate enumeration

Registry definitions are copied to immutable arrays, validated, and sorted by
ordinal stable keys. Enumeration:

- checks cancellation before work, at 32-definition batches, and before return;
- examines no more than the immutable registry collection;
- returns at most the declared candidate limit, with an absolute limit of 256;
- retains a typed omission for every objective mismatch or definition skipped
  at the bound; and
- returns `CompleteEmpty` plus `NoAuthorizedOpportunity` for production version
  1.

The production counts are therefore fixed at zero examined opportunities, zero
candidates, and zero actionable definitions. A known definition returned by a
future registry would still be definition-only until separately evaluated
against current evidence.

## Fingerprints

Canonical fingerprints cover registry and definition versions, snapshot source
versions, contribution semantics, requirement rules, evidence, limitations,
gate states, candidate bounds, canonical candidates, and typed omissions. They
exclude labels, translations, request order, timestamps, elapsed time, paths,
process state, and raw GameData.

## Safety boundary

The implementation is pure `TaiWu.Domain` code. It performs no source read,
runtime inspection, reflection, filesystem or network access, process access,
input, game command, persistence, mutation, training, teaching, equipment,
assignment, transfer, or inheritance action.

An architecture test scans the production source for those forbidden surfaces
and asserts that the verified factory contains both `opportunities: []` and
`candidateLimit: 0`. The existing namespace-wide immutability and dependency
test also covers all new public contracts.

## Verification

Verification on 2026-08-25 produced:

- opportunity definitions, all six gate states, every unverified production
  kind, registry resolution, stale/source versions, snapshot binding,
  cancellation, validation, ordering, bounds, omissions, and fingerprints:
  **18 passed**;
- companion-development Domain safety: **2 passed**;
- complete Domain regression project: **797 passed**; and
- complete architecture regression project: **120 passed**.

There were no failures, errors, skips, or not-run tests. Release configuration
was used for architecture verification so the user's running Debug API process
was not disturbed.

Verification commands:

```powershell
dotnet build .\tests\TaiWu.Domain.UnitTests\TaiWu.Domain.UnitTests.csproj `
  -c Release --no-restore

.\tests\TaiWu.Domain.UnitTests\bin\Release\net10.0\TaiWu.Domain.UnitTests.exe `
  -class "TaiWu.Domain.UnitTests.CompanionDevelopment.CompanionDevelopmentOpportunityTests"

.\tests\TaiWu.Domain.UnitTests\bin\Release\net10.0\TaiWu.Domain.UnitTests.exe `
  -class "TaiWu.Domain.UnitTests.CompanionDevelopment.CompanionDevelopmentOpportunityRegistryTests"

.\tests\TaiWu.Architecture.Tests\bin\Release\net10.0\TaiWu.Architecture.Tests.exe `
  -class "TaiWu.Architecture.Tests.CompanionDevelopmentDomainSafetyTests"
```
