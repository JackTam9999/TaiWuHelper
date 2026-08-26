# EPIC-010: Evidence-aware companion development planner

| Field | Value |
|---|---|
| Status | In progress |
| Milestone | 10 |
| Target release | TBD |
| Last updated | 2026-08-26 |

## Summary

Help the player turn a selected 同道 and a chosen future role into an honest,
staged development plan. Epic 10 compares one immutable current companion
baseline with one explicit, versioned capability objective, identifies the
evidence-backed gaps, and recommends only development opportunities whose
availability, requirements, effects, and ordering are verified for the same
save and GameData version.

The intended information flow is:

```text
One immutable selected-companion snapshot
    + one versioned future-role objective
    + one verified development-opportunity registry
    -> current capability baseline
    -> typed target gaps and conflicts
    -> eligible, unavailable, and unknown opportunities
    -> bounded phased development plan
    -> bilingual explanation and manual checkpoints
```

Epic 6 already provides an evidence-aware companion finder, immutable candidate
profiles, saved-base aptitude facts, role-local evaluation, deterministic
shortlists, and a bounded `SUCCESSION_CANDIDATE_READINESS` precursor. That
precursor is deliberately limited: complete saved-base capability breadth minus
exact current age is not remaining lifespan, inheritance eligibility,
transferable progress, future growth, or a development plan. Epic 10 must keep
that limitation visible and cannot promote the precursor into a stronger claim
without new evidence.

The helper remains information-only. It never trains, recruits, dismisses,
equips, teaches, assigns, moves, or otherwise changes a character, party, save,
game file, process, runtime value, or in-game state.

## Problem statement

The current product can answer which evidence-backed candidate best fits a
present role, but it cannot answer what the player should develop next:

- current role scores describe present saved facts, not future potential;
- the comprehensive breadth and succession-readiness indices do not identify
  a desired role, a capability threshold, or a legal path to reach it;
- the helper has no versioned registry of training, study, equipment, teaching,
  inheritance, or other development opportunities;
- missing live modifiers, relationship rules, access conditions, books,
  resources, time horizons, and transfer mechanics cannot be treated as zero
  cost or assumed availability;
- multiple desired roles may require incompatible priorities, but there is no
  typed conflict model;
- a static gap list does not explain prerequisite order, manual checkpoints,
  stale evidence, or when the save should be read again; and
- no single workflow binds the selected companion, objective, evidence,
  opportunities, plan, and explanation to one semantic identity.

Without an explicit evidence gate, a development feature would risk turning
localized descriptions, IDs, or general game knowledge into unsupported
mechanical advice.

## Primary user story

> As a player developing a selected 同道 for a chosen future role, I want the
> helper to show the verified gap from the character's current state and a
> staged list of development priorities, while clearly separating available
> actions, manual confirmations, future prerequisites, and unknown mechanics,
> so I can make decisions without being promised speculative growth.

## Supporting user stories

- As a player, I select one current companion or one candidate already exposed
  by an approved Epic 6 or Epic 7 source.
- As a player, I choose one versioned development objective before any gap or
  priority is calculated.
- As a player, I can see the current fact, target threshold, gap, provenance,
  freshness, and confidence for every relevant capability.
- As a player, I can distinguish a verified opportunity available now from an
  opportunity requiring manual confirmation, an unmet prerequisite, or an
  unsupported mechanic.
- As a player, I receive phases and checkpoints rather than an unbounded list
  pretending that every future step is currently knowable.
- As a player, I can compare two objectives and see explicit priority conflicts
  without receiving one opaque universal-build score.
- As a player, I can see when the plan is already satisfied, partially
  actionable, evidence-incomplete, unsupported, stale, or conflicting.
- As a player, I know which facts must be checked manually and when a fresh save
  read is required before recalculation.
- As an API consumer, I receive immutable typed baseline, objective, gap,
  opportunity, phase, step, conflict, readiness, and evidence contracts.
- As a bilingual, keyboard, or narrow-screen user, I receive the same planning
  facts without relying on color, hidden hover text, or a wide-only matrix.

## Goals

1. Freeze the exact product boundary and verify which development mechanics can
   be read and interpreted for the supported version before planning begins.
2. Reuse the existing companion candidate and enrichment snapshots rather than
   creating a second character identity or eligibility model.
3. Read one immutable selected-companion baseline with source version,
   fingerprint, provenance, freshness, omissions, and conflicts.
4. Define explicit versioned development objectives with capability targets,
   hard prerequisites, optional priorities, and stable semantic identity.
5. Separate current capability facts, desired target facts, and development
   opportunity facts so none can silently prove another.
6. Calculate typed gaps without converting unavailable or conflicting values to
   zero, false, satisfied, or safe defaults.
7. Admit a development opportunity only through version-matched verified rules
   for its effect, requirements, availability boundary, and evidence.
8. Produce a deterministic, cancellable, bounded phased plan that respects hard
   prerequisites before preferences or marginal benefit.
9. Distinguish `ReadyNow`, `PlanAvailable`, `ManualConfirmationRequired`,
   `EvidenceIncomplete`, `Unsupported`, and `Conflict` outcomes or equivalent
   typed states.
10. Expose conflicts between multiple desired roles instead of averaging them
    into an impossible universal build.
11. Bind snapshot, objective, registry, gaps, selected opportunities, phases,
    explanations, and diagnostics to one coherent semantic fingerprint.
12. Deliver typed Application/API contracts and one bilingual, responsive,
    accessible, read-only planning surface.
13. Verify determinism, source non-interference, bounded work, cancellation,
    version behavior, localization parity, and representative current data.

## Non-goals

- Predicting future stats, growth rate, remaining lifespan, death, inheritance
  success, recruitment success, teaching success, or any other probability.
- Treating age as remaining lifespan or the succession-readiness precursor as
  proof of inheritance eligibility or transferable progress.
- Recommending inheritance, transfer, teaching, training, equipment, books, or
  resources until their relevant mechanics and availability are verified.
- Declaring one companion, objective, build, or development path universally
  optimal.
- Combining unrelated future roles into one hidden weighted score.
- Inferring mechanics from localized names, raw descriptions, category labels,
  apparent ID proximity, community memory, or historical behavior alone.
- Simulating time, random events, relationship changes, resource production,
  combat outcomes, or progression that is not present in the source snapshot.
- Persisting plans, preferences, observations, or outcomes in the first
  delivery; that remains a separate PI-006 decision.
- Building the library and book inventory planner from PI-011 inside this epic.
- Capturing screenshots, performing OCR, accepting uploads, attaching to the
  game, reading runtime memory, or automating input.
- Recruiting, dismissing, training, teaching, equipping, moving, assigning, or
  modifying a character, party, village, save, game file, or process.

## Product principles

### Evidence decides whether planning is authorized

E10-000 is a hard evidence gate. If the supported save and GameData sources can
verify current gaps but cannot verify actionable development opportunities,
the first vertical narrows to an evidence-aware gap report. The product must
not fabricate steps merely to preserve the word “planner.”

### Current state, target state, and opportunity are separate claims

A current aptitude does not prove a future target is reachable. A target does
not prove an opportunity exists. An opportunity definition does not prove it is
currently available to the selected companion. Each claim retains its own
version, provenance, availability, and evidence.

### Objective comes before prioritization

The player chooses one explicit future role or capability objective before the
system orders gaps. Priorities from different objectives are not comparable
unless a separate comparison contract exposes their conflicts and limitations.

### Hard prerequisites precede benefit

Ownership, eligibility, access, relationship, book/page state, resources,
current qualification, version, or other verified hard requirements are
evaluated before any preference or marginal-development ordering. A score can
never compensate for an unsatisfied or unknown hard gate.

### Unknown is not zero and future is not current

Unavailable, stale, conflicting, or unsupported facts remain explicit. A
future prerequisite is not counted as current capability, and an unverified
cost is not free.

### Plans are phased and revalidated

The planner recommends only the next bounded verified phase plus any later
phase whose prerequisites are explicitly established. Each phase states what
must be confirmed manually and when a fresh immutable snapshot is required.

### Conflicts remain visible

If two goals compete for time, books, equipment, qualification, or other
verified resources, the product reports a conflict. It does not silently
average the goals or invent a universal optimum.

### Stable semantics, localized presentation

Stable IDs, normalized values, versioned rule identities, and typed facts drive
all decisions. English and Traditional Chinese labels are presentation only
and never select a rule or opportunity.

### Absolute game non-interference

Every output is advice for manual use. The planner and its UI introduce no
command, process, input, persistence, or write path into game-owned state.

## First-delivery boundary

The first delivery targets one selected character and one initial objective
whose current facts and development opportunities pass E10-000. The evidence
gate chooses the smallest trustworthy vertical from:

1. one martial-discipline capability objective;
2. one life-skill capability objective; or
3. an evidence-aware gap-only objective when no actionable opportunity is
   sufficiently verified.

The first delivery does not promise a complete lifetime plan. It must produce
one of these honest outcomes:

- the target is already satisfied by current evidence;
- at least one verified next phase is available;
- manual confirmation is required before a phase can be selected;
- known prerequisites block the next phase;
- evidence is insufficient to recommend a step; or
- the objective or source version is unsupported.

Inheritance or succession may appear only as an explicitly unsupported or
evidence-incomplete objective until eligibility, transferable content,
recipient/source constraints, timing, and effect semantics are independently
verified.

## Source-of-truth decisions

| Fact | Initial authority | Boundary |
|---|---|---|
| Selected character identity and current saved profile | One immutable configured-save snapshot | A display name or shortlist position is not identity |
| Current saved-base capability | Existing typed companion profile facts | Live modifiers remain unavailable unless independently verified |
| Current membership, village, or candidate eligibility | Existing approved Epic 6/Epic 7 evidence | Enumeration alone does not prove eligibility |
| Objective and target thresholds | Versioned helper rule registry or explicit typed request | A target is a planning objective, not proof of reachability |
| Development opportunity mechanics | Version-matched verified rule evidence | Raw descriptions and localized text cannot authorize a step |
| Opportunity availability and prerequisites | Current snapshot plus verified requirement rules | Missing evidence is `Unknown`, not available or absent |
| Books, resources, equipment, relationships, time, inheritance | Separate verified typed sources when authorized | Omitted from actionable planning until their semantics pass E10-000 |
| Labels | Installed language resources or approved helper text | Labels never drive mechanics |

## Proposed capability model

The final names may change during implementation, but the domain must preserve
these distinctions:

- `CompanionDevelopmentObjective`: one versioned future role and its target
  capabilities, hard prerequisites, preferences, and evidence.
- `CompanionDevelopmentBaseline`: the selected character's immutable current
  facts, versions, fingerprint, omissions, conflicts, and provenance.
- `CompanionCapabilityGap`: current fact, target fact, gap state, decisive
  evidence, and limitation.
- `CompanionDevelopmentOpportunity`: verified effect, requirements,
  availability boundary, cost/resource facts, evidence, and stable identity.
- `CompanionOpportunityEvaluation`: satisfied, unsatisfied, unknown,
  conflicting, unsupported, or future-prerequisite gate results.
- `CompanionDevelopmentPhase`: ordered bounded steps, entry conditions, manual
  checks, expected verified contribution, and re-read checkpoint.
- `CompanionDevelopmentPlan`: outcome, selected phases, unselected eligible
  alternatives, unresolved gaps, conflicts, bounds, and fingerprint.

## Application and UI boundary

- One Application workflow reads or reuses one selected-companion snapshot,
  resolves the exact objective and opportunity registry for its source version,
  evaluates gaps, and creates one plan.
- API contracts remain API-owned and do not expose machine paths, raw save
  payloads, proprietary configuration content, or Domain objects directly.
- The UI shows one primary plan outcome, current-versus-target gaps, the next
  verified phase, later conditional phases, alternatives, conflicts, evidence,
  bounds, and manual refresh checkpoints.
- Unknown and confirmed absence use different text and states.
- Copy and print preserve all decisive facts while remaining information-only.
- Keyboard, focus, live-region, narrow-layout, reduced-motion, and bilingual
  behavior follow the project presentation guidelines.

## Dependencies

- Epic 2 version-aware catalogue and character skill atlas.
- Epic 3 provenance, observation, conflict, and unavailable-state semantics.
- Epic 4 comparison and manual change-plan foundations where applicable.
- Epic 6 companion identity, candidate profile, role evaluation, shortlist, and
  succession-readiness precursor.
- Epic 7 approved village candidate source where used.
- ADR-0001 absolute game non-interference.
- PI-006 persistence and PI-011 library planning remain separate decisions.

## Delivery strategy

| Order | Slice | Outcome |
|---:|---|---|
| 0 | Evidence and boundary | Current facts, opportunity sources, and the smallest authorized objective are frozen |
| 1 | Selected-companion snapshot | One immutable current baseline is read and versioned |
| 2 | Objective and gap Domain | Targets, baselines, gaps, conflicts, and fingerprints are typed |
| 3 | Opportunity registry | Only verified development mechanics can become actionable candidates |
| 4 | Phased planner | Hard-feasible opportunities become a bounded ordered plan |
| 5 | Application orchestration | One snapshot, one objective, one registry, and one result remain coherent |
| 6 | API | Typed request/response and safe failure mapping are exposed |
| 7 | UI | One bilingual accessible manual planning surface is delivered |
| 8 | Verification and completion | Representative, safety, determinism, and product review close the epic |

Detailed acceptance criteria and implementation order are in
[the Epic 10 backlog](./BACKLOG.md).

## Epic acceptance criteria

- [ ] E10-000 records a version-matched evidence decision and either authorizes
      at least one actionable development opportunity or explicitly narrows the
      first vertical to a gap-only result.
- [ ] One immutable selected-companion snapshot supplies the current baseline,
      source versions, provenance, omissions, conflicts, and fingerprint.
- [ ] Versioned objectives, capability gaps, opportunities, gate evaluations,
      phases, plan outcomes, bounds, and fingerprints are immutable Domain
      contracts.
- [ ] Missing, stale, conflicting, unsupported, and future facts remain distinct
      from zero, absence, satisfied, and current facts.
- [ ] The planner evaluates all verified hard prerequisites before preference
      or marginal-development ordering.
- [ ] The result is deterministic, cancellable, bounded, and explicit about
      search coverage, pruning, and incomplete evidence.
- [ ] Multiple objectives expose their priority and resource conflicts without
      producing an opaque universal score.
- [ ] Application and API bind one snapshot revision, objective version,
      opportunity registry, gaps, phases, and result identity.
- [ ] The primary UI explains current state, target state, next phase,
      conditional later phases, alternatives, conflicts, evidence, and refresh
      checkpoints in English and Traditional Chinese.
- [ ] No output predicts growth, lifespan, inheritance success, or another
      unsupported probability.
- [ ] No code path recruits, trains, teaches, equips, assigns, controls, or
      modifies the game, save, process, runtime state, or proprietary sources.
- [ ] Automated and representative verification proves source non-interference,
      deterministic repetition, version behavior, cancellation, bounds,
      localization parity, accessibility, and performance.
- [ ] An independent review finds no remaining P0 or P1 correctness, safety,
      evidence, accessibility, localization, or contract issue.
- [ ] The product owner records the Epic 10 completion decision.

## Risks and mitigations

| Risk | Mitigation |
|---|---|
| The product invents a training path from a current score | Require a separate verified opportunity registry and E10-000 evidence gate |
| Age is mistaken for remaining lifespan | Preserve the precursor limitation and forbid lifespan or success claims |
| A target threshold is treated as reachable | Keep target, opportunity, and current availability as separate facts |
| Unknown cost or access becomes free | Use typed unknown/unsupported/conflicting gate results before ranking |
| A full-lifetime plan becomes speculative | Bound the next verified phase and require explicit re-read checkpoints |
| Multiple roles create an impossible universal build | Report conflicts and compare objective-local plans only |
| Historical mechanics are applied to current data | Resolve objective and opportunity registries from the immutable source version |
| Repeated character reads become slow or incoherent | Read or reuse one batched immutable snapshot per request |
| Labels or raw text become mechanics | Restrict rule selection to stable IDs and independently verified typed evidence |
| Planning drifts into game control | Architecture and API tests forbid commands, process access, input, and mutation |

## Completion rule

Epic 10 is complete only when E10-000 through E10-008 satisfy their acceptance
criteria, the representative vertical demonstrates an honest current-to-target
result, every actionable step is backed by version-matched evidence, all
sources remain unchanged, independent review reports no remaining P0/P1 issue,
and the product owner records the completion decision. A detailed gap report
is preferable to a speculative plan and may be the correct first outcome when
the evidence gate does not authorize development opportunities.
