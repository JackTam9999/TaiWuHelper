# Epic 9 backlog: Reference-aware complete loadout recommendation

This backlog implements [EPIC-009](./EPIC.md) while preserving the permanent
safety boundary in
[ADR-0001](../../architecture/ADR-0001-absolute-game-non-interference.md).

## Conventions

### Priority

- **P0:** Required for a trustworthy exact-reference or closest-feasible
  complete loadout.
- **P1:** Required for Epic 9 completion.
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
- use stable skill IDs, normalized practice directions, typed verified effects,
  and version-matched evidence for every mechanical decision;
- treat a full-loadout reference as an objective to validate, never as proof of
  ownership, availability, direction, effect, cost, or feasibility;
- preserve ownership, mastery, breakthrough, direction, raw-effect, backlash,
  active-role, inner-power, weapon, trick, distance, resource, effective-cost,
  category-capacity, and universal-slot hard gates;
- retain missing, stale, unsupported, and conflicting evidence as explicit
  states rather than zero, false, satisfied, or safe defaults;
- solve inner-power choices, derived category capacities, universal allocation,
  and downstream categories as one coherent candidate;
- bind observation, reference, feasibility, selected loadout, tactical plan,
  deviations, comparison, and manual changes to one immutable request snapshot
  and semantic fingerprint;
- keep reference evaluation and candidate search deterministic, cancellable,
  bounded, and explicit about pruning and completeness;
- avoid localized names, category labels, raw descriptions, or apparent
  similarity as mechanical identities or rules;
- expose concise English and Traditional Chinese states without relying on
  color, a wide matrix, or repeated evidence;
- leave every save, game file, configuration value, helper catalogue, running
  process, runtime memory location, and in-game state unchanged;
- introduce no equipment, direction, universal-slot, screenshot, upload, OCR,
  process-access, persistence, automation, input-control, or mutation
  capability;
- update architecture, API, UI, localization, testing, scenario, review, and
  roadmap evidence where the contract changes; and
- record the relevant verification command and result.

## Delivery order

| Order | Slice | Outcome |
|---:|---|---|
| 0 | Evidence and baseline | The observed product gap, reference objective, source precedence, and current-version boundary are pinned before code changes |
| 1 | Complete observation | The UI and API carry all five displayed budgets and universal-slot facts atomically |
| 2 | Reference Domain | Immutable full-loadout reference, feasibility, deviation, and selection semantics are established |
| 3 | Exact feasibility | The requested reference is evaluated through every existing hard gate before generalized search |
| 4 | Coupled search | Inner power, derived capacities, universal allocation, and all categories are searched as one bounded problem |
| 5 | Selection and explanation | Exact reference or closest feasible is selected with typed item and budget deviations |
| 6 | Application and API | One coherent authoritative result replaces parallel recommendation meanings |
| 7 | Core UI | One bilingual accessible complete recommendation explains every necessary change |
| 8 | Verification and completion | Safety, parity, bounds, determinism, and the representative vertical close the epic |

## Slice 0: Evidence and baseline

### E9-000 — Freeze the reference objective and current product gap

**Status:** Complete

**Priority:** P0

**Estimate:** M

**Dependencies:** Epic 4 comparison foundations; Epic 8 tactical planner and
E8-F01 through E8-F07; ADR-0001

Record the smallest evidence set needed to distinguish an intentional tactical
alternative from a product failure to evaluate or explain the complete expert
reference. Pin the current implementation paths, observed budgets, catalogue
facts, player availability limitations, and sanitized reference scenario
before changing public contracts or ranking behavior.

#### Acceptance criteria

- [x] The current UI observation path is shown to omit or preserve each of the
      five displayed `used / cap` values and universal-slot facts explicitly.
- [x] The existing API capability for displayed slot budgets is inventoried so
      it is reused rather than duplicated.
- [x] The tactical selected-loadout and legacy recommendation paths are traced
      from one request to their two current visible presentations.
- [x] The API's historical magic-sound goal selection is traced separately from
      the current-version rule set, and the required snapshot-version registry
      migration is recorded.
- [x] The legacy inner-power ordering factors and Epic 8 tactical-selection
      factors are recorded without labelling either as a defect by itself.
- [x] The exact current search bounds, truncation semantics, and reference
      evaluation behavior are recorded.
- [x] The current admitted tactical-role, equipped-retention, and excluded
      reference-only candidate paths are recorded before the candidate universe
      changes.
- [x] The motivating five-category reference is represented with stable skill
      IDs, normalized directions, static costs, expected use, displayed caps,
      role intent, and provenance; localized names remain display labels only.
- [x] Catalogue manifest version, error state, field availability, and read-only
      query method are recorded without copying proprietary raw content.
- [x] Current player evidence records unavailable Reverse 老君拂塵功 and Reverse
      即身成佛, inner-power backlash, mastery, legendary-cost, and other known
      feasibility boundaries without assuming future availability.
- [x] Clear screen, save, catalogue, GameData, verified rule, and inferred fact
      precedence is explicit, including unresolved conflicts.
- [x] Inner-power contribution totals and any unattributed observed category or
      universal modifier remain distinct facts.
- [x] The exact golden case pins generated universal total `8`, verified or
      explicitly synthetic fixture contribution-source identities,
      摧破／輕靈／護體／奇竅 allocation `2/4/0/2`, unallocated `0`, and
      provenance. Synthetic identities cannot authorize production mechanics;
      the real current-evidence case cannot assert `ExactReference` while the
      remaining universal-allocation or category-modifier sources are
      unavailable.
- [x] The first delivery records numeric maximum reference items and
      deterministic pre-search variants plus total elapsed and cancellation
      behavior; these limits are justified against the five-category schema.
- [x] Readiness evidence distinguishes usable now, immediately achievable by
      verified manual preparation, unavailable future prerequisites, and
      unresolved state without counting an uncompleted effect as current.
- [x] A sanitized golden scenario supports both an all-conditions-satisfied
      exact-reference case and several hard-gate closest-feasible cases.
- [x] The evidence either authorizes E9-001 through E9-008 or narrows the first
      delivery before implementation starts.

#### Evidence

- [E9-000 reference-aware complete-loadout evidence](../../scenarios/E9-000-reference-aware-complete-loadout-evidence.md).
- [Sanitized version, identity, budget, contribution, availability, and bound metadata](../../scenarios/evidence/E9-000-reference-aware-complete-loadout-metadata.json).
- The helper catalogue manifest and all 24 reference identities were queried
  through the combat-loadout skill's immutable read-only adapter.
- The source-owned save inspector was attempted once and its compilation
  limitation is preserved as unavailable evidence; no future player fact was
  inferred and no source was modified.

## Slice 1: Complete current-screen observation

### E9-001 — Capture and apply all displayed slot-budget facts

**Status:** Complete

**Priority:** P0

**Estimate:** M

**Dependencies:** E9-000; Epic 3 observation provenance; existing
`DisplayedSlotBudgets` API contract

Extend the current recommendation page so the user can supply or clear the
displayed current values for all five categories and universal-slot state. The
complete observation mapping and existing observation lifecycle remain
distinguishable from older save-derived or reconstructed values. Full atomic
replacement of the new reference, deviation, and manual-plan results belongs to
E9-006 after those results exist.

#### Acceptance criteria

- [x] UI fields cover used and maximum slots for 內功、摧破、輕靈、護體、奇竅.
- [x] Universal facts distinguish generated total, allocated values, and
      currently unallocated slots where evidence supports them.
- [x] Displayed budgets are accepted only as one complete five-category set or
      cleared as unavailable; zero is accepted only as an explicit value.
- [x] Validation rejects negative use, negative cap, use greater than cap,
      invalid category identity, duplicate categories, and inconsistent known
      allocation totals.
- [x] Apply and clear actions atomically replace the observation state and
      invalidate or recompute the existing tactical and comparison surfaces;
      this slice does not depend on not-yet-created reference or deviation
      results.
- [x] Observation provenance, capture time, locale-independent numeric values,
      and source fingerprint reach the Application layer.
- [x] Clear current-screen evidence outranks an older disk save while both
      values and the conflict remain inspectable.
- [x] The UI maps through the existing API `DisplayedSlotBudgets` contract and
      does not add a parallel presentation-only capacity model.
- [x] Apply, clear, validation, focus, and live-status behavior is keyboard
      accessible in English and Traditional Chinese.
- [x] API and component tests cover complete, incomplete, cleared, invalid,
      conflicting, and stale observations.

#### Evidence

- API tests: 455 passed, including editor-state, request-contract, controller,
  rendering, validation, stale, apply, and clear coverage.
- Domain tests: 681 passed, including complete slot sets, explicit unallocated
  state, conflict preservation, invalid categories, and duplicate categories.
- Architecture tests: 114 passed; the presentation event boundary and
  information-only safeguards include the new observation component.
- Release build completed with zero warnings and zero errors.
- Full solution verification: 1,640 passed, 0 failed, and 25 guarded local-data
  integration tests skipped.
- [Bilingual wide and narrow current-screen observation review](../../reviews/assets/epic-009/E9-001-browser-verification.md).

## Slice 2: Reference Domain

### E9-002 — Add immutable complete-reference and deviation contracts

**Status:** Complete

**Priority:** P0

**Estimate:** L

**Dependencies:** E9-000

Add presentation-neutral Domain contracts for a full-loadout objective, exact
feasibility, selected complete loadout, item and budget deviations, selection
mode, search completeness, canonical ordering, and semantic fingerprints.

#### Acceptance criteria

- [x] A reference contains all five category objectives, expected skill IDs,
      normalized directions, effective-cost expectations, role intents,
      displayed capacity targets, universal allocation when known, and an
      explicit ready-now-only or verified-manual-preparation horizon.
- [x] Reference source distinguishes a versioned verified target objective, an
      API request objective, and a sanitized scenario fixture.
- [x] Empty optional categories, unknown direction, unknown effective cost, and
      unavailable allocation use typed states rather than sentinel values.
- [x] Reference validation rejects unknown category values, duplicate skill or
      category identities, impossible direction values, invalid costs, invalid
      budgets, inconsistent allocation totals, and item counts above the
      configured reference-size limit before any feasibility work begins.
- [x] Feasibility statuses distinguish satisfied, unsatisfied, unknown,
      unsupported, and conflicting evidence.
- [x] Deviation kinds cover exact match, direction change, replacement,
      omission, selected extra, effective-cost change, universal-allocation
      change, category-capacity change, and unresolved evidence.
- [x] `ExactReference`, `ClosestFeasible`, and
      `NoFeasibleCompleteLoadout` have validation rules that prevent
      contradictory states.
- [x] Execution readiness distinguishes `ReadyNow` and
      `FeasibleAfterManualPreparation` independently from selection mode and
      cannot claim current effects before preparation completes.
- [x] A complete selected loadout contains inner power, every downstream
      category, derived budgets, universal allocation, active-role choices,
      unused capacity, and tactical-role coverage.
- [x] Collections are immutable, deduplicated, and canonically ordered.
- [x] Fingerprints exclude localized labels and capture time while including
      every semantic fact that can change feasibility, parity, or selection.
- [x] Domain projects reference no Application, Infrastructure, ASP.NET,
      component, filesystem, process, reflection, or GameData type.
- [x] Unit tests cover validation, equality, ordering, status compatibility,
      deviations, and fingerprints.

#### Evidence

- [Reference-aware complete-loadout Domain contract](../../architecture/REFERENCE-AWARE-COMPLETE-LOADOUT-DOMAIN.md).
- Focused complete-loadout Domain tests: 22 passed, 0 failed.
- Full Domain unit suite: 703 passed, 0 failed.
- Architecture suite: 115 passed, including immutable public contracts and
  forbidden dependency/source checks.
- Full solution verification: 1,663 passed, 0 failed, and 25 guarded local-data
  integration tests skipped.
- Release Domain build completed with zero warnings and zero errors.

## Slice 3: Exact reference feasibility

### E9-003 — Evaluate the requested reference through every hard gate

**Status:** Complete

**Priority:** P0

**Estimate:** L

**Dependencies:** E9-001, E9-002; Epic 8 candidate feasibility services

Resolve every exact reference item against the coherent player, target,
catalogue, rule, and observation snapshot before generalized candidate search.
Reuse established feasibility services so a reference does not receive a
weaker rule set than discovered candidates. Introduce a typed adapter or shared
context refactor where the existing validator loses availability or conflict
state; do not duplicate gate semantics in a reference-only evaluator.

#### Acceptance criteria

- [x] Exact reference evaluation occurs before general option pruning or
      combination limits.
- [x] Every item is resolved by stable skill ID, exact normalized direction,
      exact raw effect identity where required, and supported source version.
- [x] Ownership, mastery, breakthrough, potential direction, current direction,
      effect, backlash, active role, inner power, weapon, trick, distance,
      resource, effective cost, legendary cost, and category capacity are
      evaluated through shared gates.
- [x] Weapon, trick, distance, resource, and other requirement inputs retain
      available, unavailable, unsupported, and conflicting state through the
      coupled validator rather than becoming empty collections.
- [x] Confirmed absence produces `unsatisfied`; missing evidence produces
      `unknown`; unsupported and conflicting evidence retain their own states.
- [x] A completed and verified direction may be `ReadyNow`.
- [x] A not-yet-completed breakthrough may be
      `FeasibleAfterManualPreparation` only when the current snapshot proves it
      is immediately available and the existing read pages can form the exact
      requested direction; its effect is not counted before the manual step.
- [x] A breakthrough that requires future or unread pages, or cannot form the
      requested direction, remains unsatisfied or unknown and cannot satisfy a
      tactical invariant.
- [x] Direct, Reverse, neutral, and not-yet-broken-through states cannot be
      confused by raw GameData enum values.
- [x] An infeasible active pure-element skill remains rejected under current
      inner-power backlash even when the same element is safe as equipped inner
      power.
- [x] Mutually exclusive active defense and agility effects are not summed as
      simultaneous protection.
- [x] Static catalogue cost is adjusted only by verified mastery or legendary
      placement evidence for the current candidate.
- [x] Category caps use observed values where authoritative and preserve any
      unresolved derivation instead of overwriting the display.
- [x] Coupled inner-power contributions and universal allocation are validated
      before downstream category feasibility is accepted.
- [x] Each failure and unresolved check retains typed reason, evidence,
      limitation, and affected reference items.
- [x] Unit tests cover exact feasibility, each hard-gate rejection, unknowns,
      conflicts, confirmed absence versus missing weapon and trick evidence,
      direction normalization, ready-now and prepared readiness, active-role
      boundaries, and capacity coupling.

#### Planned evidence

- Focused Domain and Application feasibility tests.
- Reference feasibility section in the E9-000 scenario.

#### Delivered evidence

- `CompleteLoadoutExactReferenceEvaluator` evaluates the bounded reference
  directly, before `TacticalCandidateDiscovery` limits, while reusing its
  mastery, direction, effect, execution, backlash, cost, category, and
  universal-slot gates.
- The shared tactical requirement adapter now preserves `Unknown`,
  `Unsupported`, and `Conflicting`; an available empty weapon, resource, or
  confirmed-manual-condition set is an unsatisfied fact instead of missing
  evidence.
- `CombatSlotBudgetCalculator` accepts the authoritative observed current
  baseline when recomputing reference inner-power contributions, universal
  totals, effective costs, and all five category budgets.
- Domain and Application tests cover exact-before-general evaluation,
  readiness, breakthrough boundaries, normalized Neutral, source support,
  backlash, active-role conflict, weapon/resource/trick/distance absence versus
  missing evidence, coupled capacity, and coherent snapshot revision.
- See
  [Reference-aware exact feasibility](../../architecture/REFERENCE-AWARE-EXACT-FEASIBILITY.md)
  and the E9-003 section of the
  [E9-000 evidence scenario](../../scenarios/E9-000-reference-aware-complete-loadout-evidence.md).

## Slice 4: Coupled complete-loadout search

### E9-004 — Search inner power and all downstream categories coherently

**Status:** Complete

**Priority:** P0

**Estimate:** L

**Dependencies:** E9-003; Epic 8 discovery, pruning, and bounded search

Refactor complete-loadout generation so inner-power choices, their category
contributions, universal slots, category capacities, and selected skills form
one candidate. Preserve target-aware tactical pruning while admitting explicit
reference variants before general discovery bounds.

#### Acceptance criteria

- [x] The exact reference is evaluated first even when it exceeds the general
      option or combination limits, provided it passes the independent
      reference-size limit.
- [x] Deterministic single-failure and mandatory-counter reference variants are
      evaluated before broad combination search and stop at the configured
      variant limit.
- [x] Inner-power selection recomputes downstream capacities and universal-slot
      availability for the same candidate.
- [x] The existing retention-first inner-power ordering cannot select a set
      independently of the complete reference and tactical objective.
- [x] Inner-power candidates may be compared by exact reference parity,
      verified contribution value, execution compatibility, and manual-change
      cost only after hard feasibility.
- [x] The complete candidate universe is the deterministic union of feasible
      reference items admitted for parity, learned skills with exact
      version-matched tactical roles admitted for substitution, and any
      explicitly retained current-baseline items; the admission reason is
      returned for each item.
- [x] A feasible reference item without a tactical role remains eligible for
      identity parity and verified cost or slot-contribution value but receives
      no target-threat coverage or invented combat value.
- [x] A tactical replacement requires a version-matched role-equivalent purpose;
      a contribution-only inner-power replacement requires typed contribution,
      cost, and compatibility equivalence with an explicit deviation reason.
- [x] Current-baseline-only items cannot displace mandatory tactical coverage
      merely because they reduce the manual-change count.
- [x] Candidate discovery still reports rejected and unsupported learned skills
      outside that union with typed reasons.
- [x] Active defense and agility choices remain coupled to their execution
      roles rather than being treated as simultaneous passive totals.
- [x] Pruning removes only documented irrelevant or dominated options and
      records per-rule counts and identities.
- [x] Reference-item, deterministic-variant, option, combination, elapsed,
      result, and cancellation bounds are stable, configurable, enforced, and
      returned.
- [x] One total elapsed budget and cancellation token cover reference
      validation, exact evaluation, mandatory variants, discovery, pruning,
      general search, and selection; being outside combination truncation never
      means being outside resource bounds.
- [x] Complete-search status is false when any relevant bound truncates the
      closest-candidate claim.
- [x] Stable input produces stable candidates and ordering regardless of
      dictionary, locale, filesystem, or thread scheduling order.
- [x] Unit tests cover exact-reference admission, reference-only skills,
      role-equivalent and contribution-equivalent replacements, multiple
      simultaneous reference failures, inner-power coupling, downstream budget
      recomputation, pruning, all bound types, cancellation during pre-search
      and general search, and deterministic order.

#### Evidence

- [Reference-aware complete-loadout search](../../architecture/REFERENCE-AWARE-COMPLETE-LOADOUT-SEARCH.md).
- The E9-004 section of the
  [E9-000 evidence scenario](../../scenarios/E9-000-reference-aware-complete-loadout-evidence.md).
- Focused search, bound, cancellation, pruning, coupling, and determinism
  tests.

## Slice 5: Selection and explanation

### E9-005 — Select exact reference or the closest feasible complete loadout

**Status:** Complete

**Priority:** P0

**Estimate:** L

**Dependencies:** E9-002, E9-003, E9-004

Apply the Epic 9 lexicographic decision order and compile an auditable mapping
between the reference and selected result. Tactical hard-counter invariants
remain mandatory; similarity and manual-change savings operate only among
feasible candidates.

#### Acceptance criteria

- [x] Hard feasibility is the first comparison stage and cannot be represented
      as a weighted penalty.
- [x] The requested preparation horizon is a hard feasibility boundary;
      readiness is then reported independently for accepted candidates.
- [x] Mandatory verified target-counter invariants are the second stage and
      cannot be traded for parity or slot use.
- [x] Exact skill-and-direction matches outrank non-exact variants after the
      first two stages.
- [x] Deviation severity is typed and ordered; it is not inferred from display
      text or one opaque total score.
- [x] Verified execution reliability and non-duplicate tactical value affect
      selection only after feasibility and reference parity stages.
- [x] Capacity receives positive value only for a verified marginal role or a
      documented reserve; unsupported filler is never rewarded.
- [x] Current-loadout change count is a late tie-break rather than the primary
      inner-power objective.
- [x] Stable semantic identity is the final tie-break.
- [x] Exact selection requires every reference item, direction, cost, budget,
      and required allocation to match within the requested preparation
      horizon; `ExactReference` does not by itself imply `ReadyNow`.
- [x] Closest-feasible selection produces one deviation for every non-exact
      reference item or budget and one reason for every selected extra.
- [x] No-feasible selection identifies the earliest failed invariant and the
      relevant evidence or search limit without inventing a partial loadout.
- [x] A truncated result is labelled `closest found within bounds`, not
      globally closest or optimal.
- [x] Unit tests cover each lexicographic stage, exact ties, exact selection,
      substitutions, omissions, extras, budget deviations, truncation, and
      no-feasible behavior.

#### Evidence

- [Reference-aware complete-loadout selection](../../architecture/REFERENCE-AWARE-COMPLETE-LOADOUT-SELECTION.md).
- Focused selector and deviation-compiler tests.
- Golden reference parity, closest-feasible, bounded, and no-feasible fixtures.

## Slice 6: Application and API vertical

### E9-006 — Return one authoritative complete recommendation

**Status:** Complete

**Priority:** P0

**Estimate:** L

**Dependencies:** E9-001 through E9-005; Epic 4 comparison; Epic 8 tactical
workflow

Integrate observation, reference resolution, exact feasibility, coupled search,
selection, tactical compilation, comparison, and manual preparation into one
coherent Application result and typed API response.

#### Acceptance criteria

- [x] One use case accepts one immutable request snapshot, optional typed
      reference objective, explicit bounds, policy, locale, and cancellation.
- [x] After the immutable snapshot is read, the Application workflow resolves
      the exact supported tactical rule set, goal set, and reference registry
      from its source version before reference feasibility or search begins.
- [x] The API mapper no longer hard-codes `HistoricalMagicSound` goals or any
      other historical rule selection before snapshot-version resolution.
- [x] A versioned verified target reference can be selected without matching a
      localized target or skill name.
- [x] Request-supplied references are validated and cannot define new
      mechanical effects or bypass registered evidence rules.
- [x] One snapshot and catalogue projection are reused throughout the request.
- [x] Observation, reference feasibility, complete selected loadout, tactical
      plan, comparison, deviations, manual changes, evidence, and diagnostics
      share one semantic result identity.
- [x] Tactical steps and manual changes cannot mention a skill absent from the
      authoritative selected loadout.
- [x] The existing legacy recommendation is retained only as a labelled
      migration diagnostic and cannot overwrite the selected result.
- [x] Apply or clear observation recomputes and atomically replaces every
      dependent result.
- [x] Cancellation, source change during read, unsupported version, invalid
      reference, no feasible result, and bounded truncation use typed responses.
- [x] API mapping preserves normalized directions, category budgets,
      universal allocation, selection mode, deviations, evidence, and search
      completeness without exposing local paths or proprietary raw payloads.
- [x] Existing clients receive an explicit schema transition or compatibility
      path rather than silently changed legacy semantics.
- [x] Application and API tests prove parity, cancellation, error mapping,
      compatibility, one-snapshot reuse, historical-version selection,
      current-version selection, unsupported-version behavior, absence of
      API-layer historical defaults, and absence of mutation types.

#### Evidence

- [Reference-aware complete-loadout Application and API](../../architecture/REFERENCE-AWARE-COMPLETE-LOADOUT-APPLICATION.md).
- Updated [combat recommendation API contract](../../api/COMBAT-RECOMMENDATIONS.md).
- Focused Application workflow and API mapping tests.

## Slice 7: Core UI

### E9-007 — Present one bilingual complete loadout and deviation plan

**Status:** Complete

**Priority:** P1

**Estimate:** L

**Dependencies:** E9-001, E9-006

Refactor the combat recommendation page around one authoritative complete
loadout. Show exact-reference or closest-feasible status, the five category
budgets, universal allocation, substitutions, reasons, and manual steps before
progressive evidence and legacy diagnostics.

#### Acceptance criteria

- [x] The main result has one unambiguous heading and one selected-loadout
      identity.
- [x] `Exact reference`, `Closest feasible`, `Closest found within bounds`, and
      `No feasible complete loadout` use distinct text, not color alone.
- [x] Every category shows requested, current, and selected use and cap where
      available.
- [x] Every skill row shows direction, effective cost, match or deviation
      state, verified tactical role or contribution-only reason, and concise
      explanation.
- [x] Selection mode and execution readiness are displayed separately; a
      prepared exact reference lists every blocking manual step before showing
      its effects as available.
- [x] Universal generated, allocated, and unallocated states are presented
      without treating zero unallocated as zero generated.
- [x] Substitutions and omissions link their reason to the affected reference
      item; selected extras explain their verified tactical purpose or typed
      contribution-equivalent reason.
- [x] The manual change plan is compiled from the authoritative result and
      contains only information-only player actions.
- [x] Tactical timing remains available without appearing as a second loadout
      recommendation.
- [x] Legacy comparison is hidden under a clearly labelled diagnostic
      disclosure and cannot visually compete with the primary answer.
- [x] Search truncation and unsupported evidence appear near the affected
      result with actionable retry or evidence guidance.
- [x] English and Traditional Chinese use the same semantic structure and
      expose no raw enum tokens or mixed fallback-language fragments.
- [x] Wide, narrow, 200% zoom, keyboard, screen-reader, focus, live-region,
      print, and copy views preserve all complete facts without horizontal
      dependence.
- [x] Component and browser tests cover exact, closest, truncated, no-feasible,
      incomplete-budget validation, conflict, apply, clear, cancellation, and
      failure states.

#### Planned evidence

- A completed Epic 9 interaction section in the architecture or UI contract.
- Bilingual wide and narrow screenshots using sanitized fixtures.
- Focused component and browser verification.

#### Evidence

- [Reference-aware complete-loadout UI](../../architecture/REFERENCE-AWARE-COMPLETE-LOADOUT-UI.md).
- Focused tactical component rendering: 35 passed, including exact, prepared,
  closest-feasible, bounded, no-feasible, bilingual, mapper, live-state, and
  legacy-suppression coverage.
- API suite: 463 passed; architecture suite: 115 passed.
- Full solution: 1,725 passed, 0 failed, and 25 guarded local-data integration
  tests skipped.
- Local English and Traditional Chinese browser verification at 1280 px and
  390 px confirmed no horizontal dependence, one primary answer, concise
  evidence disclosure, keyboard-focusable native diagnostics, and explicit
  unavailable-use/known-cap presentation.

## Slice 8: Verification and completion

### E9-008 — Verify the golden vertical and close Epic 9

**Status:** In progress

**Priority:** P1

**Estimate:** L

**Dependencies:** E9-000 through E9-007

Run the full automated and representative verification matrix. Demonstrate
that the expert reference is selected when every condition is satisfied and
that real current limitations produce deterministic, fully explained feasible
substitutions without mutating any source.

#### Acceptance criteria

- [x] Domain tests cover contract validation, canonical ordering, fingerprints,
      feasibility states, selection modes, and deviations.
- [x] Application tests cover one-snapshot coherence, exact reference,
      closest-feasible, no-feasible, bounds, cancellation, observation
      replacement, and deterministic repeatability.
- [x] Infrastructure tests prove guarded read-only access, source-change
      discard, batched projection, catalogue reuse, and no new write path.
- [x] API tests cover schema compatibility, complete mapping, bilingual reason
      keys, validation, typed failures, and absence of machine paths or raw
      proprietary payloads.
- [x] Component and browser tests cover every required state, keyboard flow,
      focus recovery, live announcements, responsive layout, copy, and print.
- [x] Architecture tests forbid game/process control, mutable source types,
      screenshot/OCR/upload paths, persistence, and reversed dependencies.
- [x] The all-conditions-satisfied fixture selects the exact five-category
      reference with the expected `6/6`, `9/10`, `7/7`, `8/9`, and `4/4` use,
      generated universal total `8`, allocation `2/4/0/2`, unallocated `0`,
      and complete contribution-source provenance.
- [x] The real current-evidence fixture does not assert `ExactReference` while
      the remaining universal-allocation or category-modifier sources remain
      unavailable.
- [x] Current-evidence fixtures reject unavailable Reverse 老君拂塵功 and
      Reverse 即身成佛 rather than assuming their effects.
- [x] Breakthrough fixtures distinguish ready now, feasible after a currently
      provable manual breakthrough, unavailable future pages, and unresolved
      direction without regressing Epic 8 preparation semantics.
- [x] Backlash, weapon or trick, active-role, effective-cost, capacity, and
      universal-allocation variants each produce the expected typed deviation.
- [x] Missing weapon or trick evidence remains unknown while confirmed absence
      is unsatisfied in Domain, Application, API, and UI output.
- [x] Historical and current-version API fixtures resolve different registered
      goal and reference sets from their snapshot versions; unsupported versions
      return a typed result.
- [x] Multiple simultaneous reference failures produce deterministic complete
      deviations and eligible role- or contribution-equivalent substitutions.
- [x] Exact reference evaluation remains visible when general search is
      deliberately truncated.
- [x] Oversized references and excessive deterministic variants are rejected or
      truncated by their own disclosed limits, and cancellation interrupts
      pre-search evaluation as well as general search.
- [x] Stable repeated input produces byte-stable semantic output apart from
      explicitly excluded capture and elapsed fields.
- [x] Before and after hashes prove saves, game files, catalogues, caches,
      configuration, and fixtures remain unchanged during representative runs.
- [x] Performance evidence records cold and warm timings, candidate counts,
      pruning counts, combinations, bounds, and cancellation behavior.
- [x] An independent review finds no remaining P0 or P1 correctness, safety,
      evidence, accessibility, localization, or contract issue.
- [x] A bilingual manual review confirms that one primary result explains why
      it does or does not match the expert reference.
- [ ] The product owner records the completion decision before the epic status
      changes from Planned or In progress to Complete.

#### Delivered evidence

- [Golden and current complete-loadout vertical](../../scenarios/E9-008-reference-aware-complete-loadout-vertical.md).
- [Independent review](../../reviews/E9-008-independent-review.md).
- [Bilingual manual and browser verification](../../reviews/E9-008-manual-verification.md).
- Release build: 0 warnings and 0 errors.
- Full solution: 1,760 total; 1,734 passed; 26 expected guarded-local
  skips; 0 failed.
- Explicit current E9-008 integration: 1 passed, 0 skipped, with 13 guarded
  sources unchanged and cold/warm budgets satisfied.

## Backlog completion rule

Epic 9 is complete only when E9-000 through E9-008 are Complete, all P0 and P1
acceptance criteria and evidence are present, the primary UI exposes one
authoritative complete-loadout result, the representative exact and
closest-feasible paths pass, and the product owner records the completion
decision. Documentation or code completion alone is insufficient.
