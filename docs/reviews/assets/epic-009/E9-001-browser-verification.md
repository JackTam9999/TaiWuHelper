# E9-001 browser verification

| Field | Result |
|---|---|
| Date | 2026-08-22 |
| Browser | Codex in-app Chromium browser |
| Source | Configured local read-only snapshot |
| Languages | English and Traditional Chinese |
| Desktop viewport | 1440 x 1000 CSS pixels |
| Narrow viewport | 390 x 844 CSS pixels |
| Outcome | Pass |

## Checks

- The current-screen form exposed used and maximum values for all five skill
  categories plus generated, allocated, and explicitly unallocated universal
  slots: 16 numeric inputs in total.
- Empty complete-form submission produced a localized alert and moved focus to
  the validation message. Explicit zero remained distinguishable from an empty
  value.
- The complete `6/6`, `9/10`, `6/7`, `8/9`, `3/4` budget set and universal
  `8 = 2 + 4 + 0 + 2 + 0` allocation survived a switch from Traditional
  Chinese to English without numeric or enabled-state changes.
- Applying the draft recomputed the page before changing the applied state. The
  comparison identified current-screen observation provenance and displayed
  the submitted budgets and universal allocation.
- A recomputation with no feasible proposal kept the applied observation
  editable and did not regress to the initial-recommendation prerequisite.
- Editing a value after apply retained the previous result and announced that
  the visible result still used the last applied observation. Clearing then
  recomputed the result and restored save provenance.
- The newer current-screen conflict warning kept both the save and submitted
  budget and universal values inspectable.
- English and Traditional Chinese used the same field grouping, accessible
  names, live status, action order, and keyboard-operable controls.
- At 390 pixels, every category row displayed its own visible `Used` and
  `Maximum` labels above the corresponding controls. At 1440 pixels, the same
  facts used a compact table-like header and aligned columns.
- The information-only boundary remained visible: the values refine local
  analysis and are not sent to or applied in the game.

No screenshot, save identity, source path, or proprietary payload was checked
in. The browser session was closed and its overridden viewport was reset after
verification.
