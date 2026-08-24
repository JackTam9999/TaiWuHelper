# Reference-aware complete-loadout selection

**Backlog item:** E9-005  
**Status:** Complete  
**Domain entry point:** `CompleteLoadoutSelector.Select`

## Outcome

The coupled candidates from E9-004 now produce one authoritative Domain
selection: the exact reference, the closest feasible complete loadout, or a
typed no-feasible result. Selection never turns hard feasibility, required
target-counter coverage, or the preparation horizon into weighted penalties.

The returned evaluation contains the existing immutable
`CompleteLoadoutResult`, the selected search-candidate fingerprint, every
candidate's explicit lexicographic rank fields, an earliest failed invariant
when no candidate is feasible, and a distinct `closest found within bounds`
flag for truncated searches.

## Lexicographic order

All retained E9-004 candidates have already passed hard feasibility and
mandatory version-matched counter coverage. The selector compares them in this
order:

1. More exact reference skill-and-direction matches.
2. Fewer omissions.
3. Fewer replacements.
4. Fewer direction changes.
5. Fewer effective-cost changes.
6. Fewer category-budget changes.
7. Fewer universal-allocation changes.
8. Fewer selected extras.
9. Fewer unresolved-evidence deviations.
10. `ReadyNow` before `FeasibleAfterManualPreparation`.
11. More distinct verified tactical-role coverage.
12. More verified marginal capacity value.
13. Fewer manual current-loadout changes.
14. Canonically smaller complete-loadout semantic fingerprint.

These are separate comparison fields, not an opaque total score. Manual-change
savings cannot outrank reference parity, deviation severity, readiness, or
verified tactical value.

`VerifiedMarginalCapacityValue` is zero in this delivery because E9-004 does
not expose a typed marginal-role or documented-reserve proof. Unused capacity
therefore receives no positive value. A later workflow may populate this stage
only from such evidence; raw empty slots cannot do so.

## Exact and closest boundaries

An `ExactReference` result requires the E9-003 feasibility status to be
`Satisfied` and the selected candidate to match every reference identity,
direction, known cost, known category budget, and known universal allocation.
Execution readiness remains independent: an exact selection may still be
`FeasibleAfterManualPreparation` when the reference horizon permits it.

When exact feasibility is not satisfied, the first lexicographic candidate is
`ClosestFeasible`. If any E9-004 bound truncated the search,
`IsClosestFoundWithinBounds` is true and the original stable termination reason
remains in `SearchCompleteness`; the result makes no global optimum claim.

## Auditable deviation mapping

The compiler emits one item mapping for every reference item:

- `ExactMatch` for matching identity, normalized direction, and known cost;
- `DirectionChange` for the same identity in another exact direction;
- `EffectiveCostChange` for the same identity with a changed known cost;
- `Replacement` for a different selected identity in the same category; or
- `Omission` when no selected identity can map to it.

Unknown reference direction or cost produces `UnresolvedEvidence`, not an
exact claim. Every leftover selected identity produces `SelectedExtra`. Every
known category-budget or universal-allocation difference produces its own
typed deviation; unavailable reference targets remain unresolved evidence.

Replacement mapping processes mandatory tactical references first, then inner
power contribution references, then other category identities. A tactical
replacement reason requires the same purpose in the exact search rule
resolution. An inner-power contribution reason requires exact typed
contribution and effective-cost equality against that specific reference item.
Other same-category substitutions are labelled `CATEGORY_REPLACEMENT` rather
than inheriting an unrelated tactical claim.

## No-feasible explanation

When no complete candidate exists, the result contains no selected loadout or
current effect. The selector reports the earliest failed hard gate in this
stable order: source version, identity/ownership/category, mastery and
breakthrough/direction, raw effect and tactical evidence, execution/backlash
and active role, cost, inner-power contribution, universal slots, then category
capacity. The deviation preserves the fact's status and evidence. If exact
evaluation never began because of a reference, elapsed, or cancellation bound,
the selector creates a typed synthetic feasibility fact for that terminator.

## Verification coverage

Focused Domain tests cover exact selection, identity versus replacement,
direction/cost/budget/universal deviations, tactical-purpose and
contribution-equivalent replacements, omission and selected-extra mapping,
ready-now before manual savings, verified tactical value before manual savings,
manual change as a late tie-break, semantic final ties, bounded closest labels,
and earliest-invariant no-feasible results.
The completed solution run passed 1,711 tests with no failures; 25 guarded
local-data integration tests remained skipped because their explicit
environment gates were not enabled.
