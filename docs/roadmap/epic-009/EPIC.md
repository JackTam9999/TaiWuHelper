# EPIC-009: Reference-aware complete loadout recommendation

| Field | Value |
|---|---|
| Status | In progress |
| Milestone | 9 |
| Target release | TBD |
| Last updated | 2026-08-23 |

## Summary

Turn the existing exact-target tactical result into one coherent, complete
five-category loadout recommendation that can answer both of these questions:

1. Can the player's requested expert reference loadout be equipped and
   executed from the current evidence?
2. If not, what is the closest feasible loadout, exactly what changed, and
   which hard condition forced each change?

Epic 8 completed evidence-backed tactical discovery and a current-version
full-loadout vertical. It deliberately optimizes verified tactical invariants
and execution feasibility rather than resemblance to one manually curated
answer. The current page also renders that tactical result beside a legacy
comparison whose inner-power selection favors retention and fewer changes.
Those are valid individual behaviors, but together they can make the displayed
recommendation look substantially different from the player's complete
reference configuration without one clear explanation.

Epic 9 closes that product gap:

```text
One immutable player, target, observation, and catalogue snapshot
    -> snapshot-version rule and reference registry resolution
    -> complete displayed slot-budget observation
    -> typed, bounded full-loadout reference objective and preparation horizon
    -> exact hard-feasibility evaluation
    -> bounded reference-aware complete-loadout search
    -> exact reference or closest feasible result
    -> one comparison, deviation report, and manual change plan
```

The helper remains information-only. It never equips a 功法, changes practice
direction, allocates slots, captures input, controls combat, or modifies a
save, game file, helper catalogue, running process, runtime memory, or in-game
state.

## Problem statement

The current implementation can correctly recommend a tactically valid core
package while still failing the user's expectation of a complete expert
loadout:

- the UI observation does not currently carry all five displayed `used / cap`
  values into the tactical request even though the API contract can represent
  them;
- tactical selection optimizes verified threat coverage and execution, not
  explicit similarity to a supplied complete reference configuration;
- the current API request mapper selects the historical magic-sound goal set
  before the request snapshot version is resolved, so it cannot reliably choose
  the current-version rule and reference registry;
- the legacy inner-power optimizer prioritizes retained current skills, change
  count, skill count, and remaining capacity rather than the reference's
  category contributions and combat purpose;
- the page presents the tactical plan and legacy loadout comparison as visible
  peer results, so the player must infer which recommendation is authoritative;
  and
- search bounds can truncate the candidate space without expressing whether
  the requested reference itself was evaluated first.

The result is not necessarily mechanically wrong. It is insufficiently aligned
with the requested objective and insufficiently explicit about why exact
alignment may be impossible.

## Primary user story

> As a player with a complete expert reference loadout, I want the helper to
> validate that exact configuration first and, when a hard rule prevents it,
> return the closest feasible complete configuration with every substitution
> and capacity difference explained, so the displayed recommendation matches
> my intent without inventing availability or bypassing game rules.

## Supporting user stories

- As a player, I can enter or confirm the displayed used and maximum slots for
  內功、摧破、輕靈、護體、奇竅 and the current universal-slot state.
- As a player, I can distinguish an exact-reference result from a
  closest-feasible result immediately.
- As a player, I receive a complete category-by-category answer rather than a
  tactical subset presented as though it were the whole configuration.
- As a player, I can see the requested and selected direction, effective cost,
  category use, role, and evidence for every skill.
- As a player, every omitted or substituted reference skill has a typed reason
  such as unavailable direction, incomplete breakthrough, inner-power
  backlash, unmet weapon or trick requirement, active-role conflict, unknown
  evidence, or insufficient capacity.
- As a player, I can see whether unused capacity is intentional reserve,
  unsupported filler, or a consequence of the bounded search.
- As a player, I receive one authoritative selected loadout and one manual
  change plan; legacy calculations remain optional diagnostics.
- As an API consumer, I receive immutable typed reference, feasibility,
  deviation, selected-loadout, and search-coverage contracts.
- As a bilingual, keyboard, or narrow-screen user, I receive the same complete
  facts without relying on color or a wide matrix.

## Goals

1. Resolve the tactical rule set and versioned reference registry from the
   immutable snapshot version rather than an API hard-coded historical goal.
2. Capture the complete current-screen slot budget as first-class observation
   evidence, including used values, caps, generic allocation, provenance, and
   unavailable states.
3. Define a bounded complete reference-loadout objective across all five
   categories, exact directions, effective costs, roles, universal-slot
   allocation, preparation horizon, and stable semantic identity.
4. Evaluate the exact reference before generalized search and retain every hard
   feasibility result, including unknown and conflicting evidence.
5. Preserve all Epic 8 ownership, mastery, breakthrough, direction, raw-effect,
   backlash, active-role, inner-power, combat-requirement, effective-cost,
   category-capacity, and universal-slot gates.
6. Admit every feasible reference item as a bounded parity candidate even when
   it has no tactical role, without inventing combat value for it.
7. Select the closest feasible complete loadout using a disclosed deterministic
   order that cannot trade hard feasibility for visual similarity.
8. Make inner-power selection target-aware and reference-aware, including its
   category contributions and universal slots, rather than minimizing changes
   in isolation.
9. Guarantee cross-category coherence: the inner-power set, derived capacities,
   universal allocation, selected skills, tactical plan, comparison, and manual
   steps all describe the same loadout.
10. Replace dual visible recommendations with one authoritative complete result;
   keep legacy output only as explicitly labelled diagnostics during migration.
11. Explain exact matches, substitutions, omissions, direction changes, cost
   changes, capacity differences, and bounded-search limitations bilingually.
12. Verify the full Domain, Application, API, UI, localization, accessibility,
    safety, performance, and representative current-version vertical.

## Non-goals

- Guaranteeing that the reference configuration is feasible.
- Guaranteeing victory, predicting win probability, or simulating combat.
- Weakening a hard gate because a skill appears in the expert reference.
- Treating a localized name, category label, raw description, nearby ID, or
  historic behavior as current-version mechanical evidence.
- Automatically learning a new rule from one screenshot or battle outcome.
- Filling every unused slot with a skill that lacks a verified marginal role.
- Assuming that all equipped defense or agility skills are active at once.
- Persisting references, observations, or outcomes in the first delivery.
- Capturing screenshots, performing OCR, accepting uploads, or inspecting a
  live process.
- Equipping skills, changing practice direction, allocating universal slots,
  controlling combat, or modifying any game-owned or helper-derived source.
- Replacing Epic 8's causal tactical plan or target evidence model.

## Product principles

### Exact reference is evaluated first, never trusted blindly

The requested full loadout is a first-class candidate and must be evaluated
before bounded discovery. Its presence cannot prove that the character owns,
has mastered, can direct, can afford, or can execute any skill.

### Snapshot version selects rules before goals

The Application workflow reads one immutable snapshot, then resolves the exact
supported tactical rule set and full-loadout reference registry for that
snapshot version. An API default, localized target name, or historical goal set
cannot select current-version mechanics before that resolution.

### Hard feasibility precedes reference similarity

Reference similarity is a ranking objective only among feasible candidates. A
score cannot compensate for an unavailable Reverse direction, a breakthrough
outside the requested preparation horizon, current inner-power backlash,
missing weapon or trick, active-role conflict, unknown effective cost, or
exceeded capacity.

### Unknown requirements are not confirmed absence

Unavailable or conflicting weapon, trick, distance, resource, active-role, or
other requirement evidence remains typed through feasibility. It is never
converted to an empty collection and then reported as a confirmed unmet
requirement.

### Preparation readiness is separate from feasibility

`ReadyNow` means the current snapshot already proves that the selected skill
direction and effect can be used. `FeasibleAfterManualPreparation` is permitted
only when current evidence proves every required manual step, such as an
immediately available breakthrough into the requested direction. The effect is
not counted as current strength before those steps are completed. Missing future
book pages or an unverified target direction remain infeasible or unknown.

### Complete means all five categories from one result

The selected answer contains 內功、摧破、輕靈、護體、奇竅, derived category
capacities, universal-slot allocation, unused capacity, and the associated
tactical roles. A core counter package alone is not labelled a complete
loadout.

### Latest visible budgets remain authoritative

A clear current game screen outranks an older disk save for current equipped
skills and `used / cap` values. Source conflicts remain visible. Missing values
remain unavailable and are never reconstructed as certain merely because a
candidate happens to fit an inferred total.

### Inner power is part of the coupled search

An inner-power choice changes both its own category use and the capacities of
the other categories. It cannot be optimized independently, frozen solely to
reduce changes, or compared without recomputing the complete loadout.

### Nearest feasible is an auditable relationship

Every reference skill maps to an exact match, direction change, replacement,
omission, or unresolved state. Every selected extra skill maps to a verified
tactical purpose or typed contribution-equivalent reason. Aggregate similarity
never replaces item-level reasons.

### Reference membership is a bounded admission path

Every feasible reference item may enter parity search even when it has no
target tactical role. Only verified identity, cost, slot contribution,
compatibility, and other typed facts may give that item parity or capacity
value; it receives no invented threat coverage. A replacement must have a
verified role-equivalent purpose or a typed contribution-equivalent reason.

### One result is authoritative

The tactical selected loadout is the source of truth for the main comparison
and manual plan. A legacy recommendation may be exposed under a diagnostic
disclosure while migration is in progress, but it is never presented as a
second peer answer.

### Search is bounded without hiding the reference

The exact reference and deterministic mandatory variants are evaluated outside
general combination truncation, but never outside resource bounds. Reference
item count, deterministic variant count, total elapsed work, and cancellation
apply before and during general search. All option, combination, elapsed,
result, and cancellation bounds are disclosed. A truncated search cannot claim
that the returned candidate is globally closest.

### Game non-interference is permanent

Epic 9 follows
[ADR-0001](../../architecture/ADR-0001-absolute-game-non-interference.md).
All source access is guarded and read-only. UI actions describe manual changes
only.

## Product vocabulary

### Complete slot-budget observation

One immutable observation of used slots, displayed caps, unallocated universal
slots, known universal allocation, capture time, provenance, and evidence state
for all five categories. The displayed-budget set is either complete or
unavailable; source conflicts remain explicit.

### Full-loadout reference

A user-selected or scenario-provided immutable objective containing expected
skills, directions, costs, category membership, role intent, capacity targets,
universal allocation, preparation horizon, evidence, and stable identity. It is
validated against explicit reference-size bounds and is not an assertion of
current feasibility.

### Reference feasibility result

The exact reference evaluated through every hard gate from one evidence
snapshot. Each skill and coupled category constraint produces satisfied,
unsatisfied, unknown, unsupported, or conflicting status with typed evidence.

### Execution readiness

- `ReadyNow`: every selected current effect and execution condition is already
  established by the request snapshot.
- `FeasibleAfterManualPreparation`: every missing current condition has a
  verified, finite manual step available now; those effects remain inactive
  until the steps are completed.

### Complete selected loadout

One feasible five-category configuration, its derived budgets, universal-slot
allocation, active-role choices, tactical role coverage, manual preparation,
and selection diagnostics. Every downstream view uses this same identity and
fingerprint.

### Loadout deviation

An immutable relationship from one reference item or budget to the selected
result. Kinds include exact match, changed direction, replacement, omission,
selected extra, changed effective cost, changed universal allocation, changed
capacity, and unresolved evidence.

### Selection mode

- `ExactReference`: every requested item, direction, effective cost, capacity,
  and required allocation is feasible within the requested preparation horizon
  and selected; execution readiness is reported separately.
- `ClosestFeasible`: at least one requested fact cannot be selected; deviations
  and the search-completeness state are mandatory.
- `NoFeasibleCompleteLoadout`: no complete candidate satisfies the hard gates
  within the supported evidence and bounds.

## Selection semantics

Candidate comparison is lexicographic. Later stages never override an earlier
stage:

1. pass every hard feasibility gate;
2. satisfy mandatory verified target-counter invariants;
3. maximize exact reference identity and direction matches;
4. minimize severity-weighted typed deviations;
5. maximize verified execution reliability and non-duplicate tactical value;
6. use available category capacity where a verified role has marginal value;
7. minimize manual changes from the current equipped loadout; and
8. apply stable semantic identity as the final deterministic tie-break.

The result reports component values and the first search bound that prevented a
complete closest-candidate claim. No opaque combined number is presented as a
probability, confidence of victory, or proof of optimality.

## Motivating reference scenario

The first representative scenario uses the following expert reference. It is a
test objective, not a hard-coded production answer and not proof that the
current character can use every requested direction.

| Category | Displayed cap | Reference skills and directions | Expected use |
|---|---:|---|---:|
| 內功 | 6 | 沛然訣; 逆犼母功; 羅漢功; 十三太保橫練功; 鐵鼎金身功; 逆封口固氣法 | 6/6 |
| 摧破 | 10 | 逆金猊鎮魔刀 3; 逆老君拂塵功 2; 逆斬鰲刀法 2; 逆羅剎刀法 1; 逆開山快刀 1 | 9/10 |
| 輕靈 | 7 | 逆萬花聽雨式 3; 逆五鬼步 1; 逆御風符 1; 逆鐵橋功 1; 逆橫江鎖 1 | 7/7 |
| 護體 | 9 | 逆即身成佛 3; 逆鬼降大法 3; 水火硬氣功 1; 逆拿脈功 1 | 8/9 |
| 奇竅 | 4 | 正墨玉功 1; 逆冰清玉潔 1; 逆三部九候法 1; 正兵聞拙速 1 | 4/4 |

The source evidence currently establishes these important boundaries:

- clear current-screen values are authoritative for the displayed
  `6 / 10 / 7 / 9 / 4` caps;
- the six reference inner powers have static cost 1 each in the verified local
  catalogue;
- their verified static contributions total 摧破 `+6`, 輕靈 `+1`, 護體
  `+7`, 奇竅 `+0`, and universal `+5` before other observed modifiers;
- any additional observed universal or category modifier must retain its own
  provenance instead of being attributed to a guessed source;
- the all-conditions-satisfied golden reference defines universal allocation of
  摧破 `+2`, 輕靈 `+4`, 護體 `+0`, and 奇竅 `+2`, for a generated total of
  `8` and unallocated total of `0`;
- the current evidence proves the displayed caps and unallocated `0`, but does
  not prove whether the remaining difference beyond the six inner powers'
  verified universal `+5` comes from additional universal slots,
  category-specific modifiers, or both, so the current-evidence case cannot
  claim `ExactReference` until those sources and allocations have typed
  provenance;
- the latest verified player evidence does not currently establish usable
  Reverse 老君拂塵功 or Reverse 即身成佛; and
- current inner-power backlash can make an otherwise learned active skill
  infeasible.

Therefore the exact reference succeeds only when the request snapshot proves
all required directions, breakthroughs, effects, execution conditions, costs,
and budgets within the requested preparation horizon. A verified manual
breakthrough may yield `ExactReference` with
`FeasibleAfterManualPreparation`, but its effect remains unavailable until the
step completes. Otherwise the expected outcome is `ClosestFeasible` with
explicit substitutions. For example, unavailable Reverse 老君拂塵功 must not
silently become its Direct direction or retain its Reverse effect; the result
must state the unavailable direction and identify the selected recovery
substitute.

## Functional scope

### 1. Observation completeness

Extend the current-screen observation workflow to collect, validate, clear,
and atomically apply all displayed category use and caps plus universal-slot
facts. Reuse the existing API `DisplayedSlotBudgets` capability rather than
introducing a UI-only representation.

### 2. Reference objective and identity

Add presentation-neutral Domain and API contracts for complete reference
categories, skill directions, effective costs, role intents, capacity targets,
universal allocation, preparation horizon, evidence, validation, canonical
ordering, and stable fingerprints.

### 3. Exact feasibility and deviations

Evaluate the exact reference through the established feasibility services and
return item-level and coupled-budget results. Do not duplicate direction,
breakthrough, backlash, requirement, effective-cost, or capacity logic in the
UI or a parallel optimizer. Add the typed adapter required to preserve unknown
and conflicting requirement evidence instead of converting it to empty sets.

### 4. Coupled complete-loadout search

Search inner-power choices and downstream categories as one bounded problem.
Evaluate the exact reference first, then deterministic mandatory variants, then
general feasible combinations. The candidate universe includes feasible
reference items for parity even without a tactical role, plus learned skills
with exact verified roles for tactical substitution. Preserve target-aware
pruning and all search coverage diagnostics.

### 5. Reference-aware selection

Apply the documented lexicographic decision order. Retain tactical invariants
from Epic 8 while making reference parity and deviation severity explicit.
Unused capacity has no positive value unless a verified reserve or marginal
role supports it.

### 6. Coherent Application and API result

Produce one response containing the current loadout, reference objective,
reference feasibility, authoritative selected complete loadout, tactical plan,
deviations, comparison, manual changes, evidence, and search diagnostics from
one immutable snapshot. Resolve the supported tactical rule and reference
registry after reading that snapshot; the API cannot hard-code the historical
magic-sound goals.

### 7. Unified bilingual UI

Show one primary complete recommendation with `Exact reference` or `Closest
feasible` status. Present the five category rows, costs, use and cap, universal
allocation, substitutions, reasons, and manual steps. Move legacy output to a
labelled diagnostic disclosure until it can be removed safely.

### 8. Verification and lifecycle

Cover Domain, Application, API, UI, localization, accessibility, bounds,
cancellation, determinism, snapshot coherence, guarded read-only integration,
and the representative current-version scenario. Close the epic only after a
manual bilingual wide and narrow review.

## User-visible states

- complete displayed budgets confirmed, conflicting, or unavailable;
- snapshot version supported with a matching rule and reference registry, or
  explicitly unsupported;
- reference absent, valid, invalid, incomplete, or version unsupported;
- exact reference feasible and selected;
- exact reference infeasible with one or more typed hard-gate failures;
- closest feasible result with complete search;
- closest feasible result with option, exploration, time, or result truncation;
- no feasible complete result under current evidence and bounds;
- skill exact match, direction change, replacement, omission, selected extra,
  or unresolved;
- category exact, under target, over target, capacity conflict, or unavailable;
- universal allocation exact, changed, conflicting, or unavailable;
- selected loadout ready now or feasible after verified manual preparation;
- legacy diagnostic available or unavailable; and
- request cancelled or source changed without publishing a mixed result.

## Epic acceptance criteria

- [x] The UI captures and submits all five displayed `used / cap` values and
      universal-slot evidence through the existing observation contract.
- [x] Missing, stale, unsupported, and conflicting budget facts remain explicit
      and never become inferred satisfied capacity.
- [x] A complete reference objective has immutable typed contracts, validation,
      preparation horizon, size bounds, canonical ordering, provenance, and
      stable fingerprints.
- [x] The immutable snapshot version selects the tactical rule and reference
      registry; the API does not hard-code historical magic-sound goals.
- [x] The exact reference is evaluated before generalized bounded search.
- [x] Every reference skill passes the same ownership, mastery, breakthrough,
      direction, raw-effect, backlash, active-role, inner-power, requirement,
      cost, category-capacity, and universal-slot gates as any other candidate.
- [x] Inner-power selection and its downstream capacities are solved as one
      coherent loadout problem.
- [x] Every feasible reference item has a bounded parity admission path even
      without a tactical role, while only verified typed facts give it value.
- [x] Unknown or conflicting requirement evidence remains distinct from
      confirmed absence throughout feasibility and search.
- [x] Ready-now and feasible-after-manual-preparation results remain distinct;
      an uncompleted effect is never counted as current strength.
- [x] `ExactReference`, `ClosestFeasible`, and
      `NoFeasibleCompleteLoadout` have typed, deterministic semantics.
- [x] Every changed or missing reference item and every selected extra has an
      item-level typed reason and evidence.
- [x] Mandatory verified tactical invariants cannot be traded for reference
      similarity or fewer manual changes.
- [x] The exact reference and deterministic mandatory variants are evaluated
      independently of general option and combination truncation but remain
      subject to reference-size, variant-count, elapsed, and cancellation
      bounds.
- [x] Search diagnostics disclose completeness, pruning, option, exploration,
      elapsed, result, and cancellation states without claiming global
      optimality after truncation.
- [x] One selected complete-loadout identity drives tactical steps, comparison,
      deviations, and manual preparation across Domain, Application, API, and
      UI.
- [x] The primary UI contains one authoritative result and labels any legacy
      output as diagnostic rather than a competing recommendation.
- [x] English and Traditional Chinese wide and narrow layouts expose the same
      complete facts, keyboard order, focus behavior, and live announcements.
- [x] The motivating reference scenario proves exact-reference behavior when
      all conditions are satisfied and closest-feasible behavior when Reverse
      direction, breakthrough, backlash, or capacity conditions fail.
- [x] The exact-reference fixture pins generated universal total, contribution
      sources, per-category allocation, unallocated amount, and provenance;
      incomplete current evidence cannot assert an exact match.
- [x] Automated and representative verification proves determinism, bounded
      behavior, snapshot coherence, and absolute source non-interference.
- [x] No result claims victory probability or introduces game control,
      screenshot capture, OCR, persistence, or mutation capability.
- [ ] The product owner records the Epic 9 completion decision.

## Risks and mitigations

| Risk | Mitigation |
|---|---|
| A reference becomes an undocumented hard-coded answer | Represent it as an input/scenario objective with stable IDs and typed evidence |
| Similarity overrides feasibility | Use lexicographic hard gates before any parity component |
| Inner-power and category optimizers disagree | Search and fingerprint the complete coupled loadout as one candidate |
| Current-screen caps conflict with an older save | Preserve both sources and apply documented latest-screen precedence |
| Unknown generic-slot sources are guessed | Retain unattributed observed modifiers with provenance and an unavailable derivation |
| Search bounds exclude the requested answer | Evaluate the exact reference and mandatory variants before generalized search |
| Reference pre-search work becomes unbounded | Validate reference size, cap deterministic variants, and apply elapsed and cancellation bounds to all work |
| Reference-only skills disappear after one failure | Admit feasible reference items for parity without inventing tactical value |
| Missing weapon or trick data becomes confirmed absence | Preserve typed availability and conflicts through requirement evaluation |
| API applies historical goals to current data | Resolve rules and references from the immutable snapshot version in Application |
| Manual breakthrough is treated as current strength or rejected entirely | Report readiness separately and require verified manual preparation steps |
| A closest result is called globally optimal after truncation | Report bounded completeness and avoid global-optimum wording |
| UI continues to show two peer recommendations | Establish one authoritative complete result and demote legacy output to diagnostics |
| Filler skills create unsupported value | Require a verified marginal role or leave capacity explicitly unused |
| Reference text is mistaken for current availability | Re-run exact version, direction, breakthrough, and execution gates per request |
| Feature drifts into automated configuration | Keep all actions manual and enforce ADR-0001 through architecture tests |

## Delivery reference

Implementation order and item-level acceptance evidence are tracked in
[the Epic 9 backlog](./BACKLOG.md).

Epic 9 is a corrective product expansion after Epic 8. It does not reopen the
approved Epic 8 tactical vertical or invalidate E8-F01 through E8-F07; it adds
an explicit reference-parity objective, complete observation input, and one
authoritative result contract on top of those foundations.
