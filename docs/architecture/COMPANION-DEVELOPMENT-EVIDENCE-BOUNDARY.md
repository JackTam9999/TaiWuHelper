# Companion-development evidence boundary

| Field | Value |
|---|---|
| Status | Accepted for E10-000 gap-only delivery |
| Epic | [EPIC-010](../roadmap/epic-010/EPIC.md) |
| Evidence | [E10-000 companion-development evidence](../scenarios/E10-000-companion-development-evidence.md) |
| Supported GameData | `1.0.0+3918df411fc7c67fdc7f0094ca8619eacfe9da20` |

## Architectural decision

The first Epic 10 vertical compares one immutable selected-companion current
fact with one explicit versioned target and reports the typed gap. It does not
recommend a development action.

The production opportunity registry has version identity but contains zero
entries. The result can have no phase, step, alternative, predicted change,
success probability, or claim of reachability. This is an intentional evidence
decision, not an empty-data fallback.

## Approved read flow

```text
configured save path from trusted configuration
    -> one revision-guarded CompanionCandidateSnapshot read
    -> one stable CandidateIdentity selection
    -> one confirmed/typed saved-base martial fact
    + one explicit MARTIAL_BASE_APTITUDE_TARGET/v1 request
    -> one typed gap-only result
```

The Application workflow may reuse an already-read snapshot only when the
request proves the exact same source versions and fingerprint. Otherwise it
performs exactly one existing configured-path-only snapshot read. It never
accepts a path from an API request.

## Claim separation

| Claim | Authority | Cannot prove |
|---|---|---|
| Current companion identity | Stable saved `CandidateIdentity` in the approved snapshot | Display name, shortlist row, relationship, or future membership |
| Current capability | Typed saved-base profile fact with same-snapshot provenance | Current live-modified value, future value, or mutability |
| Target | Explicit versioned request objective | Reachability, desirability, or opportunity availability |
| Gap | Locale-independent arithmetic over one confirmed compatible current value and target | A development step, time, cost, or success |
| Opportunity | No production authority in version 1 | Nothing may be inferred from the existence of a gap |

Current, target, gap, and opportunity are separate contracts and fingerprints.
No constructor or mapper may silently create one from another.

## Evidence states

Missing, unsupported, stale, conflicting, and confirmed evidence remain
distinct through Domain, Application, API, and Presentation. Only one confirmed
compatible `Int16` current fact may participate in gap arithmetic. Confirmed
zero is a real value; missing evidence is never numeric zero.

An unmet explicit target produces `GapReported`, not `PlanAvailable`. A member
name, raw effect description, localized label, apparent identifier
relationship, display DTO, community memory, or historical mechanic cannot
promote that result.

## Opportunity boundary

The version-1 registry is intentionally empty because no inspected companion
learning, teaching, village-role, building/book, feature, equipment, training,
transfer, or inheritance proposal has all required evidence:

- exact contribution to the selected companion and target;
- every hard requirement;
- current availability from the same snapshot revision;
- typed cost/resource semantics;
- timing, completion, and re-read semantics; and
- exact supported-source evidence.

Infrastructure must not enumerate development-adjacent GameData metadata at
runtime to manufacture candidate opportunities. API or localized text must not
select a rule. A future non-empty registry requires a new evidence version and
focused architecture review.

## Bounded first delivery

- one source read;
- one selected companion;
- one objective;
- one selected martial capability;
- one gap evaluation;
- at most 512 profiles scanned for stable identity resolution;
- zero opportunity evaluations, phases, steps, combinations, or alternatives;
- 30-second cold and 2-second warm source-read budgets; and
- cancellation before reading, after reading, during bounded identity
  resolution, and before result construction.

Bounds and incomplete coverage are result facts. They cannot be hidden by
returning an empty successful plan.

## Fingerprint boundary

The semantic result identity includes:

- selected stable character identity;
- snapshot and profile fingerprints;
- save, GameData, profile-mapping, discipline-catalogue, and fingerprint-schema
  versions;
- objective identity and version;
- selected discipline identity;
- target kind and invariant target value;
- current evidence state and exact current value when confirmed;
- gap state and exact gap when available;
- empty opportunity-registry version;
- reached bounds and stable diagnostics.

It excludes paths, timestamps, localized labels, names, exception text,
proprietary payloads, UI state, and request enumeration order.

## Forbidden paths

The development workflow and UI introduce no:

- save, game-file, language-file, configuration, catalogue, or cache mutation;
- process attachment, runtime-memory inspection, input, automation, hook, patch,
  or game command;
- training, teaching, equipping, assignment, movement, recruitment, dismissal,
  transfer, inheritance, or persistence action;
- unguarded archive open or per-candidate source reopen;
- machine-path or raw-source API field; or
- probability, lifespan, future-growth, or reachability calculation.

The only player instruction is informational: review the current-versus-target
gap and re-read the save when typed freshness diagnostics require it.
