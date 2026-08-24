# Reference-aware complete-loadout UI

## Purpose

The combat recommendation page presents one authoritative complete loadout.
The former policy comparison remains available only as a collapsed migration
diagnostic and cannot visually compete with the primary result.

The UI remains information-only. It does not expose an equip, execute, save,
upload, or game-control action.

## Request and presentation boundary

The page requests the registered `ANTI_MAGIC_SOUND_COMPLETE_V1` objective
through `TacticalPlanningApiRequest`. The one-snapshot Application result is
then mapped into `CompleteLoadoutViewModel`; the component does not infer
feasibility, costs, roles, allocation, preparation, or deviations.

The presentation mapper combines only authoritative response facts:

- requested budgets and skills come from the resolved reference;
- current budgets and universal allocation come from the current execution
  context;
- selected budgets, skills, roles, and universal allocation come from the
  complete selected loadout;
- match state, substitutions, omissions, extras, capacity differences, and
  unresolved evidence come from typed deviations and feasibility facts;
- manual actions come only from complete-result manual preparation steps; and
- search qualification comes from complete-search completeness and coverage.

Unavailable use with a known cap is displayed as `Use unavailable · cap N`
rather than as a misleading fraction. Generated, allocated, and unallocated
universal slots are separate values, including an explicit zero unallocated
value.

## Primary-result hierarchy

`CompleteLoadoutResult` uses the following order:

1. one `Complete combat loadout` heading and one result-identity prefix;
2. a text outcome for exact, closest feasible, closest within bounds, or no
   feasible complete loadout;
3. selection mode and execution readiness as separate facts;
4. blocking manual preparation before any selected-skill role is shown;
5. bounded or cancelled search guidance beside the result;
6. a compact unresolved-evidence summary;
7. five requested/current/selected category comparisons and skill rows;
8. progressive feasibility evidence, universal allocation, deviations, and
   search coverage; and
9. tactical timing, when available, explicitly labelled as instructions for
   the already selected complete loadout.

Every skill row shows its localized name (or a locale-neutral numeric fallback),
direction, effective cost, placement state, localized match/deviation state,
verified tactical role or contribution-only reason, and a concise explanation.

## State semantics

| Result state | Primary text | Qualification |
| --- | --- | --- |
| Exact | `Exact reference` | Requested and selected semantic facts match. |
| Closest, exhaustive | `Closest feasible complete loadout` | The completed search selected the closest verified alternative. |
| Closest, bounded | `Closest complete loadout found within bounds` | The limiting bound and retry guidance are adjacent. |
| None | `No feasible complete loadout` | No selected facts are invented; affected reference rows remain visible. |

`Ready now`, `Feasible after manual preparation`, and `Not feasible` never
replace or redefine the selection mode. Prepared results say that effects are
not available yet and require a fresh calculation after manual changes.

## Accessibility and responsive behavior

- The result outcome is an atomic polite live region.
- Result focus moves to `complete-loadout-heading` after calculation.
- Headings, regions, definition lists, ordered manual steps, and native
  disclosures retain a meaningful screen-reader order.
- Text carries every state; color and symbols are supplemental only.
- The five-category grid and universal comparison reflow from wide columns to
  one column without changing DOM order.
- Long identities and names wrap, and no fixed result width is used.
- Print hides the legacy diagnostic and keeps complete-loadout facts on a
  light, selectable surface.
- The legacy diagnostic is a native keyboard-focusable disclosure and starts
  closed.

## Verification

Automated verification on 2026-08-23:

- focused tactical rendering: 35 passed;
- API presentation/controller suite: 463 passed;
- architecture suite: 115 passed;
- full solution: 1,725 passed, 0 failed, with 25 guarded local-data tests
  skipped; and
- Debug solution build: zero warnings and zero errors.

Local browser verification used the configured read-only save and a
late-stage story-target match. It confirmed:

- the Traditional Chinese bounded/no-feasible result showed the requested
  `6/6`, `9/10`, `7/7`, `8/9`, and `4/4` budgets and explicit universal
  `8 generated / 8 allocated / 0 unallocated` facts;
- unavailable current use retained its known category cap;
- 33 affected feasibility checks were summarized before the categories and
  remained available in one collapsed evidence disclosure;
- the English surface retained the same structure and exposed no raw enum
  tokens;
- at 1280 px the result used a contained one-plus-two category layout; and
- at 390 px the body scroll width stayed within the viewport and all five
  categories reflowed to 227 px single-column cards.

The browser viewport override was reset and the temporary local server and tab
were closed after verification.
