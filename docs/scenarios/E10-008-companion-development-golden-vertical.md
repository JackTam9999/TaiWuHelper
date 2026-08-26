# E10-008 companion-development golden vertical

| Field | Value |
|---|---|
| Status | Technically verified |
| Evidence date | 2026-08-26 |
| Fixture | `evidence/E10-008-companion-development-golden.json` |
| Scope | Sanitized synthetic positive-gap, gap-only registry |
| Proprietary data | None |

## Golden decision

The representative committed fixture fixes one approved synthetic companion at
martial aptitude `40` against a minimum objective of `50`. The exact result is
a positive gap of `10`. The evidence-authorized production opportunity registry
is empty for this first vertical, so the authoritative outcome is
`GapReported`, not a fabricated development plan.

The fixture deliberately pins the following planning values as exact empty or
null values:

- registered opportunities and hard-gate evaluations: `0` / empty;
- next phase and refresh checkpoint: null;
- conditional phases and alternatives: empty;
- explored combinations, selected phases, steps, and retained alternatives:
  `0`; and
- terminator: completed with no reached bound.

Those values are part of the golden contract. They are not missing test data.
They implement the E10-000 evidence decision that current-to-target gap
reporting is authorized while inheritance, teaching, training, recruitment,
equipment, and other actionable development mechanics remain unverified.

`CompanionDevelopmentGoldenVerticalTests` constructs the Domain/Application
result, maps it through the public API boundary, and compares the exact
baseline, objective, gap, registry, coverage, work counts, and seven semantic
fingerprints with the embedded JSON fixture. The fixture is sanitized and
contains no save-derived identity, value, fingerprint, path, or payload.

## Required negative and boundary matrix

| Behavior | Principal executable evidence | Result |
|---|---|---|
| Already satisfied produces no step | `Gap_only_registry_never_fabricates_a_step` at current `50` and `60`; configured-save integration targets the confirmed current value | Pass |
| Positive gap remains a gap report | golden fixture at `40` to `50`; `Gap_only_registry_never_fabricates_a_step` | Pass |
| Missing/incomplete current fact remains unknown | `Unusable_current_evidence_keeps_its_plan_outcome`; gap analyzer missing/incomplete cases | Pass |
| Unknown opportunity availability is not promoted | opportunity gate/evaluation tests retain `Unknown`; planner returns `EvidenceIncomplete` | Pass |
| Hard prerequisite dominates contribution | `Hard_gate_state_decides_before_contribution_selection` covers unsatisfied, unknown, conflicting, unsupported, and future gates | Pass |
| Unsupported mechanics never create a step | `Unsupported_source_never_falls_back_to_old_rules` and `Satisfied_synthetic_gates_still_cannot_bypass_evidence_gate` | Pass |
| Multiple objectives remain typed conflicts | `Objective_comparison_conflict_never_creates_a_universal_plan` | Pass |
| Bounds and cancellation retain truthful coverage | opportunity/elapsed bound tests and typed zero-work cancellation tests | Pass |
| Source/version mismatch is explicit | objective, registry, Application, and API unsupported-version tests | Pass |
| Stable semantics retain stable identity | repeated Domain/Application/API tests and exact golden fingerprints | Pass |

## Configured-save representative result

The opt-in integration selected one confirmed martial capability from one
immutable companion snapshot and used that same current value as the objective.
It returned `AlreadySatisfied`, one gap record, and no registry opportunity,
phase, alternative, explored combination, or reached bound. Planning the reused
snapshot and planning a current read produced identical result and plan
fingerprints.

The integration asserts one source read, one gap evaluation, zero opportunity
evaluations, source-read limits, and before/after equality for the configured
save plus its resolved game and language sources. No source identity, path,
hash, companion identity, or save-derived value is committed here.

## Conclusion

The vertical demonstrates the strongest result supported by current evidence:
an exact, deterministic current-to-target gap and an explicit absence of a
verified action plan. A detailed gap report is the correct product outcome for
this Epic-10 delivery.
