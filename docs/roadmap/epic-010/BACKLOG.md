# Epic 10 backlog: Evidence-aware companion development planner

This backlog implements [EPIC-010](./EPIC.md) while preserving the permanent
safety boundary in
[ADR-0001](../../architecture/ADR-0001-absolute-game-non-interference.md).

## Conventions

### Priority

- **P0:** Required to avoid speculative or unsafe development advice.
- **P1:** Required for Epic 10 completion.
- **P2:** Valuable follow-up that may move to a later epic.

### Estimate

- **S:** One focused change.
- **M:** Several related classes and tests.
- **L:** A cross-layer slice that should be split if it cannot remain
  reviewable.

### Status

- **Planned:** Scope is defined but implementation has not started.
- **In progress:** Implementation or evidence collection is underway.
- **Blocked:** A documented external fact or product decision is required.
- **Complete:** Acceptance criteria and required evidence are present.

### Definition of done

Every completed item must:

- preserve Clean Architecture dependency direction;
- include xUnit v3 tests at the appropriate layers;
- bind all decisive facts to one immutable source revision and exact source
  version;
- use stable character, objective, capability, opportunity, and rule identities
  rather than localized names or raw descriptions;
- keep current facts, target facts, opportunity mechanics, and current
  opportunity availability as separate claims;
- retain missing, stale, conflicting, unsupported, and future facts as typed
  states rather than zero, false, satisfied, free, or current defaults;
- require verified hard prerequisites before preference, score, or marginal
  benefit;
- remain deterministic, cancellable, bounded, and explicit about incomplete
  evaluation or search;
- preserve provenance, versions, limitations, omissions, conflicts, and stable
  semantic fingerprints;
- expose concise English and Traditional Chinese output without relying on
  color, hover text, or a wide-only table;
- leave every save, game file, configuration value, helper catalogue, running
  process, runtime memory location, and in-game state unchanged;
- introduce no recruitment, training, teaching, equipment, assignment,
  screenshot, upload, OCR, process-access, persistence, automation,
  input-control, or mutation capability;
- update architecture, API, UI, localization, testing, scenario, review, and
  roadmap evidence where the contract changes; and
- record the relevant verification command and result.

## Delivery order

| Order | Slice | Outcome |
|---:|---|---|
| 0 | Evidence and boundary | The smallest trustworthy objective and opportunity source are authorized before code changes |
| 1 | Selected-companion snapshot | One immutable versioned baseline supports development planning |
| 2 | Objective and gap Domain | Current, target, gap, conflict, and identity semantics are immutable |
| 3 | Opportunity registry | Verified development mechanics and hard requirements are versioned |
| 4 | Phased planner | Eligible opportunities become a bounded ordered manual plan |
| 5 | Application orchestration | One coherent read/evaluate/plan workflow is exposed |
| 6 | API | Safe typed request, response, validation, and failure mapping are delivered |
| 7 | UI | One bilingual accessible development surface explains the plan |
| 8 | Verification and completion | Representative evidence, safety, determinism, and reviews close the epic |

## Slice 0: Evidence and boundary

### E10-000 — Freeze the selected-companion development evidence boundary

**Status:** Completed

**Priority:** P0

**Estimate:** L

**Dependencies:** Epic 2 character atlas; Epic 3 provenance semantics; Epic 6
companion finder and succession-readiness precursor; Epic 7 approved village
candidate source; ADR-0001

Record the smallest source set that can support a truthful current-to-target
development result. Verify current capability fields and independently decide
whether at least one development opportunity can be interpreted for the exact
supported GameData version. This slice authorizes or narrows every later slice.

#### Acceptance criteria

- [x] The existing companion identity, membership, eligibility, profile,
      enrichment, role, shortlist, comparison, and candidate-source contracts
      are traced before any new model is proposed.
- [x] `SUCCESSION_CANDIDATE_READINESS` is documented as complete saved-base
      capability breadth minus exact current age, including its precise
      limitation and every claim it cannot support.
- [x] Save, installed GameData, language resources, helper catalogue, verified
      rules, and manual observations are inventoried separately with version,
      provenance, freshness, and read-only access boundaries.
- [x] Current saved-base aptitude, learned progress, equipment, features,
      membership, location, relationship, age, resources, books/pages,
      teaching, training, transfer, inheritance, and live modifier fields are
      each classified as available, unavailable, conflicting, unsupported, or
      out of scope.
- [x] At least one proposed objective is represented with stable IDs, typed
      target capabilities, evidence, and source version; localized labels are
      display-only.
- [x] Every proposed development opportunity records the exact effect,
      requirements, availability source, cost/resource source, timing or phase
      boundary, and evidence needed to make it actionable.
- [x] A raw effect description, localized name, apparent ID relationship,
      community memory, or historical mechanic is explicitly insufficient to
      authorize an opportunity.
- [x] Missing opportunity availability is distinguished from confirmed
      absence, unmet prerequisites, unsupported mechanics, and future state.
- [x] The evidence decides whether the first vertical is an actionable plan or
      a gap-only result; unsupported opportunity types are removed rather than
      simulated.
- [x] Inheritance and succession remain non-actionable unless source/recipient
      eligibility, transferable content, timing, requirements, and verified
      effects are all independently established.
- [x] Numeric limits are proposed for source reads, capabilities, objectives,
      opportunities, phases, steps, combinations, elapsed time, and result
      alternatives.
- [x] A sanitized golden fixture and one guarded current-source scenario can
      exercise satisfied, positive-gap, unknown, conflicting, and unsupported
      states without copying proprietary raw content; the evidence gate removes
      the unverified actionable state from the first vertical.
- [x] Before/after hashes are planned for every representative save, GameData,
      language, helper catalogue, cache, configuration, and fixture source.
- [x] The evidence report either authorizes E10-001 through E10-008 or narrows
      their contracts and acceptance criteria before implementation starts.

#### Evidence

- Recorded: `docs/scenarios/E10-000-companion-development-evidence.md`.
- Recorded: `docs/scenarios/evidence/E10-000-companion-development-metadata.json`.
- Recorded: `docs/architecture/COMPANION-DEVELOPMENT-EVIDENCE-BOUNDARY.md`.

#### Evidence-gate decision and backlog narrowing

E10-000 selects a gap-only first vertical. The production opportunity registry
contains zero entries because no inspected proposal has independently verified
effect, requirements, current availability, cost, timing, and exact-version
evidence. The following decisions override action-oriented acceptance wording
in E10-001 through E10-008 for this first vertical:

| Slice | Narrowed first-vertical contract |
|---|---|
| E10-001 | Read or reuse one selected profile from the existing immutable candidate snapshot; add no unverified current fields |
| E10-002 | Model `MARTIAL_BASE_APTITUDE_TARGET/v1` and typed current-versus-target gap states; target does not imply reachability |
| E10-003 | Resolve an exact-version empty production registry and typed unsupported opportunity evidence; admit no candidate opportunity |
| E10-004 | Return satisfied, gap-reported, incomplete, stale, conflict, or unsupported outcomes with zero phases, steps, combinations, and alternatives; `PlanAvailable` is unreachable |
| E10-005 | Orchestrate one snapshot, one selected identity, one objective, one gap, and the empty registry coherently |
| E10-006 | Expose baseline, objective, gap, bounds, empty phases/steps, and stable limitations; expose no action route |
| E10-007 | Present a bilingual accessible gap report and evidence limitations rather than an actionable next phase |
| E10-008 | Replace the planned actionable fixture with positive-gap and unknown-opportunity fixtures that prove no step is fabricated |

The detailed replacement states, limits, fixtures, and hash plan are normative
in the recorded evidence and architecture documents above. A non-empty
opportunity registry requires a new evidence-gate version before implementation.

## Slice 1: Selected-companion snapshot

### E10-001 — Read one immutable development baseline

**Status:** Completed

**Priority:** P0

**Estimate:** L

**Dependencies:** E10-000

Read or reuse one selected companion from an approved candidate source and
produce the exact current facts authorized by the evidence gate. The snapshot
must be coherent, batched, repeatable, cancellable, and discarded if any
guarded source changes during the read.

#### Acceptance criteria

- [x] The request identifies one selected character through a stable identity
      already authorized by Epic 6 or Epic 7; display text is not identity.
- [x] One read returns source versions, source fingerprint, capture time,
      candidate-source identity, current capability facts, provenance,
      omissions, warnings, and conflicts.
- [x] Existing candidate facts are reused or projected rather than duplicated
      with different availability semantics.
- [x] New current facts appear only when E10-000 authorizes their source and
      interpretation for the exact version.
- [x] Saved-base, live-modified, derived, observed, verified-rule, and unknown
      facts remain distinguishable.
- [x] Missing fields remain unavailable and do not become zero or confirmed
      absence.
- [x] Character, candidate-source, save revision, GameData version, catalogue
      version, and rule version remain coherent in one semantic identity.
- [x] Cancellation can stop before the first source read and between bounded
      batches.
- [x] A source change during the read discards the whole snapshot and does not
      return a mixed revision.
- [x] Mapping excludes machine paths, raw archive objects, proprietary payloads,
      and unnecessary source content.
- [x] Unit tests cover canonical ordering, immutability, validation, missing
      fields, conflicts, cancellation, and source-change discard.
- [x] Guarded integration tests prove one batched read, deterministic repetition,
      bounded performance, and unchanged source hashes.

#### Evidence

- Recorded: `docs/architecture/COMPANION-DEVELOPMENT-SNAPSHOT.md`.
- Recorded: `tests/TaiWu.Application.UnitTests/CompanionDevelopment/CompanionDevelopmentSnapshotTests.cs`.
- Recorded: `tests/TaiWu.Architecture.Tests/CompanionDevelopmentSnapshotSafetyTests.cs`.
- Recorded guarded current-source scenario in
  `tests/TaiWu.Infrastructure.IntegrationTests/CompanionCandidateSnapshotIntegrationTests.cs`.

## Slice 2: Objective and gap Domain

### E10-002 — Model development objectives, baselines, gaps, and conflicts

**Status:** Completed

**Priority:** P0

**Estimate:** L

**Dependencies:** E10-000; E10-001 contracts

Define immutable Domain contracts that compare one current baseline with one
versioned development objective without assuming the target is reachable.

#### Acceptance criteria

- [x] A development objective has stable identity, semantic version, supported
      source versions, target capabilities, hard prerequisites, optional
      preferences, evidence, and limitations.
- [x] A baseline references one selected-companion snapshot identity and copies
      only the typed facts required by the Domain.
- [x] A capability target distinguishes exact, minimum, range, categorical, and
      unsupported target semantics where evidence requires them.
- [x] A gap distinguishes satisfied, positive gap, unavailable current fact,
      conflicting current fact, unsupported target, and non-comparable states.
- [x] Gap arithmetic uses locale-independent numeric semantics and never treats
      unavailable values as zero.
- [x] Hard prerequisites remain separate from scored or ordered development
      preferences.
- [x] Multiple objectives can expose conflicts in capability, resource, phase,
      or priority without merging their scores.
- [x] Current, target, gap, conflict, evidence, limitation, and source-version
      ordering is canonical and deterministic.
- [x] Fingerprints include every semantic decision and exclude localized labels,
      capture time, elapsed time, and machine paths.
- [x] Invalid enum values, duplicate identities, incoherent versions,
      contradictory targets, empty required evidence, and invalid ranges are
      rejected.
- [x] Domain contracts depend on no Application, Infrastructure, API, GameData,
      filesystem, process, network, or presentation type.
- [x] Tests cover validation, canonical ordering, fingerprints, unknown versus
      absence, conflict behavior, objective comparison, and bilingual-label
      independence.

#### Evidence

- Recorded: `docs/architecture/COMPANION-DEVELOPMENT-OBJECTIVE-GAP-DOMAIN.md`.
- Recorded: `tests/TaiWu.Domain.UnitTests/CompanionDevelopment/CompanionDevelopmentObjectiveTests.cs`.
- Recorded: `tests/TaiWu.Domain.UnitTests/CompanionDevelopment/CompanionDevelopmentBaselineAndGapTests.cs`.
- Recorded: `tests/TaiWu.Domain.UnitTests/CompanionDevelopment/CompanionDevelopmentObjectiveComparisonTests.cs`.
- Recorded: `tests/TaiWu.Architecture.Tests/CompanionDevelopmentDomainSafetyTests.cs`.

## Slice 3: Verified opportunity registry

### E10-003 — Register versioned development opportunities and requirements

**Status:** Completed

**Priority:** P0

**Estimate:** L

**Dependencies:** E10-000; E10-002

Create the only admission path by which a training, study, equipment, teaching,
or other development mechanic can become an actionable planning opportunity.
The implemented kinds are restricted to those authorized by E10-000.

#### Acceptance criteria

- [x] Every opportunity has stable identity, semantic version, supported source
      versions, verified contribution, requirement rules, evidence, and a
      limitation.
- [x] Opportunity kinds not authorized by E10-000 are absent from the production
      registry or resolve to an explicit unsupported result.
- [x] Requirements distinguish ownership, eligibility, access, relationship,
      books/pages, resources, equipment, qualification, current state, manual
      confirmation, future prerequisite, and unsupported mechanics only where
      the evidence authorizes those concepts.
- [x] Evaluation distinguishes satisfied, unsatisfied, unknown, conflicting,
      unsupported, and future-prerequisite states.
- [x] A known opportunity definition does not imply current availability for a
      selected companion.
- [x] A verified contribution does not imply target reachability or successful
      execution beyond the evidence boundary.
- [x] Opportunity evidence resolves from the immutable snapshot version; no API
      default or localized label selects the registry.
- [x] Duplicate, ambiguous, cross-version, raw-text-only, or evidence-free
      opportunities are rejected.
- [x] Candidate enumeration is bounded, canonical, deterministic, cancellable,
      and explicit about omissions.
- [x] Tests cover each authorized opportunity and every gate state, plus
      unsupported kinds, stale versions, conflicting evidence, ordering, and
      fingerprint stability.
- [x] Architecture tests forbid runtime inspection, game commands, input,
      mutation, persistence, and raw GameData leakage.

#### Evidence

- Recorded: `docs/architecture/COMPANION-DEVELOPMENT-OPPORTUNITY-REGISTRY.md`.
- Recorded sanitized fixtures: `tests/TaiWu.Domain.UnitTests/CompanionDevelopment/CompanionDevelopmentOpportunityTests.cs`.
- Recorded production registry tests: `tests/TaiWu.Domain.UnitTests/CompanionDevelopment/CompanionDevelopmentOpportunityRegistryTests.cs`.
- Recorded safety coverage: `tests/TaiWu.Architecture.Tests/CompanionDevelopmentDomainSafetyTests.cs`.

## Slice 4: Phased development planner

### E10-004 — Build a deterministic bounded phased plan

**Status:** Completed

**Priority:** P0

**Estimate:** L

**Dependencies:** E10-002; E10-003

Select and order hard-feasible opportunities against one objective. Produce
only the next verified phase and later phases whose prerequisites can be
represented honestly; retain rejected, unknown, conflicting, and alternative
opportunities with concise reasons.

#### Acceptance criteria

- [x] The planner evaluates hard requirements before preference, score,
      contribution, change count, or presentation order.
- [x] A target gap alone never generates a step without an admitted verified
      opportunity.
- [x] The plan distinguishes already satisfied, plan available, manual
      confirmation required, evidence incomplete, blocked, unsupported,
      conflict, bounded, and cancelled outcomes.
- [x] The next phase contains only currently verified or explicitly manually
      confirmable steps.
- [x] A later phase names every prerequisite and re-read checkpoint; it is not
      reported as currently executable.
- [x] Step explanations identify the target gap, verified contribution, hard
      requirements, decisive evidence, limitation, and expected checkpoint.
- [x] Alternatives remain objective-local and explain why they rank below the
      selected step without claiming global optimality after truncation.
- [x] Multiple-objective comparison exposes incompatible priorities and shared
      unknowns without synthesizing one universal plan.
- [x] Numeric limits cover opportunities, phases, steps, explored combinations,
      retained alternatives, elapsed time, and cancellation.
- [x] Search coverage and every reached bound are included in the result.
- [x] Canonical ordering and tie-breaks use semantic stable keys only.
- [x] Stable repeated input produces identical selected phases, alternatives,
      reasons, coverage, and semantic fingerprint apart from explicitly
      excluded elapsed fields.
- [x] Tests cover satisfied, actionable, manual, unknown, blocked, unsupported,
      conflict, bounded, cancellation, stale version, and repeatability cases.

#### Evidence

- Recorded: `docs/architecture/COMPANION-DEVELOPMENT-GAP-ONLY-PLAN.md`.
- Recorded golden Domain scenarios: `tests/TaiWu.Domain.UnitTests/CompanionDevelopment/CompanionDevelopmentPlannerTests.cs`.
- Recorded safety coverage: `tests/TaiWu.Architecture.Tests/CompanionDevelopmentDomainSafetyTests.cs`.

## Slice 5: Application orchestration

### E10-005 — Orchestrate one coherent development-planning request

**Status:** Completed

**Priority:** P1

**Estimate:** L

**Dependencies:** E10-001 through E10-004

Implement one Application workflow that reads the selected companion once,
resolves the exact objective and opportunity registry, evaluates gaps, builds
the plan, and returns typed diagnostics without cross-revision work.

#### Acceptance criteria

- [x] One request binds selected character identity, approved candidate source,
      objective identity/version, bounds, and optional comparison objective.
- [x] Exactly one immutable selected-companion snapshot is read or reused per
      execution.
- [x] Objective and opportunity registries resolve only after the snapshot
      source version is known.
- [x] Baseline, gaps, opportunities, phases, alternatives, conflicts, coverage,
      and result identity share coherent versions and fingerprints.
- [x] Unsupported objective, unsupported source version, stale registry,
      changed revision, invalid request, source failure, evidence-incomplete,
      bounded, and cancellation results are typed.
- [x] Cancellation propagates before reading and through opportunity evaluation
      and planning.
- [x] A downstream diagnostic failure cannot overwrite an already established
      authoritative plan result.
- [x] No workflow stores the selected companion, plan, preference, observation,
      or outcome.
- [x] No machine path, raw source payload, proprietary content, exception text,
      or mutable source type reaches the result.
- [x] Work counts disclose snapshot reads, rule resolutions, gap evaluations,
      opportunity evaluations, searches, and selections.
- [x] Repeated execution over the same snapshot and request produces stable
      semantic output.
- [x] Application tests cover every result state, one-read coherence, version
      selection, observation replacement if authorized, bounds, cancellation,
      and repeatability.

#### Evidence

- Recorded: `docs/architecture/COMPANION-DEVELOPMENT-APPLICATION-WORKFLOW.md`.
- Recorded workflow tests: `tests/TaiWu.Application.UnitTests/CompanionDevelopment/PlanCompanionDevelopmentTests.cs`.
- Recorded safety coverage: `tests/TaiWu.Architecture.Tests/CompanionDevelopmentPlanningSafetyTests.cs`.

## Slice 6: API

### E10-006 — Expose typed read-only development-planning contracts

**Status:** Completed

**Priority:** P1

**Estimate:** M

**Dependencies:** E10-005

Expose the workflow through API-owned request and response contracts with safe
validation, named enums, bilingual reason keys, and loopback-only read semantics.

#### Acceptance criteria

- [x] The request carries stable character, candidate-source, objective, bounds,
      and optional comparison-objective values without accepting a filesystem
      path, raw save payload, screenshot, upload, or command.
- [x] The response maps baseline summary, objective, gaps, readiness,
      opportunities, phases, steps, alternatives, conflicts, evidence,
      limitations, bounds, coverage, work counts, and fingerprints.
- [x] API contracts are owned by the API layer and do not serialize Domain,
      Application source, Infrastructure, GameData, or filesystem types.
- [x] JSON enums use named tokens and reject numeric values.
- [x] Invalid input returns safe stable problem codes without leaking internal
      limits, paths, exception text, or source details.
- [x] Unsupported version/objective, changed revision, source failure,
      evidence-incomplete, bounded, and cancelled outcomes map distinctly.
- [x] Missing evidence and confirmed absence remain different typed and
      localized states.
- [x] Repeated identical semantic input serializes byte-stably apart from
      explicitly excluded timing fields.
- [x] Existing companion-finder contracts remain compatible.
- [x] No route or request can recruit, train, teach, equip, move, assign,
      persist, control, or modify anything.
- [x] Controller and contract tests cover successful, partial, empty,
      unsupported, invalid, bounded, cancelled, and safe-failure output.

#### Evidence

- Recorded: `docs/architecture/COMPANION-DEVELOPMENT-API.md`.
- Recorded public request and problem fixtures:
  `docs/scenarios/evidence/E10-006-companion-development-request.json` and
  `docs/scenarios/evidence/E10-006-companion-development-invalid-problem.json`.
- Recorded controller and contract coverage:
  `tests/TaiWu.API.UnitTests/Controllers/CompanionDevelopmentControllerTests.cs`.
- Recorded architecture safety:
  `tests/TaiWu.Architecture.Tests/CompanionDevelopmentApiSafetyTests.cs`.

## Slice 7: Core UI

### E10-007 — Present one bilingual accessible development plan

**Status:** Complete

**Priority:** P1

**Estimate:** L

**Dependencies:** E10-006; project UI presentation guidelines

Add one information-only planning surface that starts with selected companion
and objective, then explains the authoritative outcome, current-to-target gaps,
next verified phase, conditional later phases, alternatives, conflicts,
evidence, and refresh checkpoints.

#### Acceptance criteria

- [x] The page selects one approved companion identity and one objective before
      calculation.
- [x] One primary result immediately states already satisfied, plan available,
      manual confirmation required, evidence incomplete, blocked, unsupported,
      conflict, bounded, or cancelled status.
- [x] Current, target, and gap values are visually and semantically distinct.
- [x] The next phase is separated from conditional later phases and names its
      manual checks and refresh checkpoint.
- [x] Every step exposes its verified contribution, prerequisites, evidence,
      limitation, and affected gap without relying on hover text.
- [x] Rejected or unresolved opportunities remain available through concise
      native disclosures without competing with the primary plan.
- [x] Multiple-objective conflicts are explicit and never presented as one
      universal score.
- [x] Succession-readiness displays its bounded formula and cannot be labelled
      remaining lifespan, inheritance eligibility, or future potential.
- [x] English and Traditional Chinese expose the same facts, order, states,
      actions, evidence, and limitations without raw enum tokens.
- [x] Keyboard order, focus recovery, polite live announcements, native
      disclosure, reduced motion, and visible focus meet existing guidelines.
- [x] Wide, 959-pixel container, and 390-pixel viewport layouts use one semantic
      DOM without horizontal dependence.
- [x] Copy and print retain the objective, gaps, phases, steps, alternatives,
      conflicts, evidence, limitations, bounds, and refresh checkpoints.
- [x] Loading, empty, stale, changed-revision, validation, source-failure,
      unsupported, evidence-incomplete, bounded, and cancellation states are
      readable and actionable.
- [x] No button or wording implies that the helper can train, teach, equip,
      recruit, assign, or apply the plan.
- [x] Component, rendering, localization, accessibility, architecture, and real
      browser tests cover the full state matrix in both languages.

#### Evidence

- Recorded presentation contract:
  `docs/architecture/COMPANION-DEVELOPMENT-PRESENTATION.md`.
- Recorded bilingual live browser review:
  `docs/reviews/E10-007-companion-development-ui.md`.
- Recorded mapper and rendering coverage:
  `tests/TaiWu.API.UnitTests/Presentation/CompanionDevelopmentViewModelMapperTests.cs`
  and `CompanionDevelopmentRenderingTests.cs`.
- Recorded architecture safety:
  `tests/TaiWu.Architecture.Tests/CompanionDevelopmentPresentationSafetyTests.cs`.
- Release verification passed 504 API/Presentation tests and 132 architecture
  tests; live 959-pixel and 390-pixel document widths matched their content
  viewports in English and Traditional Chinese.
- The complete Release solution build passed with zero warnings and zero
  errors.

## Slice 8: Verification and completion

### E10-008 — Verify the golden vertical and close Epic 10

**Status:** In progress — technical verification complete; independent review
and product-owner decision pending

**Priority:** P1

**Estimate:** L

**Dependencies:** E10-000 through E10-007

Run the complete automated and representative matrix. Demonstrate that one
selected companion and objective produce an honest deterministic result, that
every actionable step has version-matched evidence, and that unavailable or
unsupported development mechanics never become optimistic advice.

#### Acceptance criteria

- [x] Domain tests cover contracts, validation, canonical ordering,
      fingerprints, gap states, opportunity gates, plan states, conflicts,
      phases, alternatives, bounds, and cancellation.
- [x] Application tests cover one-snapshot coherence, version resolution,
      satisfied, actionable, manual, incomplete, blocked, unsupported,
      conflict, bounded, cancellation, replacement, and repeatability paths.
- [x] Infrastructure tests prove guarded read-only access, source-change
      discard, batched projection, bounded performance, and no new write path.
- [x] API tests cover schema compatibility, mapping, bilingual reason keys,
      safe validation/failures, byte stability, and no machine paths or raw
      proprietary payloads.
- [x] Component and browser tests cover every required state, keyboard flow,
      focus recovery, live announcements, responsive layout, copy, and print.
- [x] Architecture tests forbid game/process control, mutable source types,
      screenshot/OCR/upload paths, persistence, and reversed dependencies.
- [x] The golden fixture pins one exact baseline, objective, capability gaps,
      opportunity registry, hard-gate evaluations, selected next phase,
      conditional phase, alternative, refresh checkpoint, and fingerprint.
- [x] A satisfied fixture returns no unnecessary development step.
- [x] A missing-current-fact fixture retains an unknown gap and does not compute
      from zero.
- [x] A known opportunity with unknown current availability is not promoted to
      available.
- [x] An unmet hard prerequisite cannot be outweighed by contribution or
      preference.
- [x] An unsupported inheritance or training mechanic produces an explicit
      unsupported/evidence-incomplete result and no actionable step.
- [x] A multiple-objective fixture produces deterministic typed conflicts rather
      than an averaged universal build.
- [x] Deliberate bounds and cancellation expose truthful coverage without
      global-optimum language.
- [x] Historical/current or supported/unsupported version fixtures resolve
      different registries or typed unsupported results as appropriate.
- [x] Stable repeated input produces byte-stable semantic output apart from
      explicitly excluded capture and elapsed fields.
- [x] Before/after hashes prove saves, game files, catalogues, caches,
      configuration, and fixtures remain unchanged during representative runs.
- [x] Performance evidence records cold/warm timings, source reads, capability
      counts, opportunity counts, pruning counts, combinations, bounds, and
      cancellation behavior.
- [x] A bilingual manual review confirms that one primary result explains the
      current state, target, next phase, conditional phases, conflicts,
      evidence, and limitations without implying automation or prediction.
- [ ] An independent review finds no remaining P0 or P1 correctness, safety,
      evidence, accessibility, localization, or contract issue.
- [ ] The product owner records the completion decision before Epic 10 changes
      from Planned or In progress to Complete.

#### Evidence

- Recorded sanitized golden fixture:
  `docs/scenarios/evidence/E10-008-companion-development-golden.json` and
  `tests/TaiWu.API.UnitTests/Controllers/CompanionDevelopmentGoldenVerticalTests.cs`.
- Recorded representative scenario and aggregate metadata:
  `docs/scenarios/E10-008-companion-development-golden-vertical.md` and
  `docs/scenarios/evidence/E10-008-companion-development-verification-metadata.json`.
- Recorded automated, manual/browser, and implementation closure reviews:
  `docs/reviews/E10-008-automated-verification.md`,
  `E10-008-manual-verification.md`, and
  `E10-008-implementation-closure-audit.md`.
- Release verification passed 1,895 non-opt-in tests plus one explicit guarded
  configured-save integration; the complete Release build passed with zero
  warnings and zero errors.
- Before/after guards reported zero changes across 13 external
  source/configuration/fixture files and 11 integration-resolved save/game/text
  sources. The path sets may overlap; no paths or hashes are committed.
- Independent review and the product-owner completion decision remain pending.

## Backlog completion rule

Epic 10 is complete only when E10-000 through E10-008 are Complete, every P0
and P1 acceptance criterion and evidence artifact is present, the primary UI
shows one authoritative evidence-aware result, representative source hashes
remain unchanged, independent review reports no remaining P0/P1 issue, and the
product owner records the completion decision. If E10-000 authorizes only a
gap report, later slices must be narrowed accordingly before implementation;
the team must not retain planner claims unsupported by the evidence.
