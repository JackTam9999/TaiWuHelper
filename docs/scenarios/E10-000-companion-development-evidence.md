# E10-000 companion-development evidence gate

| Field | Value |
|---|---|
| Status | Accepted for a gap-only first vertical |
| Epic | [EPIC-010](../roadmap/epic-010/EPIC.md) |
| Backlog item | [E10-000](../roadmap/epic-010/BACKLOG.md#e10-000--freeze-the-selected-companion-development-evidence-boundary) |
| Inspection date | 2026-08-25 |
| Steam application/build | App `838350`, build `24769549` |
| GameData product version | `1.0.0+3918df411fc7c67fdc7f0094ca8619eacfe9da20` |
| Evidence result | `GAP_ONLY` |

## Decision

Epic 10 may proceed, but its first vertical is an evidence-aware gap report,
not an actionable development plan.

The approved objective is
`MARTIAL_BASE_APTITUDE_TARGET` version `1`: one selected companion, one stable
martial-discipline identity in the installed 14-entry catalogue, and one
explicit minimum saved-base qualification target. The target is an
aspirational request value. It is not a claim that the value can change or that
the companion can reach it.

No inspected opportunity passed the independent evidence gate for all of:

1. exact effect on the selected companion;
2. hard requirements and eligibility;
3. current availability from the same immutable save revision;
4. cost or resource semantics;
5. timing and re-read boundary; and
6. exact-version verified evidence.

The production opportunity registry is therefore empty for the first vertical.
An unmet target may be reported as a positive gap, but it cannot generate a
phase, step, implied action, probability, or reachability claim. E10-001 through
E10-008 are narrowed accordingly in the backlog and in the
[companion-development evidence boundary](../architecture/COMPANION-DEVELOPMENT-EVIDENCE-BOUNDARY.md).

## Method

The decision uses only read-only evidence:

1. trace the implemented Epic 6 and Epic 7 contracts and their tests;
2. inspect exact-version public assembly metadata and installed XML member
   identities without treating names or descriptions as mechanics;
3. run the existing guarded configured-save candidate snapshot integration
   scenario; and
4. compare SHA-256 values before and after metadata inspection and rely on the
   production archive revision guard during the configured-save read.

Only versions, aggregate counts, availability states, timing bounds, and opaque
decisions are committed. Local paths, save hashes, companion identifiers,
names, values, and proprietary content are excluded.

The metadata inspection found 425 public member-identity matches containing
development-adjacent terms under the relevant Character, Taiwu, Reading,
Building, Organization, and Item namespaces. That count proves discoverability
only. It does not establish the effect, requirements, availability, cost, or
ordering of any opportunity.

## Existing contract trace

| Concern | Implemented authority | Reuse decision |
|---|---|---|
| Stable character identity | `CandidateIdentity` over a positive saved character ID | Reuse exactly; display name and shortlist position never identify a baseline |
| Candidate sources | `GetGroupCharIds()` and the bounded `GetVillagersForWork(true, false)` projection | Reuse the source-union membership facts; neither source proves development eligibility |
| Membership consistency | Roster, Domain group, character group, village-work source, living state | Reuse typed confirmed, incomplete, unsupported, stale, and conflicting evidence |
| Immutable profile | `CandidateProfile` plus `CandidateProfileSourceVersions` | Reuse save SHA-256, GameData, profile mapping, catalogue, schema, provenance, facts, conflicts, omissions, and fingerprint |
| Snapshot read | `ICompanionCandidateSnapshotReader` and one `TaiwuArchiveReadSession` projection | Reuse one configured-path-only, revision-guarded read; do not add per-field or per-candidate archive opens |
| Enrichment | `CompanionCandidateEnrichmentResult` | Reuse learned/equipped membership and catalogue definition evidence only; detailed progress is explicitly not requested by approved roles |
| Role definition | `VerifiedCompanionRoleDefinitions` | Reuse source-version and discipline identity rules; a current role score is not a development objective |
| Evaluation | `CompanionRoleEvaluation` and hard-gate outcomes | Reuse evidence-state semantics, never its score as future potential |
| Shortlist | `CompanionRoleShortlist` and canonical state partitions | A selected entry may supply identity and snapshot scope; rank is not part of development baseline identity |
| Comparison | `CompanionRoleComparison` | Exact current evidence may be displayed, but relative merit cannot prove a future path |
| Village workforce | Epic 7 approved candidate source and snapshot semantics | May establish bounded candidate-source membership only; assignment and learning mechanics remain separate claims |

These contracts are described in the existing
[candidate sources](../architecture/COMPANION-CANDIDATE-SOURCES.md),
[candidate snapshot](../architecture/COMPANION-CANDIDATE-SNAPSHOT.md),
[candidate enrichment](../architecture/COMPANION-CANDIDATE-ENRICHMENT.md),
[role evaluation contract](../architecture/COMPANION-ROLE-EVALUATION-CONTRACT.md),
and [candidate comparison](../architecture/COMPANION-CANDIDATE-COMPARISON.md)
documents.

## Succession precursor boundary

`SUCCESSION_CANDIDATE_READINESS` is exactly:

```text
complete saved-base capability breadth index - exact saved current age
```

The breadth index is available only when all 6 saved-base main attributes, 14
saved-base martial qualifications, and 16 saved-base life-skill qualifications
are confirmed and compatible. It is the equal-weight mean of the three rounded
category means. The age component is the exact saved current age and is shown
separately.

This transparent current-base pre-screen does not establish:

- remaining lifespan, death timing, or future availability;
- inheritance or succession eligibility;
- transferable skills, progress, features, items, resources, or relationships;
- future growth, training efficiency, teaching success, or learning success;
- a suitable source/recipient pair, timing window, or cost; or
- an action recommendation or a universally best successor.

It cannot be selected as the first actionable Epic 10 objective. It may appear
only as contextual current evidence with the same limitation adjacent to it.

## Source inventory

| Source | Version/revision and freshness | Permitted evidence | Read-only boundary | Development limitation |
|---|---|---|---|---|
| Configured save | One SHA-256-bound immutable revision captured per request | Candidate identity, approved source membership, living state, saved-base capabilities, current age, learned/equipped identities, feature IDs, and location where available | Configured path only; one guarded archive session; discard the entire result if the revision changes | Does not explain how a current value may change |
| Installed `GameData.dll` and `GameData.Shared.dll` | Exact product version above | Public type/member shapes and version identity | Metadata or existing approved standalone-safe getters only | A member name or callable shape is not an effect or availability rule |
| Installed XML documentation | Exact installed build above | Typed labels and member documentation | Read-only metadata inspection | Localized or descriptive text cannot authorize mechanics |
| Installed language resources | Exact files resolved from the installed product and language context | English and Traditional Chinese presentation labels | Read-only; excluded from semantic fingerprints except source version where already contracted | Labels never choose objectives, gaps, or opportunities |
| Helper combat-skill catalogue | Existing helper-owned catalogue source identity and lifecycle state | Stable skill definitions and already verified combat-effect facts | Helper-owned read/rebuild lifecycle; never a game-owned write | Contains no verified companion-development availability or effect registry |
| Verified helper rules | Epic 6 role versions, profile mapping `3`, fingerprint schema `3`, capability summary `1` | Current-role evaluation and current saved-base arithmetic | Pure immutable Domain rules | A role score is not a future target or path |
| Manual observations | None accepted for the first vertical | None | No upload, screenshot, OCR, or persistence path is introduced | A player memory or untyped observation cannot authorize an opportunity |

Source precedence never permits a later source to upgrade a missing saved fact
or missing opportunity rule. A different save revision, GameData version,
profile mapping, objective version, or registry version requires a new result.

## Current-fact classification

| Requested field | Classification | Exact first-vertical treatment |
|---|---|---|
| Selected companion identity | Available | Stable saved character ID from an approved candidate snapshot |
| Current saved-base main attributes | Available when confirmed | Context only; not part of the first martial objective gap |
| Current saved-base martial aptitude | Available when confirmed | Authoritative current value for the selected discipline |
| Current saved-base life-skill aptitude | Available when confirmed | Reserved for a later separately selected objective |
| Current modified qualification/attainment | Unsupported in the standalone reader | Retain `Unsupported`; never substitute saved base or zero |
| Learned martial progress | Partially available | Learned skill identities are available; detailed page/power progress for the selected companion is not authorized by the approved role snapshot |
| Learned life-skill progress | Partially available | Learned identity is available; reading state and future study path are not admitted to the first baseline |
| Equipment | Partially available | Equipped martial identities are current supporting facts; equipment inventory, modifiers, legal changes, and future availability are unavailable |
| Features | Identity available; mechanics unsupported | Preserve feature IDs as evidence only; do not infer aptitude or growth effects |
| Roster/group membership | Available or explicitly conflicting | Reuse roster and two group checks; conflicts remain conflicts |
| Village-work candidate membership | Available for the bounded source call | Does not prove assignment, teacher, student, building, or learning eligibility |
| Living state | Available when confirmed | Candidate eligibility fact only; no lifespan inference |
| Location | Available where the save supplies valid IDs | Descriptive only; does not prove access or travel availability |
| Relationship | Unavailable | No confirmed current relationship fact enters the first baseline |
| Current age | Available when confirmed | Descriptive current fact only; not a remaining-time or potential estimate |
| Resources/currency | Unavailable and out of scope | No cost is treated as free or satisfied |
| Books/pages/inventory | Unavailable for the selected companion planning scope | Learned membership cannot prove book ownership, pages, access, or readable state |
| Teaching availability | Unsupported | No teacher, recipient, relationship, book, interaction, cost, or outcome rule is admitted |
| Training availability | Unsupported | No exact standalone-safe training action and contribution contract is admitted |
| Transfer availability | Unsupported | No source/recipient/content/timing/cost/effect rule is admitted |
| Inheritance/succession | Unsupported and non-actionable | The bounded precursor cannot satisfy any inheritance gate |
| Live modifiers | Unsupported | Standalone calls enter unavailable live special-effect behavior |

`Partially available` means the listed current fact is representable, not that
the associated mechanic exists. At runtime every fact still carries its exact
confirmed, incomplete, unsupported, stale, or conflicting state.

## Approved objective

| Property | Decision |
|---|---|
| Identity | `MARTIAL_BASE_APTITUDE_TARGET` |
| Semantic version | `1` |
| Supported source version | Exact GameData product version above; profile mapping `3`; fingerprint schema `3`; 14-entry martial discipline catalogue |
| Selected companion | One stable `CandidateIdentity` from the same immutable snapshot |
| Capability | `BaseMartialQualification` plus one `CandidateDisciplineIdentity(Martial, 0..13)` |
| Target kind | Explicit minimum |
| Target value | Explicit signed `Int16` request value; no helper-selected ideal, percentile, or default |
| Current fact | Confirmed saved-base `Int16` from the same selected profile and source versions |
| Gap states | `Satisfied`, `PositiveGap`, `CurrentUnavailable`, `CurrentStale`, `CurrentConflicting`, `ObjectiveUnsupported`, or equivalent typed states |
| Evidence | Current fact provenance plus objective/rule/source versions |
| Reachability | Unknown; never inferred from the gap |

The target is deliberately request-owned. Localized discipline labels are
display-only, and fingerprints use stable typed identity and invariant numeric
text.

## Proposed opportunity assessment

| Proposed opportunity | Exact effect required | Requirements and availability required | Cost/timing required | Evidence result |
|---|---|---|---|---|
| Companion learns a martial skill | Exact added skill/progress and any saved-base/current aptitude effect | Selected companion eligibility, teacher/source, skill/book/page access, relationship, prior progress, grade, and current interaction availability | Resource/currency/time cost, success semantics, phase completion, and re-read point | Public teaching/learning names and display fields exist, but none establish the full rule for the selected companion; `Unsupported` |
| Village-role martial learning | Exact contribution of one role cycle to the selected companion | Current role eligibility, assignment, teacher/book/building state, interval, success/repeat rules, and current availability | Cycle timing, cost, probability interpretation, and post-cycle save evidence | Display fields expose learning-adjacent values, but the snapshot lacks the coherent inputs and verified effect contract; `Unsupported` |
| Building/book teaching | Exact learned content or qualification/progress change | Building identity/state, leader, member, teachable book/pages, access, capacity, and recipient eligibility | Resource consumption, timing, failure behavior, and refresh checkpoint | `TeachBookData`-shaped metadata is insufficient and current availability is not projected; `Unsupported` |
| Feature-based aptitude change | Exact typed feature effect on the selected base/current capability | Current compatible feature, acquisition/removal rule, eligibility, stacking, and versioned mapping | Acquisition cost, timing, conflicts, and persistence | Feature IDs and qualification-named configuration fields do not prove a future acquisition or exact applied effect; `Unsupported` |
| Equipment/tool development | Exact current capability contribution and active conditions | Owned compatible item, equip legality, slot, durability, active state, and target compatibility | Item cost, transfer/equip timing, replacement conflicts, and re-read point | Current equipped combat-skill identities are not an equipment opportunity or modifier inventory; `Unsupported` |
| General training/study | Exact deterministic contribution to the selected target | Trainer, location, relationship, qualification, access, current action state, and all hard gates | Resource/time cost, success/failure behavior, bounds, and completion evidence | No complete exact-version standalone-safe source contract was found; `Unsupported` |
| Transfer or inheritance | Exact transferable content and recipient result | Source/recipient eligibility, succession state, relationship, selected content, timing window, and exclusion rules | Transfer cost, ordering, irreversible choices, and post-event re-read | The succession precursor supplies none of these facts; avatar/configuration names are unrelated or insufficient; `Unsupported` |

Raw member identities, effect descriptions, localized names, apparent ID
relationships, historical behavior, and community memory are explicitly
insufficient. A known definition also would not prove current availability.
Missing availability is `Unknown` or `Unsupported`, not confirmed absence,
unmet prerequisite, current availability, or free cost.

## First-vertical result contract

The gap-only workflow may return:

- `Satisfied`: confirmed current saved-base value meets the explicit target;
- `GapReported`: confirmed current value is below the target, with no steps;
- `EvidenceIncomplete`: the current fact or snapshot is incomplete;
- `Stale`: a required revision or rule identity is stale;
- `Conflict`: required current evidence conflicts; or
- `Unsupported`: the objective or source version is unsupported.

`PlanAvailable` and `ManualConfirmationRequired` are not reachable production
outcomes in this vertical because no opportunity is admitted. The result has
zero phases, zero steps, zero alternatives, and an explicit diagnostic stating
that a gap does not prove reachability. A fresh save re-read is the only manual
checkpoint, and only when current evidence is stale, changed, or incomplete.

## Numeric bounds

| Bound | First-vertical limit |
|---|---:|
| Configured-save reads per request | 1 |
| Selected companions | 1 |
| Objectives | 1 |
| Capability targets | 1 |
| Gap evaluations | 1 |
| Production opportunities admitted | 0 |
| Opportunity definitions inspected per request | 0 |
| Phases | 0 |
| Steps | 0 |
| Explored combinations | 0 |
| Result alternatives | 0 |
| Candidate profiles scanned to resolve selected identity | 512 |
| Cold source-read budget | 30 seconds |
| Warm unchanged-revision budget | 2 seconds |

Cancellation is checked before the source read, after the source read, during
bounded selected-identity resolution, and before gap construction. Reaching
the profile bound produces an explicit incomplete-coverage result.

## Representative evidence matrix

| Case | Sanitized shape | Expected result |
|---|---|---|
| `E10-REP-SYN-SATISFIED-001` | Confirmed selected saved-base aptitude equals or exceeds the explicit minimum | `Satisfied`; no opportunity, phase, or step |
| `E10-REP-SYN-GAP-001` | Confirmed selected saved-base aptitude is below the explicit minimum | `GapReported`; positive exact gap; reachability unknown; no step |
| `E10-REP-SYN-UNKNOWN-001` | Selected current fact is incomplete | `EvidenceIncomplete`; no arithmetic and no zero fallback |
| `E10-REP-SYN-CONFLICT-001` | Two incompatible current values remain unresolved | `Conflict`; retain evidence candidates; no selected value |
| `E10-REP-SYN-UNSUPPORTED-001` | Unsupported source version or only a live-modified getter exists | `Unsupported`; no old-rule fallback |
| `E10-REP-SYN-OPPORTUNITY-UNKNOWN-001` | A learning-adjacent definition exists without current availability | No admitted opportunity and no plan step |
| `E10-REP-LOCAL-BASELINE-001` | One approved current candidate supplies a confirmed martial saved-base fact | Baseline can be selected and repeated from one immutable snapshot |

No `Actionable` representative is claimed. The E10-000 gate removed that state
from the first vertical rather than fabricating a passing opportunity.

## Hash and non-interference plan

Representative integration verification captures length, last-write time, and
SHA-256 before and after every source actually read:

1. configured save;
2. `GameData.dll` and `GameData.Shared.dll`;
3. installed XML documentation when metadata inspection is part of the run;
4. every language file resolved for selected companion and discipline labels;
5. GameData configuration sources used by the helper catalogue;
6. helper-owned catalogue database and cache files, when opened;
7. local configuration and user-secret storage, fingerprinted without logging
   content or paths; and
8. committed sanitized fixtures.

Game-owned and configuration sources must be byte-identical. Helper-owned
catalogue/cache files must also be unchanged in the gap-only workflow because
it performs no catalogue rebuild. Fixture writes are forbidden during tests.

The 2026-08-25 metadata run guarded the Steam manifest, `GameData.dll`,
`GameData.Shared.dll`, and `GameData.Shared.xml`: **4 inspected, 4 unchanged**.
The existing configured-save candidate snapshot integration test passed on the
current source in 25.244 seconds, including its own before/after source equality
assertion. The result contained no committed local identity, value, path, or
hash.

Verification commands:

```powershell
dotnet test .\tests\TaiWu.Infrastructure.IntegrationTests\TaiWu.Infrastructure.IntegrationTests.csproj `
  --no-restore -- `
  --filter-method "TaiWu.Infrastructure.IntegrationTests.CompanionCandidateSnapshotIntegrationTests.Candidate_snapshot_is_one_revision_repeatable_bounded_and_read_only" `
  --output Detailed --show-live-output on

git diff --check
```

Result: **1 integration test passed; Markdown link targets resolved; JSON
metadata parsed; diff whitespace check passed.**

## Evidence-gate conclusion

E10-000 authorizes implementation of the narrowed E10-001 through E10-008
gap-only vertical. It does not authorize a development opportunity registry
with production entries, a phased planner, or action-oriented UI copy.

A future change may promote an opportunity only through a new version-matched
evidence decision that independently establishes effect, requirements,
availability, cost, timing, representative fixtures, bounds, and source
non-interference. Until then, a detailed exact gap is the complete and truthful
product result.
