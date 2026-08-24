# Reference-aware complete-loadout search

**Backlog item:** E9-004  
**Status:** Complete  
**Domain entry point:** `CompleteLoadoutSearch.Search`

## Outcome

Complete-loadout search now treats the chosen inner powers, their typed slot
contributions, the universal allocation, all five category budgets, selected
skills, tactical coverage, and active defense/agility choices as one coupled
candidate. It no longer chooses an inner-power set by retention first and then
tries to fit downstream categories around that independent decision.

The returned result preserves the exact-reference evaluation, full tactical
candidate discovery (including rejected and unsupported learned skills), every
candidate-union admission reason, documented pruning records, ordered feasible
candidates, search coverage, and a stable completeness state.

## Phase order

Search has three stable phases:

1. Evaluate the exact reference directly under the independent reference-item,
   elapsed, result, and cancellation limits. General option and combination
   limits cannot exclude it.
2. Discover candidates, then evaluate deterministic single-item direction,
   role-purpose, and contribution-equivalent repairs. These probes run before
   broad combinations and stop at `MaximumDeterministicVariants`.
3. Explore the pruned general option set in canonical include-first order under
   the option, combination, elapsed, result, and cancellation limits.

Candidate output retains this phase order. Stable semantic identity is used
inside each phase, so dictionary insertion, current locale, filesystem order,
and thread scheduling cannot change the result fingerprint.

## Candidate-union admission

The union merges an identity and normalized direction when it is admitted by
one or more of these typed reasons:

| Admission | Required evidence |
|---|---|
| `ExactReferenceParity` | Learned stable ID/category, requested available direction, known effective cost, and applicable hard gates |
| `ReferenceDirectionVariant` | Same reference skill with another currently completed or immediately formable direction |
| `TacticalRoleSubstitution` | Learned candidate admitted by the exact version-matched tactical rule resolution |
| `ContributionEquivalentInnerPower` | Same complete typed slot contribution and effective cost as a reference inner power |
| `CurrentBaselineRetention` | The exact equipped identity and observed normalized current direction |

Multiple reasons merge on one identity rather than producing duplicate search
options. A reference-only skill with no verified tactical role remains useful
for identity parity and typed capacity, but receives no target role assignment
or inferred combat value. Rejected and unsupported learned directions remain
available through the returned discovery result even though they are outside
the searchable union.

## Replacement invariants

A tactical replacement must expose the same `TacticalRulePurpose` as the
reference role through the supplied version-matched rule resolution. Every
mandatory reference purpose must remain covered before a candidate reaches
hard feasibility. A current-retention option therefore cannot displace a
mandatory counter merely because it avoids a manual change.

A contribution-only inner-power replacement requires exact equality of the
five typed contribution fields and effective cost. This admission supplies no
tactical role. Direction availability, mastery, effect, execution,
inner-power-backlash, legendary cost, and final capacity remain hard gates.

## Coupled feasibility

For every deterministic or general selection, search constructs one exact
candidate reference and performs these calculations together:

1. Build the five-category loadout from the same selected identities.
2. Recompute the generated universal-slot total from the selected inner
   powers and the authoritative observed-current persistent bonus.
3. Require that total to equal the proposed allocation's total slots.
4. Recompute all category capacities and effective-cost usage from the
   observed current budgets, proposed allocation, selected inner powers, and
   exact legendary assignments.
5. Reject negative remaining capacity or unavailable derived usage.
6. Run the E9-003 exact hard-gate evaluator over the same candidate.
7. Materialize one `CompleteSelectedLoadout` only after all hard gates pass.

Required reference categories must retain at least one selected skill. Active
defense and agility choices are copied only when the selected role assignment
and proposed active identity agree; alternatives are never added as passive
totals.

## Pruning boundary

General search uses one documented dominance rule. Two non-exact options may
be compared only when category, effective cost, all typed inner-power
contributions, tactical purpose, timing, use kinds, required mechanics, target
goals, transitions, and limitation are equal. Canonical identity breaks a true
equivalence tie. An exact-reference option is never pruned, and a retained
option is not removed in favor of a non-retained peer. Every removed identity
records its rule, stable reason, dominator, and aggregate per-rule count.

Explicit deterministic reference repairs are evaluated before this pruning is
applied to broad combinations. This keeps the small auditable repair set from
being hidden by general-search optimization.

## Bounds and completeness

Default bounds are:

| Bound | Default |
|---|---:|
| Reference items | 32 |
| Deterministic variants | 128 |
| General options | 32 |
| Explored combinations | 65,536 |
| Total elapsed | 2 seconds |
| Returned results | 256 |

All bounds are configurable within guarded maxima and are returned in
`CompleteLoadoutSearchCoverage`. Coverage also returns whether exact
evaluation and discovery completed, generated/evaluated variant counts,
candidate-union and searched-option counts, explored/feasible/retained counts,
elapsed time, and every termination kind.

When discovery is not injected, it runs inside the same elapsed budget and
cancellation token after exact evaluation. Injected discovery is accepted only
when its context fingerprint and learned-skill atlas match the request.
Reference-item, variant, option, combination, elapsed, result, or cancellation
truncation makes the search non-exhaustive. Cancellation has its own state;
other truncations return `Bounded` with a stable reason code.

## Verification coverage

Focused Domain tests cover exact-reference priority over general bounds,
single-failure deterministic repair, simultaneous-failure general repair,
contribution-equivalent inner power with downstream recomputation,
version-matched role-purpose replacement, active-agility coupling, documented
retention pruning, reference/variant/option/combination/elapsed/result and
pre-search cancellation limits, and repeated-run fingerprint/order stability.
The existing exact-feasibility, tactical discovery, tactical search, and slot
calculator suites remain regression coverage for shared gates and arithmetic.
The completed solution run passed 1,698 tests with no failures; 25 guarded
local-data integration tests remained skipped because their explicit
environment gates were not enabled.
