# E10-008 manual and browser verification

| Field | Value |
|---|---|
| Status | Technical review complete |
| Evidence date | 2026-08-26 |
| Browser | Codex in-app Chromium browser |
| Viewports | 959 by 900 and 390 by 844 CSS pixels |
| Languages | English and Traditional Chinese |
| Data | Synthetic state fixture plus sanitized live-result observations |

## Primary-result review

The E10-007 live production route was reviewed in both languages against the
configured read-only source. One selected companion and one objective produced
one authoritative result. Current, target, and gap remained separate, and the
result explained its outcome, evidence, limitations, registry state, phases,
alternatives, conflicts, bounds, diagnostics, and refresh behavior.

The representative live case was already satisfied. It truthfully displayed
no next phase instead of offering unnecessary work. The committed positive-gap
golden case likewise displays the exact gap but no phase, because the verified
opportunity registry is empty. Together they show that the same presentation
can explain satisfaction and a positive gap without implying reachability,
prediction, or automation.

No companion name, character ID, source reference, save-derived value,
fingerprint, machine path, or captured configured-save image is committed.

## Synthetic surrounding-state matrix

`fixtures/E10-008-companion-development-state-matrix.html` contains invented
copy for the ten required non-result states in a fixed order:

1. loading;
2. empty;
3. stale evidence;
4. changed source revision;
5. request validation;
6. source failure;
7. unsupported source or objective;
8. evidence incomplete;
9. bounded planning; and
10. cancellation.

Each card contains English and Traditional Chinese with the same fact and retry
boundary. Loading disables action. Validation and unsupported states explain
the correction boundary. Stale, changed-revision, source-failure,
evidence-incomplete, bounded, and cancelled states use concise status/alert
semantics without exposing an exception, path, partial payload, guessed value,
or previous partial plan. Buttons only read or retry; none imply teaching,
training, recruitment, equipment, assignment, or game control.

## Responsive and accessibility observations

At 959 by 900, the content viewport and document width were both 944 pixels.
All ten cards used two readable columns. At 390 by 844, the content viewport and
document width were both 375 pixels and the matrix became one 351-pixel column.
All 12 native buttons remained visible, and neither viewport had horizontal
overflow.

The fixture contains one main landmark and one page heading, two polite status
regions, and eight alert regions. Keyboard focus advanced from the English
retry control to the paired Traditional Chinese control. The active native
button displayed a three-pixel solid focus outline. The page contained no raw
Domain/API enum notation or Windows/AppData/secret/save path-like text.

Production component tests separately pin result-heading focus recovery, polite
atomic announcements, native disclosure, reduced motion, copy confirmation,
and print exposure. The E10-007 live review verified the same single semantic
DOM, copy collection, print boundary, and language remapping at the required
viewports.

## Bilingual conclusion

**English:** The primary result explains an already-satisfied or positive-gap
case without inventing a development step. The surrounding states give one
clear next manual action, preserve unknown and unsupported evidence, disclose
bounds, and never imply that the helper can change the game.

**繁體中文：** 主要結果能誠實說明「已符合」或「存在正差距」，但不會在缺少已驗證機會時捏造培養步驟。周邊狀態提供單一、清楚的手動下一步，保留未知與不支援的證據狀態，揭露界限，且不暗示助手能修改遊戲。

The bilingual manual and browser behavior passes. Independent review and the
product-owner completion decision remain separate closure gates.
