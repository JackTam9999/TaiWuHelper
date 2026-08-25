# Companion development presentation architecture

| Field | Value |
|---|---|
| Status | Implemented for E10-007 |
| Epic | [EPIC-010](../roadmap/epic-010/EPIC.md) |
| Backlog item | [E10-007](../roadmap/epic-010/BACKLOG.md#e10-007--present-one-bilingual-accessible-development-plan) |
| Application source | [Companion development Application](./COMPANION-DEVELOPMENT-APPLICATION-WORKFLOW.md) |
| API contract | [Companion development API](./COMPANION-DEVELOPMENT-API.md) |

## Purpose and boundary

The `/companion-development` Blazor page presents one information-only
workflow for one approved companion, one saved-base martial-aptitude objective,
one discipline, and one explicit target. It explains the authoritative
planning result without constructing a second plan in Presentation.

The surface cannot train, teach, equip, recruit, assign, move, inherit from, or
otherwise change a companion. It has no save-path, upload, screenshot, OCR,
process-control, input-automation, persistence, command, or write capability.
Selection values are opaque helper-local option keys; character IDs, source
identities, revisions, fingerprints, machine paths, raw reason keys, and
exception text are never rendered.

## Selection and read lifecycle

Page initialization calls the existing comprehensive companion finder once to
obtain the approved candidate universe and reads the installed bilingual
discipline descriptors. The select renders localized names and context, not a
caller-supplied identifier. If either approved source is unavailable, the page
shows a retryable options notice and cannot submit a planning request.

An explicit `Review development gap` submission resolves the selected opaque
option to its in-memory identity and calls `IPlanCompanionDevelopment` once.
The Application layer performs the authoritative snapshot, approval, version,
gap, opportunity, and plan work. Presentation never calls a Domain planner,
opportunity registry, source adapter, or save reader directly.

A draft change after success marks the retained result as previous and makes it
inert. It cannot appear current under another companion, discipline, or target.
Language changes remap the retained authoritative result without another plan
read. Cancellation and disposal cancel only the helper-local pending request.

`TaiWuApiPort` is an optional host configuration used by isolated browser
verification. The normal loopback default remains `5056`; the option does not
alter API routing or network exposure.

## One presentation mapping path

`CompanionDevelopmentViewModelMapper` first delegates to
`CompanionDevelopmentResponseMapper`, so API and UI retain the same status,
outcome, gap, phase, step, opportunity, conflict, evidence, limitation, and
bounds facts. It then maps those typed contracts to closed bilingual labels and
semantic display models.

Missing, incomplete, stale, conflicting, and confirmed-zero current facts stay
distinct. No non-numeric state is converted to zero. The mapper localizes
evidence and limitation kinds instead of copying source references or reason
tokens. Candidate names come from the already-localized approved finder model;
discipline names come from installed display descriptors.

The primary outcome covers satisfied, verified-plan, manual-confirmation,
evidence-incomplete, blocked, unsupported, conflict, bounded, and cancelled
meanings. Request validation, missing candidate, unavailable save, unsupported
objective/version, stale registry, changed revision, source failure, and
cancellation use separate bilingual notices with retry enabled only when a new
read can change the result.

## Result semantics

The result begins with one outcome heading, explanation, companion name,
objective, discipline, and immutable-snapshot state. Each capability gap then
uses separate current, target, and gap definition cards plus visible state,
evidence, and limitations. Unique heading IDs preserve the region relationship
when a future authoritative result contains multiple gaps.

The next verified phase is a dedicated region. Conditional later phases follow
separately. Every phase and step retains prerequisites, verified contribution,
affected gap, limitation, and refresh checkpoint. Alternatives, unresolved or
rejected opportunities, conflicts, bounds, diagnostics, and supporting evidence
use native `details` disclosures. Conflicts remain typed explanations; the UI
does not combine objectives into a universal score.

The selection surface also discloses the bounded succession precursor exactly:
`complete capability breadth index - exact current age`. It explicitly says
that the value is not remaining lifespan, inheritance eligibility, or future
potential and is not offered as a development objective.

## Accessibility, responsive layout, copy, and print

The page uses labelled native selects, a numeric input, buttons, headings,
definition lists, lists, native disclosures, notes, status/alert roles, and one
polite result live region. Busy state disables the controls. Success focuses the
result heading; safe failure focuses the error summary. Visible focus and the
existing reduced-motion rule apply without hover-only content.

The same semantic DOM uses a maximum 959-pixel result width. At and below 959
pixels the hero and result metadata reflow; at 620 pixels controls, gaps,
phases, evidence, and bounds become one column. The shared header becomes a
wrapped row at 1000 pixels and a readable three-column navigation grid on phone
widths. No mobile-only duplicate result is rendered.

Copy temporarily opens every result disclosure, collects the complete rendered
text, restores each original open state, and writes that representation to the
browser clipboard. Print CSS hides selection controls and actions, makes every
closed disclosure body visible, removes decorative surfaces, preserves facts,
and avoids splitting individual gap, phase, step, evidence, and bounds cards.

## Verification

Mapper tests cover safe evidence, missing versus confirmed zero, bilingual fact
and order parity, the failure/retry matrix, complete localization keys, and
approved-name reuse. Rendered-component tests cover gap semantics, complete
English and Traditional Chinese results, next and conditional phases, step
details, alternatives, unresolved opportunities, conflicts, native disclosure,
previous-result inertness, semantic controls, live regions, and raw-ID hiding.

Architecture tests forbid source and mutation capabilities in Presentation,
pin the one Application planning path and approved selection path, enforce
helper-local event handlers, check safe display-model types, and assert
responsive, reduced-motion, complete-copy, and print contracts. The
[E10-007 browser review](../reviews/E10-007-companion-development-ui.md)
records live 959-pixel and 390-pixel checks in both languages.
