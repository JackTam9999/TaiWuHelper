# E10-008 automated verification

| Field | Result |
|---|---|
| Date | 2026-08-26 |
| Scope | Epic-10 correctness, evidence safety, determinism, bounds, performance, and presentation |
| Technical decision | Pass |
| Completion decision | Pending independent review and product owner |
| Proprietary data committed | None |

## Verification inventory

| Layer | Release result | Principal coverage |
|---|---:|---|
| Domain | 819 passed | contracts, canonical order, fingerprints, gaps, gates, registries, conflicts, bounds, cancellation, phases, alternatives |
| Application | 280 passed | one-snapshot coherence, version resolution, all outcome states, replacement, repeatability |
| Infrastructure unit | 159 passed | batched projections, source boundaries, cache behavior, no writes |
| API and Presentation | 505 passed | schema and mapping, bilingual typed reasons, safe failures, stable JSON, rendering states, copy and print |
| Architecture | 132 passed | dependency direction, immutable boundaries, path/payload safety, no process/game/write/upload/OCR capability |
| Guarded configured-save integration | 1 passed | reuse/current parity, bounded timings, exact work counts, source non-interference |

The five non-opt-in projects contain 1,895 passing tests. The configured-save
integration is reported separately because it is an explicitly authorized
local evidence run.

## Golden and behavior matrix

The sanitized golden contract is recorded in
[E10-008 companion-development golden vertical](../scenarios/E10-008-companion-development-golden-vertical.md).
It pins an exact baseline, minimum objective, positive gap, empty production
registry, empty hard-gate set, absent phase/checkpoint, empty alternatives,
coverage/work counts, and seven fingerprints. Pinning the planning members to
empty/null is deliberate: the verified registry contains no actionable
development mechanic, so the result must not invent one.

The complete suite additionally proves:

- satisfied objectives produce no unnecessary step;
- missing and incomplete current facts remain unknown instead of becoming
  zero;
- unknown availability is never promoted to available;
- unmet, unknown, conflicting, unsupported, and future hard gates decide before
  contribution or preference;
- unsupported source, inheritance, training, or other unverified mechanics
  produce no action;
- objective disagreement remains a deterministic typed conflict;
- opportunity and elapsed bounds disclose their reached bound, while
  cancellation is a typed zero-work result;
- unsupported historical/current version combinations never fall back to old
  rules; and
- repeated Domain, Application, and API semantics retain their fingerprints
  and stable JSON apart from explicitly excluded elapsed/capture diagnostics.

## Performance and bounded work

The configured-save representative run recorded the following sanitized
aggregate evidence:

| Measure | Observed |
|---|---:|
| Development snapshot status | Partial |
| Candidate source facts | 5 |
| Current facts | 103 |
| Cold source read | 21,581 ms |
| Reused snapshot projection | 9 ms |
| Warm development snapshot | 2 ms |
| Planning call | 2 ms |
| Planner source reads | 1 |
| Gap evaluations | 1 |
| Registered / evaluated opportunities | 0 / 0 |
| Phases / steps | 0 / 0 |
| Explored combinations | 0 |
| Reached bounds | 0 |

The executable guard requires a cold read at or below 30 seconds and a warm
development read at or below 2 seconds. The final guarded integration passed in
23.113 seconds total. The golden test completed in 0.844 seconds of test time.
The matrix also contains deliberate opportunity/elapsed bounds and cancellation
fixtures; no result uses global-optimum language.

## Non-interference

One representative command captured SHA-256, length, and last-write time before
and after the golden and configured-save runs. Thirteen existing external
control/source/configuration/fixture files had zero changes. Inside the
integration, eleven resolved save, game-assembly, and language-source files also
had zero changes. The path sets may overlap and are therefore not added into a
claimed unique total.

The guard included the configured save, existing helper catalogue/cache files
and SQLite sidecars, app settings, user-secrets file, Epic-10 JSON fixtures, and
the synthetic browser fixture. Only counts are recorded; paths, hashes, secret
values, source identities, and proprietary payloads were not printed or
committed.

## Presentation and architecture

Component tests pin every public result state, bilingual key, canonical
section, focus target, polite announcement, native disclosure, responsive
breakpoint, copy contract, and print contract. The separate synthetic browser
fixture exercises the ten surrounding request states at wide and narrow
viewports. Architecture tests scan the full companion-development Domain,
Application, API, and presentation boundaries for mutable or unsafe
capabilities.

## Release gate

```powershell
dotnet build TaiWu.slnx -c Release --no-restore -m:1
dotnet test tests/TaiWu.Domain.UnitTests/TaiWu.Domain.UnitTests.csproj -c Release --no-restore --no-build -- --no-progress
dotnet test tests/TaiWu.Application.UnitTests/TaiWu.Application.UnitTests.csproj -c Release --no-restore --no-build -- --no-progress
dotnet test tests/TaiWu.Infrastructure.UnitTests/TaiWu.Infrastructure.UnitTests.csproj -c Release --no-restore --no-build -- --no-progress
dotnet test tests/TaiWu.API.UnitTests/TaiWu.API.UnitTests.csproj -c Release --no-restore --no-build -- --no-progress
dotnet test tests/TaiWu.Architecture.Tests/TaiWu.Architecture.Tests.csproj -c Release --no-restore --no-build -- --no-progress
```

The final Release gate passed with zero warnings and zero errors. All five
listed test projects passed with the counts above.

## Remaining closure gate

All technical E10-008 criteria pass. The acceptance item still requires a
review independent of the implementation agent and an explicit product-owner
completion decision before E10-008 or Epic 10 can be marked Complete.
