# E9-008 manual complete-loadout verification

| Field | Value |
|---|---|
| Status | Complete |
| Evidence date | 2026-08-23 |
| Browser | Codex in-app Chromium browser |
| Viewports | default wide view and 390 by 844 CSS pixels |
| Languages | English and Traditional Chinese |
| Source behavior | Read-only |

## Primary-result review

The configured representative late-stage story target produced one
authoritative `Complete combat loadout` / `完整運功配置` region. The result was
`No feasible complete loadout`, separate from `Not feasible` execution
readiness, and disclosed a bounded combination search. The legacy style
comparison remained a collapsed migration diagnostic and did not compete with
the primary answer.

The visible result explained why it did not match the reference:

- all five requested budgets were present;
- current use that could not be established was labelled unavailable while its
  observed cap remained visible;
- selected budgets were unavailable because no complete candidate passed;
- the requested universal total `8`, allocation `2 / 4 / 0 / 2`, and zero
  unallocated slots remained distinct values;
- affected skills retained direction, effective cost, selection state, role or
  contribution purpose, and a concise reason; and
- evidence attention, deviation, and complete-search disclosures were native
  keyboard-focusable `details` elements.

The complete-result heading received focus after calculation. The outcome used
a polite atomic status region. English and Traditional Chinese exposed the
same semantic hierarchy, result state, five categories, universal facts,
evidence disclosure, and actions without raw enum tokens.

## Copy and print

The new primary-result actions were tested directly rather than through the
collapsed legacy diagnostic:

- mouse activation of `複製完整運功` produced a 4,370-character structured
  representation and a visible polite confirmation;
- the copied text contained the result states, all five categories, budgets,
  displayed skill facts, universal allocation, deviations, evidence gaps, and
  search coverage;
- keyboard `Enter` activation worked at the narrow viewport and retained the
  same copy plus confirmation;
- `列印完整運功` invoked the browser print action without changing or
  navigating the page; and
- print CSS hides controls and legacy diagnostics, forces both closed complete
  evidence/search disclosures to render their contents, and retains the full
  result in a light, border-reduced layout.

No game action, save write, upload, network submission, or API mutation was
triggered by either action.

## Responsive and accessibility review

At the 390 by 844 override, the document client and scroll widths were both
375 pixels; the complete-result client and scroll widths were both 259 pixels.
Both primary actions remained visible. The component therefore had no document
or result-level horizontal overflow.

Automated component and architecture tests additionally pin:

- one `complete-loadout-heading` with `tabindex=-1`;
- calculation focus recovery through the local focus helper;
- polite atomic result announcements and copy confirmation;
- native details/summary disclosure without a wide table dependency;
- 959-pixel container and 620-pixel viewport reflow rules;
- reduced-motion rules and a print contract that exposes closed complete
  disclosures;
- clipboard and print helpers with no fetch, XMLHttpRequest, WebSocket, game
  control, or workflow injection; and
- distinct UI text for missing evidence and confirmed absence.

## Bilingual conclusion

**English:** One primary result clearly states that no complete candidate is
currently feasible, preserves unknown current facts, and explains the affected
reference skills and bounds. Copy, print, keyboard, focus, and narrow-layout
behavior preserve the same complete facts.

**繁體中文：** 畫面只有一個主要的完整運功結果，清楚說明目前沒有完整候選方案通過全部硬性條件；無法取得的目前資料不會被當成零或已符合。複製、列印、鍵盤、焦點及窄版畫面都保留相同的五類配置、萬用格、差異、證據與搜尋限制。

The manual product behavior passes. Epic completion still requires the
separate product-owner decision.
