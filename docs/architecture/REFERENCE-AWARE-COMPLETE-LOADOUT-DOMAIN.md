# Reference-aware complete-loadout Domain

**Backlog item:** E9-002
**Status:** Complete
**Namespace:** `TaiWu.Domain.CompleteLoadouts`

## Outcome

Epic 9 has presentation-neutral, immutable contracts for a five-category
reference objective, exact-reference feasibility, a selected complete loadout,
typed deviations, execution readiness, search completeness, and the final
selection state. The contracts contain no localized display labels, capture
times, paths, framework types, or mutable source objects.

The contracts validate their own structural invariants before E9-003 performs
any player- or target-specific feasibility work. A caller cannot construct an
`ExactReference`, `ClosestFeasible`, or `NoFeasibleCompleteLoadout` result whose
selection, feasibility, readiness, or selected-loadout state contradicts its
mode.

## Contract map

| Concern | Contract | Key invariant |
|---|---|---|
| Source and bounds | `CompleteLoadoutReferenceSource`, `CompleteLoadoutReferenceLimits` | Verified target, API request, and sanitized fixture are distinct source kinds; the default reference limit is 32 items. |
| Objective | `CompleteLoadoutReference` | Exactly one objective exists for each of 內功、摧破、輕靈、護體、奇竅; skill identities are globally unique. |
| Item parity | `CompleteLoadoutReferenceItem` | Stable skill ID, normalized direction requirement, typed effective-cost expectation, and at least one typed role intent are required. |
| Typed absence | `CompleteLoadoutDirectionRequirement`, `CompleteLoadoutEffectiveCostExpectation`, `CompleteLoadoutBudgetTarget`, `CompleteLoadoutUniversalTarget` | `AnyVerified`, `Unknown`, and `Unavailable` are explicit states and never sentinel values. |
| Exact feasibility | `CompleteLoadoutReferenceFeasibility`, `CompleteLoadoutFeasibilityFact` | Satisfied, unsatisfied, unknown, unsupported, and conflicting evidence remain distinct. |
| Selected candidate | `CompleteSelectedLoadout` | All five categories, explicit selected directions and costs, known derived budgets, universal allocation, active-role choices, unused capacity, and tactical-role coverage are coherent. |
| Difference | `CompleteLoadoutDeviation` | Factory methods create only valid exact, direction, replacement, omission, extra, cost, allocation, capacity, or unresolved differences. |
| Readiness | `CompleteLoadoutExecutionReadiness` | `ReadyNow` alone exposes current effects; preparation-dependent readiness requires one or more verified manual steps and keeps effects unavailable now. |
| Search coverage | `CompleteLoadoutSearchCompleteness` | Exhaustive, bounded, and cancelled searches are separate states; only non-exhaustive states carry a termination reason. |
| Authoritative result | `CompleteLoadoutResult` | Selection mode, exact feasibility, selected candidate, deviations, readiness, and completeness form one semantic result. |

## Reference validation boundary

Construction rejects the objective before feasibility when any of these
conditions is present:

- an unknown category or normalized direction enum value;
- a missing or duplicate category objective;
- a duplicate skill identity within or across categories;
- a required category with no items;
- an item whose category differs from its owning objective;
- an invalid known cost, negative budget value, use above capacity, or a known
  category use that differs from the sum of all known item costs;
- an inconsistent universal allocation; or
- an item count above the configured limit.

Optional empty categories and unavailable budget or allocation targets remain
valid typed objectives. An `AnyVerified` reference direction accepts any
explicit normalized selected direction, including `Neutral`; an `Unknown`
direction cannot produce an exact match.

## Selected-loadout invariants

`CompleteSelectedLoadout` requires exactly one category selection for every
category. Selected skill IDs are globally unique and each selected skill has an
explicit `Direct`, `Reverse`, or `Neutral` direction and positive effective
cost. Every derived budget has available usage equal to the selected effective
cost sum for that category.

Active defense and active agility are separate choices. A selected active role
must reference a selected skill in the corresponding category and that skill
must carry the matching `TacticalRoleUseKind`. One skill cannot occupy both
active roles. Tactical-role coverage may reference only skills in the selected
loadout. Unused capacity is derived for every category and stored in canonical
category order.

## Selection and readiness compatibility

| Selection mode | Exact feasibility | Selected loadout | Required deviation shape | Readiness |
|---|---|---|---|---|
| `ExactReference` | `Satisfied` | Required and exact | One `ExactMatch` per reference item | `ReadyNow` or, when the reference horizon permits it, `FeasibleAfterManualPreparation` |
| `ClosestFeasible` | Not `Satisfied` | Required | At least one material non-exact deviation | `ReadyNow` or `FeasibleAfterManualPreparation` |
| `NoFeasibleCompleteLoadout` | Not `Satisfied` | Forbidden | No selected-skill deviation | `NotFeasible` |

The reference horizon is independent of selection mode. A `ReadyNowOnly`
objective rejects preparation-dependent results. A verified-manual-preparation
objective may still return `ReadyNow` when no step is needed. Preparation steps
are semantic inputs, canonically ordered, and cannot claim that their effects
are already available.

## Canonical ordering and fingerprints

All externally supplied collections are copied to immutable arrays, checked for
null and duplicate identities, and sorted by stable semantic identity. Category
and skill collections use category and numeric skill order. Evidence references
and role identities use ordinal stable-key order.

Each aggregate exposes an uppercase SHA-256 fingerprint. Reference, selected
loadout, feasibility, readiness, search completeness, and final-result
fingerprints include all fields that can change feasibility, parity, or
selection, including:

- source kind, stable source identity and version;
- preparation horizon and reference-size bound;
- category requirement, budget, skill, direction, cost and role intent;
- universal allocation, selected directions and costs, active roles, unused
  capacity and tactical coverage;
- feasibility statuses and evidence identities;
- deviation facts, selection mode, preparation steps and search termination.

Localized names, diagnostics and capture time have no contract fields and
therefore cannot affect equality or fingerprints. Evidence fields accept stable
evidence identities rather than a dedicated filesystem-path type. Aggregate
record equality and hash codes use the semantic fingerprint, so reordered
equivalent inputs remain equal.

## Dependency boundary

The new contracts reference only Domain types from `CombatSnapshots` and
`TacticalCombat`. They do not reference Application, Infrastructure, ASP.NET,
Blazor, filesystem, process, reflection, screenshot/OCR, or GameData types.

E9-003 now consumes `CompleteLoadoutReference` and produces a
`CompleteLoadoutExactReferenceEvaluation` by reusing existing coupled hard
gates. Unknown, unsupported, and conflicting facts remain typed instead of
becoming false or empty values; see
[Reference-aware exact feasibility](REFERENCE-AWARE-EXACT-FEASIBILITY.md).
E9-004 and E9-005 should construct `CompleteSelectedLoadout` and typed
deviations; E9-006 should be the first layer to assemble the final
`CompleteLoadoutResult` in the live workflow.

## Verification

Focused Domain tests cover source distinctions, typed absence, invalid enums,
duplicates, cost and budget validation, the 32-item bound, all five feasibility
states, canonical equality, active-role and budget invariants, every deviation
kind, readiness, search completeness, contradictory result states, and
fingerprint sensitivity. The focused suite contains 22 passing tests; the full
solution run contains 1,663 passing tests, no failures, and 25 guarded
local-data integration skips.
