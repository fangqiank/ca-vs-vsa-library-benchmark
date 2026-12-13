# Does Vertical Slice Architecture Cost AI Agents Less? — A Replication and Stress-Test

**Repo:** `ca-vs-vsa-library-benchmark` · **Domain:** library lending (Book / Member / Loan) · **Harness:** Milan Jovanović's original `bench.cs`, unmodified · **Model:** `haiku` via a GLM router (glm-5.3) · **Dates:** 2026-12-12 → 2026-12-13

## TL;DR

1. **The direction replicates.** Our five-round MediatR-era run put Vertical Slice (VSA) ahead of Clean Architecture (CA) on every metric the author reported: cost **-11.9%** vs the author's -10%, output tokens **-8.3%** vs -7%, time -12.6% vs -6%, files read -17.6% vs -44%. Correctness was 50/50 sessions on both architectures.
2. **The attribution does not survive contact with a control.** A "lean CA" variant that removes exactly one wrapper (`IApplicationDbContext`) is **22% cheaper than the original CA and 10% cheaper than VSA**, at equal correctness. The gap the author measures is largely *implementation ceremony*, not the architectural paradigm.
3. **Single-round conclusions are worthless.** Session-level cost σ ≈ 51% of the mean. The same task measured three times gave VSA -24%, then CA +6%, then VSA -12%. Task-level claims require ≥5 paired rounds; only aggregates are stable at that sample size.
4. **The grader precedes the conclusion.** Three of our five hidden tests had false negatives (a JsonElement that never equals a C# primitive, a test violating two spec rules at once, a deserialization target that throws on the response's Guid `id`). All three were graded as *agent failures* before being root-caused as *test bugs*. A benchmark first tests its test author.
5. **A Wolverine 7 (MIT) migration is agent-viable.** After a symmetric MediatR→Wolverine refactor, 12/12 valid sessions passed both baselines and their task tests. Aggregate VSA margin narrowed to **-3.4%** (single round, within noise) — consistent with the ceremony hypothesis: Wolverine removes the marker-interface ceremony on both sides, and CA had more of it to lose. Unconfirmed pending a five-round Wolverine run.

## Setup

Two symmetric apps implement one spec (`spec/requirements.md`): 11 use cases over EF Core InMemory, errors as RFC 9457 ProblemDetails, time via DI `TimeProvider` (frozen by tests). CA: 5 projects, MediatR/Wolverine handlers, an `IApplicationDbContext` abstraction. VSA: one project, one file per use case. Five task tickets (T01 renew endpoint, T02 member tiers, T03 fix a seeded boundary bug, T04 cross-slice circulation report, T05 per-book loan periods) are handed verbatim to fresh headless agent sessions in disposable git workspaces. Grading = zero-warning build + 50 baseline tests + hidden per-task tests, all passing.

## Datasets

| Run | Date | Framework | Rounds | Sessions | Valid | Correct | Aggregate VSA delta (cost) |
|---|---|---|---|---|---|---|---|
| `20261212-092723` | 12-12 | MediatR | 1 | 10 | 10* | 6/10* | — (grader bugs; superseded) |
| `20261212-131234` | 12-12 | MediatR | 1 | 10 | 10 | 10/10** | **-14%** |
| `20261212-165902` | 12-12 | lean CA (control) | 1 | 5 | 5 | 5/5** | lean CA **-22%** vs CA |
| `20261212-175121` | 12-12/13 | MediatR | 5 | 50 | 50† | 50/50 | **-11.9%** |
| `20261213-072555` + reruns | 12-13 | Wolverine 7 | 1 | 14 | 12 | 12/12 | **-3.4%** |

\* three gradings later re-verified correct after test fixes. \*\* T05 initially graded 6/10 on both sides; all three architectures' patches re-verified 60/60 against the corrected suite. † five sessions lost to router failures, replaced by reruns.

## Findings in detail

### 1. The author's direction replicates; the magnitudes match on the metrics that matter

Five paired rounds, alternating architecture order per round: cost -11.9% (author: -10%), output tokens -8.3% (author: -7%). Time -12.6% and files-read -17.6% agree in direction but not magnitude. "Modified source files" is unmeasurable in our environment (agents commit `bin/obj` artifacts). Per-task, VSA's edge decays with task shape: pure-slice T01 -26% → T02 -16% → single-fix T03 -6% → cross-slice report T04 ≈ 0 → multi-rule T05 -12%.

### 2. The lean-CA control redistributes the blame

The author interprets the -10% as a property of vertical slicing. Our control (identical to CA except handlers inject `LibraryDbContext` directly) shows the entire gap — and more — is recoverable by deleting one interface. Layering per se is not what agents pay for; *indirection ceremony* is. Any architecture comparison that does not first minimize both implementations measures implementation quality, not architecture.

### 3. Noise: sources and discipline

Measured causes: LLM sampling variance (session σ ≈ 51% of mean; CA T02 ranged $1.48–$2.29 across identical rounds); an "early-stop" failure mode where a cheaper session is an *unfinished* session; GLM-router failures (model-alias errors and 5-hour usage-cap 429s) invalidating >10% of sessions across runs; time-of-day drift (~25% cost shift across a quota reset). Discipline we adopted: correctness gates cost comparisons; `cost==0 || isError` sessions are voided and re-run; the harness alternates architecture order per round; differences < 2σ are reported as noise, not conclusions.

### 4. The grader precedes the conclusion

All three false negatives initially blamed the agents. Detection method that worked: re-apply each agent's patch to a fresh copy of the app and grade against the corrected suite (60/60 for all three architectures on T05). A System One screening model (TypeSafe Jev) could *not* detect this defect class (broken 0.78–0.81 vs fixed 0.74–0.78 — no discrimination), though it did label all five task shapes in agreement with manual analysis. Real execution remains the only grading oracle.

### 5. Framework migration (MediatR → Wolverine 7)

Symmetric refactor (marker interfaces removed, convention-based `Handle` methods, `IMessageBus.InvokeAsync<T>` at endpoints). Required three Wolverine-7-specific accommodations: `WolverineFx.RuntimeCompilation` (fresh agent workspaces cannot run committed codegen), `AlwaysUseServiceLocationFor` for EF context types (AddDbContext internals are opaque to codegen), and explicit `ApplicationAssembly` for the CA handler assembly. Result: 12/12 valid sessions correct, both baselines 50/50. Aggregate VSA margin narrowed from -11.9% to -3.4%; per-task direction flipped on 3 of 5 tasks. Single round: hypothesis (Wolverine removes marker-interface ceremony that CA paid more for, shrinking the gap) is consistent but unconfirmed.

## Threats to validity

- Single codebase, small (few kLOC); the author's own caveat about scale applies.
- GLM-routed `haiku`: dollar amounts are internally comparable only; cost basis unverified.
- Task set is vertical-addition heavy; no cross-cutting task (auth/logging/ORM swap) where VSA's scattered slices might penalize it.
- One model, one agent harness. Agent familiarity priors (MediatR ≫ Wolverine in training data) confound framework comparisons.
- Jev screening and all conclusions above assume the corrected hidden tests; the correction history is in git.

## Reproduce

```bash
dotnet build apps/ca/RoomBookings.slnx && dotnet build apps/vsa/RoomBookings.slnx   # both must be warning-free
dotnet test acceptance/AcceptanceTests.csproj -p:AppProject=<app>/src/Web.Api/Web.Api.csproj --filter "Category=Baseline"
dotnet run <author-repo>/harness/bench.cs -- run --task all --runs 5 --model haiku --root <this repo>
```

Reports per run live in `results/<runId>/comparison.md`; this document synthesizes `20261212-131234`, `20261212-165902`, `20261212-175121`, `20261213-072555`.
