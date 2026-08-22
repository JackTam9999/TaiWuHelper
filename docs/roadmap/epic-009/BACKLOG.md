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

**Status:** Planned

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

- [ ] The current UI observation path is shown to omit or preserve each of the
      five displayed `used / cap` values and universal-slot facts explicitly.
- [ ] The existing API capability for displayed slot budgets is inventoried so
      it is reused rather than duplicated.
- [ ] The tactical selected-loadout and legacy recommendation paths are traced
      from one request to their two current visible presentations.
- [ ] The legacy inner-power ordering factors and Epic 8 tactical-selection
      factors are recorded without labelling either as a defect by itself.
- [ ] The exact current search bounds, truncation semantics, and reference
      evaluation behavior are recorded.
- [ ] The motivating five-category reference is represented with stable skill
      IDs, normalized directions, static costs, expected use, displayed caps,
      role intent, and provenance; localized names remain display labels only.
- [ ] Catalogue manifest version, error state, field availability, and read-only
      query method are recorded without copying proprietary raw content.
- [ ] Current player evidence records unavailable Reverse 老君拂塵功 and Reverse
      即身成佛, inner-power backlash, mastery, legendary-cost, and other known
      feasibility boundaries without assuming future availability.
- [ ] Clear screen, save, catalogue, GameData, verified rule, and inferred fact
      precedence is explicit, including unresolved conflicts.
- [ ] Inner-power contribution totals and any unattributed observed category or
      universal modifier remain distinct facts.
- [ ] A sanitized golden scenario supports both an all-conditions-satisfied
      exact-reference case and several hard-gate closest-feasible cases.
- [ ] The evidence either authorizes E9-001 through E9-008 or narrows the first
      delivery before implementation starts.

#### Planned evidence

- `docs/scenarios/E9-000-reference-aware-complete-loadout-evidence.md`.
- Sanitized version, identity, budget, contribution, and availability metadata.
- Focused tests or probes that read source-owned data through guarded read-only
  adapters only.

## Slice 1: Complete current-screen observation

### E9-001 — Capture and apply all displayed slot-budget facts

**Status:** Planned

**Priority:** P0

**Estimate:** M

**Dependencies:** E9-000; Epic 3 observation provenance; existing
`DisplayedSlotBudgets` API contract

Extend the current recommendation page so the user can supply or clear the
displayed current values for all five categories and universal-slot state. The
complete observation must replace dependent results atomically and remain
distinguishable from older save-derived or reconstructed values.

#### Acceptance criteria

- [ ] UI fields cover used and maximum slots for 內功、摧破、輕靈、護體、奇竅.
- [ ] Universal facts distinguish generated total, allocated values, and
      currently unallocated slots where evidence supports them.
- [ ] Displayed budgets are accepted only as one complete five-category set or
      cleared as unavailable; zero is accepted only as an explicit value.
- [ ] Validation rejects negative use, negative cap, use greater than cap,
      invalid category identity, duplicate categories, and inconsistent known
      allocation totals.
- [ ] Apply and clear actions replace every dependent tactical, reference,
      comparison, and manual-plan result atomically.
- [ ] Observation provenance, capture time, locale-independent numeric values,
      and source fingerprint reach the Application layer.
- [ ] Clear current-screen evidence outranks an older disk save while both
      values and the conflict remain inspectable.
- [ ] The UI maps through the existing API `DisplayedSlotBudgets` contract and
      does not add a parallel presentation-only capacity model.
- [ ] Apply, clear, validation, focus, and live-status behavior is keyboard
      accessible in English and Traditional Chinese.
- [ ] API and component tests cover complete, incomplete, cleared, invalid,
      conflicting, and stale observations.

#### Planned evidence

- Focused API mapping and component tests.
- Bilingual wide and narrow current-screen observation review.

## Slice 2: Reference Domain

### E9-002 — Add immutable complete-reference and deviation contracts

**Status:** Planned

**Priority:** P0

**Estimate:** L

**Dependencies:** E9-000

Add presentation-neutral Domain contracts for a full-loadout objective, exact
feasibility, selected complete loadout, item and budget deviations, selection
mode, search completeness, canonical ordering, and semantic fingerprints.

#### Acceptance criteria

- [ ] A reference contains all five category objectives, expected skill IDs,
      normalized directions, effective-cost expectations, role intents,
      displayed capacity targets, and universal allocation when known.
- [ ] Reference source distinguishes a versioned verified target objective, an
      API request objective, and a sanitized scenario fixture.
- [ ] Empty optional categories, unknown direction, unknown effective cost, and
      unavailable allocation use typed states rather than sentinel values.
- [ ] Reference validation rejects unknown category values, duplicate skill or
      category identities, impossible direction values, invalid costs, invalid
      budgets, and inconsistent allocation totals.
- [ ] Feasibility statuses distinguish satisfied, unsatisfied, unknown,
      unsupported, and conflicting evidence.
- [ ] Deviation kinds cover exact match, direction change, replacement,
      omission, selected extra, effective-cost change, universal-allocation
      change, category-capacity change, and unresolved evidence.
- [ ] `ExactReference`, `ClosestFeasible`, and
      `NoFeasibleCompleteLoadout` have validation rules that prevent
      contradictory states.
- [ ] A complete selected loadout contains inner power, every downstream
      category, derived budgets, universal allocation, active-role choices,
      unused capacity, and tactical-role coverage.
- [ ] Collections are immutable, deduplicated, and canonically ordered.
- [ ] Fingerprints exclude localized labels and capture time while including
      every semantic fact that can change feasibility, parity, or selection.
- [ ] Domain projects reference no Application, Infrastructure, ASP.NET,
      component, filesystem, process, reflection, or GameData type.
- [ ] Unit tests cover validation, equality, ordering, status compatibility,
      deviations, and fingerprints.

#### Planned evidence

- `docs/architecture/REFERENCE-AWARE-COMPLETE-LOADOUT-DOMAIN.md`.
- Focused Domain unit tests.

## Slice 3: Exact reference feasibility

### E9-003 — Evaluate the requested reference through every hard gate

**Status:** Planned

**Priority:** P0

**Estimate:** L

**Dependencies:** E9-001, E9-002; Epic 8 candidate feasibility services

Resolve every exact reference item against the coherent player, target,
catalogue, rule, and observation snapshot before generalized candidate search.
Reuse established feasibility services so a reference does not receive a
weaker rule set than discovered candidates.

#### Acceptance criteria

- [ ] Exact reference evaluation occurs before general option pruning or
      combination limits.
- [ ] Every item is resolved by stable skill ID, exact normalized direction,
      exact raw effect identity where required, and supported source version.
- [ ] Ownership, mastery, breakthrough, potential direction, current direction,
      effect, backlash, active role, inner power, weapon, trick, distance,
      resource, effective cost, legendary cost, and category capacity are
      evaluated through shared gates.
- [ ] A not-yet-completed breakthrough cannot provide its proposed direction or
      combat effect.
- [ ] Direct, Reverse, neutral, and not-yet-broken-through states cannot be
      confused by raw GameData enum values.
- [ ] An infeasible active pure-element skill remains rejected under current
      inner-power backlash even when the same element is safe as equipped inner
      power.
- [ ] Mutually exclusive active defense and agility effects are not summed as
      simultaneous protection.
- [ ] Static catalogue cost is adjusted only by verified mastery or legendary
      placement evidence for the current candidate.
- [ ] Category caps use observed values where authoritative and preserve any
      unresolved derivation instead of overwriting the display.
- [ ] Coupled inner-power contributions and universal allocation are validated
      before downstream category feasibility is accepted.
- [ ] Each failure and unresolved check retains typed reason, evidence,
      limitation, and affected reference items.
- [ ] Unit tests cover exact feasibility, each hard-gate rejection, unknowns,
      conflicts, direction normalization, active-role boundaries, and capacity
      coupling.

#### Planned evidence

- Focused Domain and Application feasibility tests.
- Reference feasibility section in the E9-000 scenario.

## Slice 4: Coupled complete-loadout search

### E9-004 — Search inner power and all downstream categories coherently

**Status:** Planned

**Priority:** P0

**Estimate:** L

**Dependencies:** E9-003; Epic 8 discovery, pruning, and bounded search

Refactor complete-loadout generation so inner-power choices, their category
contributions, universal slots, category capacities, and selected skills form
one candidate. Preserve target-aware tactical pruning while admitting explicit
reference variants before general discovery bounds.

#### Acceptance criteria

- [ ] The exact reference is evaluated first even when it exceeds the general
      option or combination limits.
- [ ] Deterministic single-failure and mandatory-counter reference variants are
      evaluated before broad combination search.
- [ ] Inner-power selection recomputes downstream capacities and universal-slot
      availability for the same candidate.
- [ ] The existing retention-first inner-power ordering cannot select a set
      independently of the complete reference and tactical objective.
- [ ] Inner-power candidates may be compared by exact reference parity,
      verified contribution value, execution compatibility, and manual-change
      cost only after hard feasibility.
- [ ] Candidate discovery still considers all learned skills with exact
      version-matched typed roles and reports rejected or unsupported options.
- [ ] Active defense and agility choices remain coupled to their execution
      roles rather than being treated as simultaneous passive totals.
- [ ] Pruning removes only documented irrelevant or dominated options and
      records per-rule counts and identities.
- [ ] Option, combination, elapsed, result, and cancellation bounds are stable,
      configurable, enforced, and returned.
- [ ] Complete-search status is false when any relevant bound truncates the
      closest-candidate claim.
- [ ] Stable input produces stable candidates and ordering regardless of
      dictionary, locale, filesystem, or thread scheduling order.
- [ ] Unit tests cover exact-reference admission, inner-power coupling,
      downstream budget recomputation, pruning, all bound types, cancellation,
      and deterministic order.

#### Planned evidence

- `docs/architecture/REFERENCE-AWARE-COMPLETE-LOADOUT-SEARCH.md`.
- Focused search, performance, cancellation, and determinism tests.

## Slice 5: Selection and explanation

### E9-005 — Select exact reference or the closest feasible complete loadout

**Status:** Planned

**Priority:** P0

**Estimate:** L

**Dependencies:** E9-002, E9-003, E9-004

Apply the Epic 9 lexicographic decision order and compile an auditable mapping
between the reference and selected result. Tactical hard-counter invariants
remain mandatory; similarity and manual-change savings operate only among
feasible candidates.

#### Acceptance criteria

- [ ] Hard feasibility is the first comparison stage and cannot be represented
      as a weighted penalty.
- [ ] Mandatory verified target-counter invariants are the second stage and
      cannot be traded for parity or slot use.
- [ ] Exact skill-and-direction matches outrank non-exact variants after the
      first two stages.
- [ ] Deviation severity is typed and ordered; it is not inferred from display
      text or one opaque total score.
- [ ] Verified execution reliability and non-duplicate tactical value affect
      selection only after feasibility and reference parity stages.
- [ ] Capacity receives positive value only for a verified marginal role or a
      documented reserve; unsupported filler is never rewarded.
- [ ] Current-loadout change count is a late tie-break rather than the primary
      inner-power objective.
- [ ] Stable semantic identity is the final tie-break.
- [ ] Exact selection requires every reference item, direction, cost, budget,
      and required allocation to match.
- [ ] Closest-feasible selection produces one deviation for every non-exact
      reference item or budget and one reason for every selected extra.
- [ ] No-feasible selection identifies the earliest failed invariant and the
      relevant evidence or search limit without inventing a partial loadout.
- [ ] A truncated result is labelled `closest found within bounds`, not
      globally closest or optimal.
- [ ] Unit tests cover each lexicographic stage, exact ties, exact selection,
      substitutions, omissions, extras, budget deviations, truncation, and
      no-feasible behavior.

#### Planned evidence

- Focused selector and deviation-compiler tests.
- Golden reference parity and closest-feasible fixtures.

## Slice 6: Application and API vertical

### E9-006 — Return one authoritative complete recommendation

**Status:** Planned

**Priority:** P0

**Estimate:** L

**Dependencies:** E9-001 through E9-005; Epic 4 comparison; Epic 8 tactical
workflow

Integrate observation, reference resolution, exact feasibility, coupled search,
selection, tactical compilation, comparison, and manual preparation into one
coherent Application result and typed API response.

#### Acceptance criteria

- [ ] One use case accepts one immutable request snapshot, optional typed
      reference objective, explicit bounds, policy, locale, and cancellation.
- [ ] A versioned verified target reference can be selected without matching a
      localized target or skill name.
- [ ] Request-supplied references are validated and cannot define new
      mechanical effects or bypass registered evidence rules.
- [ ] One snapshot and catalogue projection are reused throughout the request.
- [ ] Observation, reference feasibility, complete selected loadout, tactical
      plan, comparison, deviations, manual changes, evidence, and diagnostics
      share one semantic result identity.
- [ ] Tactical steps and manual changes cannot mention a skill absent from the
      authoritative selected loadout.
- [ ] The existing legacy recommendation is retained only as a labelled
      migration diagnostic and cannot overwrite the selected result.
- [ ] Apply or clear observation recomputes and atomically replaces every
      dependent result.
- [ ] Cancellation, source change during read, unsupported version, invalid
      reference, no feasible result, and bounded truncation use typed responses.
- [ ] API mapping preserves normalized directions, category budgets,
      universal allocation, selection mode, deviations, evidence, and search
      completeness without exposing local paths or proprietary raw payloads.
- [ ] Existing clients receive an explicit schema transition or compatibility
      path rather than silently changed legacy semantics.
- [ ] Application and API tests prove parity, cancellation, error mapping,
      compatibility, one-snapshot reuse, and absence of mutation types.

#### Planned evidence

- Updated API contract documentation and schema examples.
- Focused Application workflow and API mapping tests.

## Slice 7: Core UI

### E9-007 — Present one bilingual complete loadout and deviation plan

**Status:** Planned

**Priority:** P1

**Estimate:** L

**Dependencies:** E9-001, E9-006

Refactor the combat recommendation page around one authoritative complete
loadout. Show exact-reference or closest-feasible status, the five category
budgets, universal allocation, substitutions, reasons, and manual steps before
progressive evidence and legacy diagnostics.

#### Acceptance criteria

- [ ] The main result has one unambiguous heading and one selected-loadout
      identity.
- [ ] `Exact reference`, `Closest feasible`, `Closest found within bounds`, and
      `No feasible complete loadout` use distinct text, not color alone.
- [ ] Every category shows requested, current, and selected use and cap where
      available.
- [ ] Every skill row shows direction, effective cost, match or deviation
      state, verified role, and concise reason.
- [ ] Universal generated, allocated, and unallocated states are presented
      without treating zero unallocated as zero generated.
- [ ] Substitutions and omissions link their reason to the affected reference
      item; selected extras explain their verified purpose.
- [ ] The manual change plan is compiled from the authoritative result and
      contains only information-only player actions.
- [ ] Tactical timing remains available without appearing as a second loadout
      recommendation.
- [ ] Legacy comparison is hidden under a clearly labelled diagnostic
      disclosure and cannot visually compete with the primary answer.
- [ ] Search truncation and unsupported evidence appear near the affected
      result with actionable retry or evidence guidance.
- [ ] English and Traditional Chinese use the same semantic structure and
      expose no raw enum tokens or mixed fallback-language fragments.
- [ ] Wide, narrow, 200% zoom, keyboard, screen-reader, focus, live-region,
      print, and copy views preserve all complete facts without horizontal
      dependence.
- [ ] Component and browser tests cover exact, closest, truncated, no-feasible,
      incomplete-budget validation, conflict, apply, clear, cancellation, and
      failure states.

#### Planned evidence

- A completed Epic 9 interaction section in the architecture or UI contract.
- Bilingual wide and narrow screenshots using sanitized fixtures.
- Focused component and browser verification.

## Slice 8: Verification and completion

### E9-008 — Verify the golden vertical and close Epic 9

**Status:** Planned

**Priority:** P1

**Estimate:** L

**Dependencies:** E9-000 through E9-007

Run the full automated and representative verification matrix. Demonstrate
that the expert reference is selected when every condition is satisfied and
that real current limitations produce deterministic, fully explained feasible
substitutions without mutating any source.

#### Acceptance criteria

- [ ] Domain tests cover contract validation, canonical ordering, fingerprints,
      feasibility states, selection modes, and deviations.
- [ ] Application tests cover one-snapshot coherence, exact reference,
      closest-feasible, no-feasible, bounds, cancellation, observation
      replacement, and deterministic repeatability.
- [ ] Infrastructure tests prove guarded read-only access, source-change
      discard, batched projection, catalogue reuse, and no new write path.
- [ ] API tests cover schema compatibility, complete mapping, bilingual reason
      keys, validation, typed failures, and absence of machine paths or raw
      proprietary payloads.
- [ ] Component and browser tests cover every required state, keyboard flow,
      focus recovery, live announcements, responsive layout, copy, and print.
- [ ] Architecture tests forbid game/process control, mutable source types,
      screenshot/OCR/upload paths, persistence, and reversed dependencies.
- [ ] The all-conditions-satisfied fixture selects the exact five-category
      reference with the expected `6/6`, `9/10`, `7/7`, `8/9`, and `4/4` use.
- [ ] Current-evidence fixtures reject unavailable Reverse 老君拂塵功 and
      Reverse 即身成佛 rather than assuming their effects.
- [ ] Backlash, weapon or trick, active-role, effective-cost, capacity, and
      universal-allocation variants each produce the expected typed deviation.
- [ ] Exact reference evaluation remains visible when general search is
      deliberately truncated.
- [ ] Stable repeated input produces byte-stable semantic output apart from
      explicitly excluded capture and elapsed fields.
- [ ] Before and after hashes prove saves, game files, catalogues, caches,
      configuration, and fixtures remain unchanged during representative runs.
- [ ] Performance evidence records cold and warm timings, candidate counts,
      pruning counts, combinations, bounds, and cancellation behavior.
- [ ] An independent review finds no remaining P0 or P1 correctness, safety,
      evidence, accessibility, localization, or contract issue.
- [ ] A bilingual manual review confirms that one primary result explains why
      it does or does not match the expert reference.
- [ ] The product owner records the completion decision before the epic status
      changes from Planned or In progress to Complete.

#### Planned evidence

- `docs/scenarios/E9-008-reference-aware-complete-loadout-vertical.md`.
- `docs/reviews/E9-008-independent-review.md`.
- `docs/reviews/E9-008-manual-verification.md`.
- Full test, architecture, localization, representative, source-hash, and
  performance command results.

## Backlog completion rule

Epic 9 is complete only when E9-000 through E9-008 are Complete, all P0 and P1
acceptance criteria and evidence are present, the primary UI exposes one
authoritative complete-loadout result, the representative exact and
closest-feasible paths pass, and the product owner records the completion
decision. Documentation or code completion alone is insufficient.
