# E9-000 reference-aware complete-loadout evidence

**Status:** Complete

**Backlog item:** E9-000

**Observed:** 2026-08-22

**Machine-readable record:**
[E9-000-reference-aware-complete-loadout-metadata.json](./evidence/E9-000-reference-aware-complete-loadout-metadata.json)

## Decision

Epic 9 may proceed with the complete expert reference as an objective, subject
to the independent reference and search bounds recorded below.

The evidence does **not** prove that the current player can equip the exact
reference. The exact golden case is a sanitized synthetic fixture. Current
evidence instead requires `ClosestFeasible` because the provenance of part of
the displayed capacity is unavailable, required Reverse directions are not all
available, and a verified active-skill backlash gate remains relevant.

The first delivery must therefore:

1. evaluate the exact reference before general option or combination pruning;
2. keep reference identity parity separate from versioned tactical value;
3. solve inner powers, their contributions, universal allocation, and all four
   downstream categories as one candidate;
4. preserve unknown and conflicting evidence through feasibility; and
5. return one authoritative complete-loadout result with typed deviations.

## Method and non-interference

The inspection used only read-only sources and repository code:

- the current recommendation UI, API mapping, rule registry, legacy optimizer,
  tactical discovery, search, and Epic 8 golden fixtures were inspected;
- the helper catalogue was queried through its supplied script using SQLite
  `mode=ro&immutable=1`;
- the latest confirmed current-screen values and the combat-loadout skill's
  current profile were reconciled with older guarded Epic 8 evidence; and
- the supplied save inspector was invoked once but failed during interpreter
  compilation before producing a usable fresh projection.

The save-inspector failure is recorded as
`INSPECTOR_INTERPRETER_COMPILATION_UNSUPPORTED`. It does not authorize any new
player fact, direction, or future breakthrough. No workaround modified the
inspector, save, GameData, helper database, cache, running process, or in-game
state.

Only stable IDs, versions, aggregate values, typed evidence states, and
sanitized conclusions are committed. No save path, save hash, character or
target identity, screenshot, or proprietary raw description is committed.

## Current implementation trace

| Concern | Current path | Observed behavior | Epic 9 requirement |
|---|---|---|---|
| UI observation | `TaiWuAPI/Components/Pages/CombatRecommendation.razor:103` and `:790` | The page collects equipped skills and generic allocation. `CreateObservation()` does not populate the five displayed `used / cap` values. | E9-001 must collect and atomically map the complete five-category set and universal facts. |
| Existing budget API | `TaiWuAPI/Contracts/CombatRecommendations/CombatRecommendationApiRequest.cs:132` and `:179` | `DisplayedSlotBudgets` already maps an optional all-five-category `DisplayedSlotBudgetSetRequest`. | Reuse this contract; do not add a presentation-only budget model. |
| Tactical presentation | `TaiWuAPI/Components/Pages/CombatRecommendation.razor:295` | The coherent tactical response is rendered through `TacticalCombatPlan`. | This becomes part of the single authoritative complete result in E9-006. |
| Legacy presentation | `TaiWuAPI/Components/Pages/CombatRecommendation.razor:303` and `:620` | The same request maps `tactical.LegacyRecommendation` to the legacy model and renders `LoadoutComparisonMatrix` as a peer recommendation. | Replace the two meanings atomically after the reference result exists; do not remove the current surface in E9-001. |
| API target goals | `TaiWuAPI/Contracts/CombatRecommendations/TacticalCombatApiRequest.cs:24` | Request validation and goal selection are stamped with the historical magic-sound rule even when a current rule exists. | Select a snapshot-version registry entry first, then obtain that exact rule set's goals and fingerprint. |
| Exact rule lookup | `src/TaiWu.Domain/TacticalCombat/VerifiedTacticalCombatRuleSets.cs:23` | `ResolveExact` can select `CurrentLaterMagicSound` for the exact current version, but the API has already chosen historical goals. | Registry selection must be one atomic `(GameData version, rule fingerprint, goals, mechanics)` decision. |
| Legacy inner-power selection | `src/TaiWu.Domain/CombatRecommendations/NeigongLoadoutOptimizer.cs:64` and `:95` | It prefers retained current skills, fewer changes, fewer inner powers, more remaining outer capacity, then stable IDs. | Preserve these as prior optimizer factors; they are not complete-reference ranking by themselves. |
| Epic 8 tactical selection | `src/TaiWu.Domain/TacticalCombat/TacticalLoadoutSearch.cs` | It selects a bounded target-role tactical core. The E8 current golden package contains eight skills, not the 24-item complete reference. | Preserve its tactical factors inside the coupled complete search; do not label the intentional tactical core a defect. |
| Candidate admission | `TacticalLoadoutSearch` discovery/admission path | General options are version-matched admitted tactical roles. Currently equipped retained-only entries are fixed separately. No reference-only identity path exists. | Add a deterministic union of feasible reference parity, tactical substitutions, and retained baseline items with an admission reason. |
| Requirement evidence | `TacticalLoadoutSearch.cs:497` | Unavailable weapon, trick, resource, and related collections can become empty collections. | Carry available, unavailable, unsupported, and conflicting states to shared hard gates. |

This trace explains the visible difference between the eight-skill tactical core
and the 24-skill expert reference: the current product is answering a narrower
target-role question and then showing a separate legacy recommendation. It is
not yet evaluating complete reference parity.

## Current bounds and search behavior

The current API default is:

| Bound | Current value |
|---|---:|
| Maximum general options | 16 |
| Maximum explored combinations | 65,536 |
| Maximum elapsed time | 2,000 ms |
| Maximum returned results | 256 |

General options are ordered deterministically and explored only within those
bounds. A bound hit must not be presented as proof of exhaustive search or
optimality. There is currently no independent maximum reference size, no
deterministic pre-search reference-variant bound, and no exact-reference pass
outside the general option/combinations budget.

## Catalogue boundary

The helper catalogue manifest reports:

| Field | Value |
|---|---|
| Schema version | 4 |
| Catalogue GameData version | `1.0.0` |
| Catalogue GameData fingerprint | `6EA75645…7E4DE` |
| Importer version | 3 |
| Built at | `2026-08-05T18:10:42.1539545+00:00` |
| Skill definitions | 946 |
| Legendary-book effect rows | 84 |
| Warnings / errors | 4 / 0 |
| Open mode | Read-only and immutable |

The catalogue authorizes stable identity, normalized category, static grid
cost, raw Direct/Reverse effect IDs, and inner-power slot contributions. It
does not authorize current player ownership, current direction, mastery,
legendary placement, active feasibility, or current-version behavior.

The current verified tactical rule is keyed by GameData product version
`1.0.0+3918df411fc7c67fdc7f0094ca8619eacfe9da20` and semantic fingerprint
`64051C12…ECD5D`. Catalogue identity and verified behavior remain separate
sources even where their stable IDs agree.

## Sanitized expert reference

Localized names below are display labels only. `Skill ID`, normalized category,
direction requirement, raw effect IDs, and static cost carry identity. For a
reference entry marked `Any verified`, the reference did not prescribe a
direction; the selected item must still have an explicit feasible normalized
`Direct`, `Reverse`, or `Neutral` state. This is not permission to treat an
unknown direction as feasible.

| Category | Skill ID | Display label | Direction requirement | Static cost | Direct / Reverse effect | Reference role intent |
|---|---:|---|---|---:|---|---|
| 內功 | 0 | 沛然訣 | Any verified | 1 | 106 / 832 | Universal capacity source |
| 內功 | 105 | 犼母功 | Reverse | 1 | 97 / 823 | Category capacity source |
| 內功 | 5 | 羅漢功 | Any verified | 1 | 1 / 727 | Category capacity source |
| 內功 | 41 | 十三太保橫練功 | Any verified | 1 | 36 / 762 | Category capacity source |
| 內功 | 42 | 鐵鼎金身功 | Any verified | 1 | 37 / 763 | Category capacity source |
| 內功 | 40 | 封口固氣法 | Reverse | 1 | 35 / 761 | Category capacity source |
| 摧破 | 604 | 金猊鎮魔刀 | Reverse | 3 | 338 / 1064 | Threat suppression |
| 摧破 | 686 | 老君拂塵功 | Reverse | 2 | 696 / 1422 | Combat-start mark removal |
| 摧破 | 602 | 斬鰲刀法 | Reverse | 2 | 336 / 1062 | Reference parity only pending a versioned role |
| 摧破 | 616 | 羅剎刀法 | Reverse | 1 | 525 / 1251 | Reverse recovery cast intent |
| 摧破 | 599 | 開山快刀 | Reverse | 1 | 333 / 1059 | Reverse recovery cast intent |
| 輕靈 | 134 | 萬花聽雨式 | Reverse | 3 | 247 / 973 | Resonance-duration mitigation |
| 輕靈 | 150 | 五鬼步 | Reverse | 1 | 263 / 989 | Mobility fallback intent |
| 輕靈 | 151 | 御風符 | Reverse | 1 | 264 / 990 | Enemy-cast constraint intent |
| 輕靈 | 147 | 鐵橋功 | Reverse | 1 | 260 / 986 | Reference parity only pending a versioned role |
| 輕靈 | 148 | 橫江鎖 | Reverse | 1 | 261 / 987 | Retreat-counter intent |
| 護體 | 295 | 即身成佛 | Reverse | 3 | 193 / 919 | Active mark removal |
| 護體 | 303 | 鬼降大法 | Reverse | 3 | 201 / 927 | Active-defense fallback |
| 護體 | 2 | 水火硬氣功 | Any verified | 1 | 1739 / 1740 | Opening-defense intent |
| 護體 | 289 | 拿脈功 | Reverse | 1 | 187 / 913 | Counterattack-recovery intent |
| 奇竅 | 267 | 墨玉功 | Direct | 1 | 165 / 891 | Mark-duration mitigation |
| 奇竅 | 265 | 冰清玉潔 | Reverse | 1 | 163 / 889 | Mind-defense intent |
| 奇竅 | 280 | 三部九候法 | Reverse | 1 | 178 / 904 | Close-range defense intent |
| 奇竅 | 252 | 兵聞拙速 | Direct | 1 | 150 / 876 | Reference parity only pending a versioned role |

`Reference parity only` means that a feasible item may preserve requested
identity and verified cost or contribution. It receives no invented threat
coverage, tactical score, or role equivalence until a version-matched verified
rule supplies that meaning.

## Capacity proof and unresolved provenance

The six reference inner powers have total static cost `6` and these catalogue
contributions:

| Source | 摧破 | 輕靈 | 護體 | 奇竅 | 萬用 |
|---|---:|---:|---:|---:|---:|
| Six reference inner powers | 6 | 1 | 7 | 0 | 5 |
| Base downstream capacity | 2 | 2 | 2 | 2 | — |
| Capacity before universal allocation | 8 | 3 | 9 | 2 | 5 attributed |

The outer reference costs are `9 / 7 / 8 / 4`. Its target displayed capacities
are `10 / 7 / 9 / 4`, with inner power `6 / 6`.

The all-conditions-satisfied golden fixture pins:

- generated universal total `8`;
- catalogue-confirmed reference-inner-power source
  `REFERENCE-INNER-POWER-UNIVERSAL = 5`;
- synthetic fixture-only source `E9-SYN-U-001 = 3`;
- allocation 摧破／輕靈／護體／奇竅 `2 / 4 / 0 / 2`; and
- unallocated universal `0`.

This produces capacities `10 / 7 / 9 / 4` exactly. `E9-SYN-U-001` is a test
identity only and cannot authorize a production mechanic.

The current screen confirms capacities `6 / 10 / 7 / 9 / 4`, current usage
`6 / 9 / 6 / 8 / 3`, and unallocated universal `0`. It does **not** expose the
generated universal total, allocation by category, or all category-specific
modifier sources. The catalogue attributes only five universal slots to the
reference inner powers. Therefore the remaining observed source identity is
`Unavailable`; the current-evidence case cannot assert `ExactReference` by
assuming that the synthetic `+3` source exists.

An older guarded Epic 8 capture reported budgets `6 / 9 / 6 / 10 / 5` and
generic allocation `1 / 3 / 1 / 3`. It is retained as older evidence, not
merged with the later current screen. The later clear screen wins for current
displayed values, while the conflict remains inspectable.

## Player feasibility and readiness boundary

| Boundary | Current decision |
|---|---|
| Reverse 老君拂塵功 (`686`) | Unavailable for the exact current objective. The existing read pages can form Direct only; a future Reverse page is not an immediate manual preparation. |
| Reverse 即身成佛 (`295`) | Required Reverse direction is not established by current-profile evidence. An older sanitized fixture that can prepare Reverse is not proof for the current player. |
| Reverse 御風符 (`151`) and Reverse 冰清玉潔 (`265`) | Sanitized guarded fixtures demonstrate the shape of `FeasibleAfterManualPreparation`; the effect must not count until the player completes the verified breakthrough. |
| Active pure-element backlash | A guarded fixture rejects active `686` with `INNER_POWER_BACKLASH_ON_USE`. An equipped inner power is not automatically subject to the same active-use exclusion. |
| Mastery | Static reference cost is not an effective-cost claim. Reduce by one, with minimum one, only when exact current mastery is verified. |
| Legendary placement | Fixed cost one applies only with an exact saved assignment. Missing evidence cannot receive the discount. |
| Active defense and agility | Only one active defense and one active agility effect may be selected for the corresponding active role at a time; alternatives are not summed. |
| Future pages or resources | Future/unread breakthrough pages and unobserved combat resources are unavailable or unknown, never ready now. |

Readiness is independent of selection mode:

- `ReadyNow` requires completed, verified direction and every hard gate now;
- `FeasibleAfterManualPreparation` requires proof that preparation is
  immediately available and existing read pages can form the exact direction;
- future prerequisites remain unsatisfied; and
- missing or conflicting evidence remains typed and cannot satisfy an effect.

## E9-003 exact-reference feasibility evidence

The implemented Domain evaluator consumes one immutable reference, player
snapshot, projected tactical context, and exact tactical rule resolution. The
Application boundary rejects a context whose source-revision fingerprint does
not equal the supplied snapshot. Evaluation iterates the reference directly,
so the 32-item reference bound and cancellation token apply before general
candidate-discovery or combination limits.

Each result fact records a typed hard-gate kind, stable reason, evidence,
limitation, category, and every affected reference skill. Direction failure
does not stop independent mastery, legendary, effective-cost, universal, or
capacity evaluation; the multi-failure scenario therefore retains all known
reasons.

| Scenario evidence | Implemented result |
|---|---|
| Exact stable IDs, normalized directions, costs, universal allocation, and five budgets | `Satisfied`, `ReadyNow`, five resolved categories |
| Completed verified direction | `ReadyNow` |
| Immediately formable requested breakthrough under the preparation horizon | `Satisfied`, `FeasibleAfterManualPreparation`; role effect omitted from current assignments until the step is completed |
| Same breakthrough under `ReadyNowOnly` | `Unsatisfied`, `NotFeasible` |
| Future/unread breakthrough or currently formable wrong direction | `Unknown` or `Unsatisfied`; no resolved selected direction |
| Raw `Neutral` snapshot value | Remains normalized `Neutral`; never aliases Direct, Reverse, or pending breakthrough |
| Active-use element equals current backlash element | `INNER_POWER_BACKLASH_ON_USE`, `Unsatisfied`; reference-parity inner power remains outside the active-use gate |
| Two different active-agility requirements | `ACTIVE_AGILITY_ROLE_CONFLICT` with both affected reference IDs |
| Empty observed weapon/resource/trick-manual condition or invalid distance | `Unsatisfied` |
| The same input not captured | `Unknown` |
| Conflicting observed active role | `Conflicting` |
| Unsupported exact source/rule version | `Unsupported` |
| Inner-power generic contribution disagrees with the reference universal total | `COUPLED_UNIVERSAL_TOTAL_MISMATCH`; downstream category derivation is not accepted |

All five derived category budgets use the authoritative observed current
budget and universal allocation as the baseline, then apply only typed inner
power contributions, verified mastery, and exact legendary assignments. A
missing or conflicting baseline remains unresolved; it is not replaced by an
arithmetic guess.

## E9-004 coupled-search evidence

The implemented complete search keeps the reference-first decision boundary
from E9-003 and adds two later phases. Deterministic single-item direction,
same-purpose tactical, and contribution-equivalent inner-power repairs run
before the bounded general powerset. Two simultaneous reference failures are
not misreported as a single repair: they remain visible in exact feasibility
and are combined only by general search.

Every candidate carries its admission evidence. Reference-only identities do
not receive a tactical role. A role replacement is admitted only when the
exact current rule resolution exposes the same typed purpose. An inner-power
replacement without a role requires exact typed contribution and cost
equality; the candidate then recomputes universal total and all downstream
budgets before it can be retained.

The test fixture proves the following boundaries:

| Search scenario | Result |
|---|---|
| Exact five-category reference with general option and combination limits of one | Exact candidate is retained first; both later truncations are reported |
| One unavailable requested direction | Deterministic variant repairs it before general search |
| Two unavailable requested directions | No single variant is retained; one coupled general candidate repairs both |
| Equal-cost inner power with identical typed contribution | Replacement is admitted without invented tactical value and downstream usage is recomputed |
| Current roles `686` and `602` under the same version-matched recovery purpose | `602` may replace reference role `686`; unrelated purposes cannot satisfy the mandatory role |
| Two retained assistance identities equal in role, contribution, and cost | Canonical dominance retains one and reports the removed identity, rule, dominator, and per-rule count |
| Active agility role `134` | Selected loadout names `134` as the one active agility choice; the role is not summed passively |
| Reference, variant, option, combination, elapsed, result, or cancellation limit | Coverage reports the exact terminator and completeness is false |

Discovery runs inside the same clock and cancellation token when it is not
already supplied as a coherent snapshot. Repeated stable input produces the
same candidate fingerprints, phase order, pruning evidence, coverage
fingerprint, and result fingerprint.

## E9-005 selection and deviation evidence

Selection consumes only E9-004 retained complete candidates. Hard feasibility
and mandatory counter coverage are therefore prerequisites, not scores. The
implemented rank then compares exact identity/direction parity, a typed
deviation vector, readiness, distinct verified tactical roles, verified
marginal capacity, manual changes, and stable identity in that order.

The golden exact fixture returns `ExactReference` with one `ExactMatch` for
each reference item. Direction, replacement, omission, extra, category-budget,
and universal-allocation fixtures each retain their typed reason. A current
retained identity wins only when all earlier parity, severity, readiness, and
tactical fields tie. A ready-now candidate beats a preparation-dependent peer,
and a version-matched tactical role beats an otherwise tied retained filler.
Unused capacity remains neutral because no marginal-role or reserve proof is
present.

A bounded closest fixture returns `ClosestFeasible` together with
`IsClosestFoundWithinBounds`; it never claims global optimality. A fixture with
no feasible Attack identity returns `NoFeasibleCompleteLoadout`, no selected
skills or effects, and the first failed direction invariant with its original
evidence.

## Source precedence and conflict rules

1. A clear current-screen observation controls displayed current values.
2. A guarded same-snapshot save read controls persisted player facts that the
   screen does not show.
3. A version-matched verified rule controls behavior and tactical purpose.
4. The immutable catalogue controls stable static identity, cost, effect IDs,
   and inner-power contribution fields.
5. Older saves and sanitized fixtures remain evidence with their original
   provenance; they do not overwrite current facts.
6. Arithmetic reconstruction and apparent text similarity are inference only.

When two sources disagree, the higher-precedence source supplies the current
value and the conflict is retained. A missing higher-precedence value does not
turn a lower-precedence guess into confirmed evidence.

## Representative scenarios

| Scenario | Conditions | Expected result |
|---|---|---|
| `E9-REF-SYN-EXACT-001` | All 24 identities and required directions pass every gate; costs and synthetic capacity sources are exact | `ExactReference`, `ReadyNow`, no deviations |
| `E9-REF-CURRENT-001` | Latest displayed budgets, unattributed capacity source, unavailable required Reverse directions, and active-use backlash | `ClosestFeasible` with all independent reasons |
| `E9-REF-GATE-DIRECTION-001` | One required Reverse direction is unavailable | `ClosestFeasible`; direction change, omission, or typed replacement |
| `E9-REF-GATE-CAPACITY-001` | Required displayed capacity provenance is unresolved | No exact capacity claim; retain unresolved budget deviation |
| `E9-REF-GATE-BACKLASH-001` | Reference active attack conflicts with current inner power | Reject the active item; an equipped inner power is evaluated separately |
| `E9-REF-GATE-MULTI-001` | Direction, capacity provenance, and backlash fail together | Preserve every failure; do not stop explanation after the first |
| `E9-REF-UNKNOWN-001` | Effective cost or weapon/trick/resource state is unavailable | Unknown, not zero, false, or confirmed absence |
| `E9-REF-BOUNDED-001` | Deterministic variant or general search bound is reached | Return bounded closest-feasible result with no completeness claim |

## First-delivery bounds

| Bound | E9 first delivery | Rationale |
|---|---:|---|
| Maximum reference items | 32 | The five-category objective has 24 items; eight items of schema headroom avoid coupling the contract to this one reference while rejecting oversized requests before feasibility. |
| Maximum deterministic pre-search variants | 128 | Covers exact plus deterministic single-failure and mandatory-counter repair probes without exponential reference-subset enumeration. |
| Maximum general options | 32 | Allows the 24 reference identities and bounded substitution/retention headroom; combinations remain separately capped. |
| Maximum explored combinations | 65,536 | Retains the established total general-search work ceiling. |
| Total elapsed time | 2,000 ms | Retains the API budget and applies it once across all phases. |
| Maximum returned results | 256 | Retains the existing projection ceiling. |

The exact reference is outside the general option and combination limits but
inside the 32-item, 2-second, and cancellation limits. Exact validation,
deterministic variants, discovery, pruning, general search, ranking, and
projection share one elapsed budget and one cancellation token. Cancellation
is checked before and after each reference item, deterministic variant, and
recursive search iteration. A timeout or cancellation cannot claim exhaustive
or optimal selection.

The 128 pre-search bound applies to deterministic exact-reference repairs, not
all subsets of the 24 items. Multiple simultaneous failures remain visible in
feasibility and are handled by bounded coupled search.

## Authorization for E9-001 through E9-008

This gate authorizes the remaining Epic 9 backlog with these constraints:

- E9-001 reuses `DisplayedSlotBudgets` and makes current-screen provenance
  atomic; it does not invent missing universal sources.
- E9-002 models `AnyVerified` as a typed reference requirement while every
  selected direction remains normalized and explicit.
- E9-003 reuses hard gates and preserves absent, unknown, unsupported, and
  conflicting evidence.
- E9-004 evaluates exact reference and deterministic variants before the
  general candidate bounds, under one total budget.
- E9-005 gives identity parity no unverified tactical score and explains every
  deviation.
- E9-006 and E9-007 replace the two peer recommendation meanings with one
  immutable, bilingual, authoritative complete result.
- E9-008 proves determinism, bounds, parity, cancellation, and byte-for-byte
  non-interference on the representative scenarios above.

## Verification

The metadata probe parsed the JSON, verified 24 unique stable skill IDs,
accepted only the three documented direction-requirement states, reproduced
outer costs `9 / 7 / 8 / 4`, and confirmed eight synthetic universal slots
allocated with zero remaining.

Focused regression commands:

```powershell
dotnet test tests\TaiWu.Domain.UnitTests\TaiWu.Domain.UnitTests.csproj -c Release --no-restore --no-build -- --filter-class '*TacticalLoadoutSearchTests*'
dotnet test tests\TaiWu.Application.UnitTests\TaiWu.Application.UnitTests.csproj -c Release --no-restore -- --filter-class '*CurrentTacticalCombatGoldenVerticalTests*'
dotnet test tests\TaiWu.API.UnitTests\TaiWu.API.UnitTests.csproj -c Release --no-restore --no-build -- --filter-class '*CombatRecommendationsControllerTests*'
```

Result: 30 passed, 0 failed, 0 skipped (`14 + 2 + 14`). An initial concurrent
build attempt contended on the shared Domain intermediate assembly; the two
affected filters were rerun sequentially against the successfully built Release
artifacts and passed. `git diff --check` also passed.

No save, game file, configuration value, helper catalogue, cache, running
process, runtime memory location, or in-game state was modified.
