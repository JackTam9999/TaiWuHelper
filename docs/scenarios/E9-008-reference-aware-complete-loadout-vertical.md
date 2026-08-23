# E9-008 reference-aware complete-loadout vertical

| Field | Value |
|---|---|
| Status | Verification complete; product-owner decision pending |
| Evidence date | 2026-08-23 |
| Epic | [EPIC-009](../roadmap/epic-009/EPIC.md) |
| Backlog item | [E9-008](../roadmap/epic-009/BACKLOG.md#e9-008--verify-the-golden-vertical-and-close-epic-9) |
| Proprietary data committed | None |

## Result

The complete-loadout vertical now distinguishes two authoritative outcomes:

1. a sanitized all-conditions-satisfied fixture selects the exact 24-skill
   reference before deliberately bounded general search; and
2. the guarded current-save fixture refuses to claim an exact result when
   required direction, execution, or capacity evidence is unavailable.

The current run was read-only. It preserved all 13 guarded sources and did not
write a save, GameData source, catalogue, helper cache, configuration, or
fixture. Only aggregate counts and timings are recorded below.

## Exact golden fixture

`CompleteLoadoutGoldenVerticalTests.Registered_golden_reference_is_exact_stable_and_bounded`
uses the registered current-version reference with all 24 skills learned, the
required directions active, execution conditions confirmed, and one coherent
inner-power contribution model.

| Fact | Expected and observed result |
|---|---|
| Selection | `ExactReference` |
| Execution readiness | `ReadyNow` |
| Neigong | `6 / 6` |
| Attack | `9 / 10` |
| Agility | `7 / 7` |
| Defense | `8 / 9` |
| Assistance | `4 / 4` |
| Universal slots | generated `8`, allocation `2 / 4 / 0 / 2`, unallocated `0` |
| Skills and deviations | 24 selected; 24 `ExactMatch` deviations |
| Active roles | one selected defense and one selected agility role; switch-only backups remain deferred rotation roles |
| General-search bound | option limit reached while exact-reference evaluation remains visible and selected |
| Repeated result | complete result, complete search, and semantic fingerprints identical |

The six inner powers carry typed contribution intent instead of generic parity
labels. The fixture verifies aggregate contributions of Attack `6`, Agility
`1`, Defense `7`, Assistance `0`, and generic `5`, plus the three observed
persistent universal slots needed to reach total `8`. The coupled universal
fact retains save-snapshot, execution-context, and reference provenance.

## Evidence-state boundaries

The same Application vertical proves that absent proposal evidence and an
available empty proposal are different facts:

| Input state | Execution requirement result |
|---|---|
| Equipment/manual evidence unavailable | `Unknown` |
| Equipment/manual evidence supplied as empty | `Unsatisfied` |

Domain tests retain the same distinction for weapon, resource, trick, and
distance requirements. API mapping preserves the typed status, while the
English and Traditional Chinese presentation renders unavailable evidence and
confirmed hard-gate failure with different text and next actions.

Direction fixtures continue to distinguish:

- an already active or completed verified direction (`ReadyNow`);
- an immediately available verified breakthrough within the allowed horizon
  (`FeasibleAfterManualPreparation`);
- unavailable future pages or a direction that cannot currently be formed
  (`Unsatisfied`); and
- direction evidence that was not captured (`Unknown`).

Backlash, weapon/trick, active-role, effective-cost, category-capacity, coupled
inner-power, and universal-allocation failures remain typed hard gates. Search
and selection tests cover multiple simultaneous failures, role-equivalent and
contribution-equivalent replacement, reference-size and deterministic-variant
bounds, cancellation before general search, and deterministic final ordering.

## Guarded current vertical

`Current_complete_reference_is_bounded_repeatable_and_read_only` was run in
Release with the explicit current-evidence opt-in. It selected the exact
current rule and registered reference from the snapshot version, performed a
pre-cancelled request, then a cold and warm full request.

| Aggregate | Observed value |
|---|---:|
| Exact reference | false |
| Selection | `NoFeasibleCompleteLoadout` |
| Reference items | 24 |
| Candidate universe | 41 |
| Searched options | 28 |
| Generated/evaluated deterministic variants | 22 / 22 |
| Explored combinations | 65,536 |
| Feasible / retained | 0 / 0 |
| Pruning records | 13 |
| Bound | `CombinationLimit` |
| Cold request | 3,812 ms |
| Warm request | 2,338 ms |
| Guarded sources | 13 |

The cold request passed the 30-second budget and the warm request passed the
3-second budget. The cancelled request completed before any snapshot read.
Every successful request used exactly one snapshot read, rule resolution,
context projection, candidate discovery, reference resolution, complete
search, and complete selection. Repeated complete-result and semantic
fingerprints matched.

The current exact evaluation retained non-satisfied facts for required Reverse
skill `686` and Reverse skill `295`. It therefore did not promote either effect
or the whole reference to exact. Before/after length, timestamp, and SHA-256
states matched for the save, installed runtime/configuration/language sources,
helper catalogue, helper save-progress cache, application configuration, and
the sanitized E9-000 fixture.

## API, output, and UI vertical

- historical and current snapshot versions resolve different rule, goal,
  reference, and role-intent fingerprints;
- unsupported versions return the existing typed unsupported result;
- repeated complete API responses serialize byte-for-byte identically;
- an Application closest-feasible vertical makes the exact reference fail,
  selects a direction substitute in one snapshot, reports its deviation, and
  repeats the same result/search/semantic fingerprints;
- paired API fixtures preserve missing execution evidence as `Unknown` and a
  confirmed empty equipment observation as `Unsatisfied`;
- legacy diagnostic search/scoring/planning failure cannot overwrite an
  already selected authoritative complete result;
- component tests cover exact, closest, bounded, no-feasible, prepared,
  lifecycle, conflict, unknown, confirmed absence, bilingual, focus,
  live-region, native disclosure, copy, and print contracts; and
- print CSS forces closed complete evidence and search disclosures to render
  their contents in the printed result; and
- the final real-browser pass verified one primary result, English/Traditional
  Chinese parity, keyboard copy, print invocation, and no horizontal overflow
  at a 390 by 844 viewport.

The copied representation contained the selection/readiness/search states,
all five categories, requested/current/selected budgets, every displayed skill
fact, universal allocation, deviations, evidence gaps, and complete-search
coverage. The browser clipboard contained 4,370 characters for the current
representative result; no source path, hash, or raw proprietary payload was
included.

## Release verification

```powershell
dotnet build TaiWu.slnx -c Release --no-restore -m:1
dotnet test TaiWu.slnx -c Release --no-restore --no-build -- --no-progress
```

| Gate | Result |
|---|---:|
| Release build | 0 warnings, 0 errors |
| Domain | 749 passed |
| Application | 247 passed |
| API and Presentation | 468 passed |
| Architecture | 115 passed |
| Full solution | 1,760 total; 1,734 passed; 26 expected guarded skips; 0 failed |
| Explicit E9-008 current integration | 1 passed; 0 skipped; 0 failed |

## Remaining gate

All technical, representative, manual, and independent-review gates must pass
before closure. The final product-owner completion decision remains separate;
Epic 9 stays `In progress` until that decision is recorded.
