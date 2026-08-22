# Reference-aware complete-loadout Application and API

**Backlog item:** E9-006  
**Status:** Complete  
**Application entry point:** `IRecommendTacticalCombat.ExecuteAsync`

## Authoritative vertical

The tactical use case now accepts an optional typed complete-loadout
objective. A caller may select the versioned registered objective by stable ID
`ANTI_MAGIC_SOUND_COMPLETE_V1`, or submit an `ApiRequestObjective` containing
only stable skill identities, normalized direction requirements, expected
costs, category budgets, universal allocation, and typed role intents.
Localized target and skill names never select mechanics.

For a complete objective the workflow performs this one-snapshot chain:

1. read one immutable `CombatSnapshot`;
2. select the exact tactical rule set, target goals, and reference registry
   from the snapshot GameData version;
3. bind request observations to that version and reject identities outside the
   selected evidence registry;
4. resolve and validate the registered or request-supplied reference;
5. project one tactical context and discover candidates once;
6. run `CompleteLoadoutSearch` and `CompleteLoadoutSelector` under the supplied
   bounds and cancellation token;
7. retain only a tactical plan whose skills and directions are members of the
   authoritative selected complete loadout; and
8. return the reference, exact feasibility, selection, deviations, readiness,
   manual preparation, search coverage, evidence, and shared semantic identity.

The old `CombatLoadoutRecommendation` and Epic 4 comparison are still emitted
for compatible consumers, but `LegacyIsMigrationDiagnostic` labels them as a
migration diagnostic whenever a complete result exists. They cannot replace
`AuthoritativeCompleteLoadout` or its fingerprint.

## Version and trust boundary

An empty target-goal set is not a mechanical default. It is an explicit
`UsesSnapshotVersionRegistry` request that becomes meaningful only after the
snapshot version is known. The API sends unbound evidence tokens; Application
then checks identity, scope, and source against the selected rule set and
rebinds evidence to its exact GameData and semantic rule version. The API layer
contains no `HistoricalMagicSound` selection.

Registered references are built for each supported version from stable IDs.
A request-supplied reference must:

- use `ApiRequestObjective` and the exact snapshot source version;
- satisfy all bounded Domain reference invariants; and
- map every tactical intent to the exact registered role, skill, and required
  direction in the resolved rule set.

The request may express a desired configuration, but it cannot add an effect,
role, evidence requirement, ownership fact, cost rule, or feasibility waiver.

## Typed results and coherence

`TacticalCombatRecommendationResult` carries `CompleteSearch`,
`CompleteSelection`, and `AuthoritativeCompleteLoadout`. The recommendation
identity additionally binds the reference, complete search, and final complete
result fingerprints. Complete bounds replace legacy tactical bounds in that
identity when a complete objective is active.

The complete path distinguishes no-feasible, bounded, cancelled, invalid
reference, unsupported chain, guarded source change, and normal success or
partial evidence. A no-feasible result returns before legacy tactical planning
and cannot expose a conflicting selected plan. When a selected loadout exists,
the result invariant checks selected skills, optional alternatives, tactical
roles, stage steps, and non-removal preparation actions against it.

Applying, replacing, repeating, or clearing a current observation still
re-executes the same immutable workflow. No stage mutates or reuses a result
from another observation revision.

## API transition

`tacticalPlanning.completeReferenceId` selects a registered reference.
`tacticalPlanning.completeReference` accepts the bounded typed request shape;
the two are mutually exclusive. `completeBounds` controls reference items,
deterministic variants, options, combinations, elapsed work, and results.

The additive `tacticalPlanning.completeLoadout` response preserves normalized
directions, requested and selected category budgets, universal allocation,
selection mode, execution readiness, feasibility facts, deviations, manual
preparation, evidence identities, and search completeness. It exposes no save
path or proprietary raw source payload. `legacyDiagnostic` is the explicit
compatibility label for older top-level recommendation fields.

## Verification

Focused Application tests cover the authoritative no-feasible result, one-read
and one-stage counts, semantic identity, invalid registered references,
request-invented role rejection, typed cancellation, guarded source change,
and existing tactical compatibility. API tests prove current-version registry
selection, typed response mapping, legacy diagnostic labelling, and absence of
the historical rule default from API mapping.
