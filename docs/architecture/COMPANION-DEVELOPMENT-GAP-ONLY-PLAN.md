# Companion-development gap-only plan

| Field | Value |
|---|---|
| Status | Implemented for E10-004 |
| Epic | [EPIC-010](../roadmap/epic-010/EPIC.md) |
| Backlog item | [E10-004](../roadmap/epic-010/BACKLOG.md#e10-004--build-a-deterministic-bounded-phased-plan) |
| Evidence gate | [E10-000](../scenarios/E10-000-companion-development-evidence.md) |
| Objective and gap Domain | [E10-002](COMPANION-DEVELOPMENT-OBJECTIVE-GAP-DOMAIN.md) |
| Opportunity registry | [E10-003](COMPANION-DEVELOPMENT-OPPORTUNITY-REGISTRY.md) |

## Decision

The version-1 planner is a gap-only planner. It binds one baseline, objective,
gap analysis, exact-version opportunity registry, optional objective
comparison, bounds, evidence, limitations, and coverage into one immutable
semantic result. It cannot create an actionable phase.

`PlanAvailable` remains in the general outcome vocabulary for a future
evidence-gate version, but `CompanionDevelopmentPlanner` has no branch that
returns it. The verified version-1 registry has zero entries, so a positive gap
returns `GapReported` with zero phases, steps, explored combinations, and
alternatives. A gap never manufactures an opportunity.

## Outcome mapping

| Decisive evidence | Plan outcome | Actionable output |
|---|---|---|
| Every current target is satisfied | `AlreadySatisfied` | None |
| A confirmed comparable positive gap and empty verified registry | `GapReported` | None |
| Missing or incomplete current evidence | `EvidenceIncomplete` | None |
| Stale current evidence | `Stale` | None |
| Conflicting current evidence or objective comparison | `Conflict` | None |
| Unsupported source/target or non-comparable target | `Unsupported` | None |
| A reached numeric or elapsed bound | `Bounded` | None |
| Requested cancellation | `Cancelled` | None |

The general hard-gate evaluator also preserves `Blocked` and
`ManualConfirmationRequired` for sanitized contract scenarios. Those outcomes
still have zero phases in the first vertical. Fully satisfied gates from a
synthetic non-production definition return `Unsupported`, because constructed
test evidence cannot bypass E10-000.

## Hard gates before contribution

For a non-empty future registry, the planner validates and inspects every
ownership, eligibility, access, relationship, book/page, resource, equipment,
qualification, current-state, manual-confirmation, future-prerequisite, or
unsupported gate before candidate enumeration uses a contribution capability.

Hard-gate precedence is deterministic:

1. unsupported;
2. conflicting;
3. unknown current evidence;
4. explicitly manual unknown evidence;
5. unsatisfied or future prerequisite; and
6. satisfied.

No preference, score, contribution amount, change count, localized order, or
presentation order can override a hard gate. The version-1 planner never reads
numeric or categorical contribution values.

## Phase, step, and alternative contracts

General immutable contracts exist so later evidence can be represented without
changing the semantic boundary:

- a step retains its exact target gap, version-bound opportunity evaluation,
  complete hard-gate set, verified contribution, decisive evidence, typed
  limitation, and expected checkpoint;
- an unknown step is valid only when its unknown gates are explicitly manual
  confirmation rules;
- a phase retains canonical ordinal, entry prerequisites, steps, evidence,
  limitation, and a re-read checkpoint;
- a later phase cannot be currently executable and must name a fresh-snapshot
  checkpoint; and
- an alternative retains one objective-local gap, opportunity evaluation,
  stable reason identity, evidence, and limitation.

These contracts are exercised only with sanitized synthetic fixtures in
E10-004. The production planner constructs `phases: []` and `alternatives: []`
unconditionally. It performs no action and makes no global-optimality claim.

## Multiple objectives

An optional pairwise `CompanionDevelopmentObjectiveComparison` must contain the
planned objective. A typed comparison conflict returns `Conflict` and retains
the original comparison; it does not average priorities, merge scores, or
synthesize a universal plan. Without a conflict, planning remains local to the
single primary objective.

## Bounds and coverage

`CompanionDevelopmentPlanBounds` covers:

- opportunity evaluations, absolute maximum 256;
- phases, absolute maximum 32;
- steps, absolute maximum 256;
- explored combinations, absolute maximum 65,536;
- retained alternatives, absolute maximum 256; and
- elapsed time, positive and at most 30 seconds.

`GapOnly()` sets all count bounds to zero and elapsed time to two seconds, as
authorized by E10-000. Coverage discloses registered, examined, and evaluated
opportunities; retained phases, steps, and alternatives; explored
combinations; the first terminator; and every reached bound.

Cancellation is a typed zero-work result when observed before work and remains
checked through gate evaluation and candidate enumeration. A concurrently
cancelled registry enumeration is converted to the same typed plan result.

Actual elapsed time is diagnostic and excluded from semantic fingerprints.
The maximum elapsed bound, terminator, and whether the elapsed bound was
reached remain semantic. Repeated completed execution over identical inputs
therefore has the same coverage and plan fingerprint even when measured
elapsed time differs.

## Coherence and determinism

The planner rejects a baseline, gap analysis, registry, evaluation, or
comparison that does not share the exact relevant fingerprints and immutable
snapshot versions. Opportunity evaluations are unique by stable identity and
must reference definitions from the supplied registry.

Gaps, definitions, evaluations, bounds, evidence, limitations, phases, and
alternatives use typed ordinal stable keys. Capture time, elapsed time, paths,
labels, languages, raw source text, and caller enumeration order are excluded.

The result fingerprint includes the baseline, gap analysis, registry,
opportunity enumeration when performed, optional comparison, outcome, stable
coverage, evidence, limitations, phases, and alternatives.

## Safety boundary

The planner is pure Domain code. It performs no source read, runtime
inspection, command, input, persistence, mutation, training, teaching,
equipment, assignment, transfer, inheritance, or game interaction.

Architecture verification asserts that:

- hard-gate evaluation occurs before contribution-based candidate selection;
- the planner never reads numeric or categorical contribution values;
- no `PlanAvailable` branch exists;
- phase, step, combination, and alternative counts are fixed to zero; and
- constructed phase and alternative collections are empty.

## Verification

Verification on 2026-08-25 produced:

- gap-only outcomes, every hard-gate state, bounds, cancellation, comparison,
  structured future contracts, validation, elapsed diagnostics, and repeated
  fingerprints: **22 passed**;
- companion-development Domain safety: **3 passed**;
- complete Domain regression project: **819 passed**; and
- complete architecture regression project: **121 passed**.

There were no failures, errors, skips, or not-run tests. Release configuration
was used for architecture verification so the user's running Debug API process
was not disturbed.

Verification commands:

```powershell
dotnet build .\tests\TaiWu.Domain.UnitTests\TaiWu.Domain.UnitTests.csproj `
  -c Release --no-restore

.\tests\TaiWu.Domain.UnitTests\bin\Release\net10.0\TaiWu.Domain.UnitTests.exe `
  -class "TaiWu.Domain.UnitTests.CompanionDevelopment.CompanionDevelopmentPlannerTests"

.\tests\TaiWu.Architecture.Tests\bin\Release\net10.0\TaiWu.Architecture.Tests.exe `
  -class "TaiWu.Architecture.Tests.CompanionDevelopmentDomainSafetyTests"
```
