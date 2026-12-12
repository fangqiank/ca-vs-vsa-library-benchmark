# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Purpose

Benchmark demo comparing **Clean Architecture** vs **Vertical Slice Architecture** for AI coding agents. It mirrors the layout of Milan Jovanović's `ca-vs-vsa-agent-benchmark` repo (local copy: `E:\dotnetcore\ca-vs-vsa-agent-benchmark-main`), implements a library-lending baseline spec (`spec/requirements.md`: books / members / loans), and is driven by **the author's own harness** (`bench.cs`) — this repo only provides compatible `apps/`, `spec/`, and `acceptance/`.

Both apps implement the same spec and pass the 50-test baseline acceptance suite. Both ship the same seeded defect: `LendingPolicy.ExceedsCopies` uses `>` instead of `>=`, letting members borrow more copies than a book owns — task T03 has something to fix. This is intentional, do not "fix" it outside of a T03 run.

## Layout

```
apps/ca/      Clean Architecture: SharedKernel / Domain / Application / Infrastructure / Web.Api (RoomBookings.slnx)
apps/vsa/     Vertical Slice: single Web.Api project, one file per use case under Features/ (RoomBookings.slnx)
spec/         requirements.md (shared baseline spec) + tasks/ (the 5 agent tickets T01-T05)
acceptance/   xUnit black-box HTTP tests; Baseline/ visible, Tasks/ hidden per-task (T01..T05 traits)
```

Conventions per app are in `apps/<arch>/AGENTS.md` (CLAUDE.md there just points to it). Notable shared decisions:

- **CQRS with Wolverine** (WolverineFx 7.0.2, MIT) in BOTH apps; handlers are plain `*Handler` classes with `Handle` methods (no marker interfaces), endpoints inject `IMessageBus`. `WolverineFx.RuntimeCompilation` is referenced because Wolverine 7 no longer ships its runtime compiler, and `AlwaysUseServiceLocationFor` is set for the EF context types (AddDbContext internals are opaque to codegen).
- **Errors as exceptions** — `NotFoundAppException` / `ConflictAppException` / `BusinessRuleAppException` / `ValidationAppException` mapped to RFC 9457 ProblemDetails (title = error code, e.g. `Loans.NoCopiesAvailable`).
- **EF Core InMemory** (11.0.*), no migrations, no Docker; time always from the DI `TimeProvider` (the acceptance fixture replaces it with a settable `TestClock`).
- net11.0 targets, built with the installed .NET 11 SDK.

## Commands

```bash
dotnet build apps/ca/RoomBookings.slnx        # must stay warning-free (harness enforces it)
dotnet test apps/ca/RoomBookings.slnx         # visible baseline suite per app (same for apps/vsa)

# Grade a task against an app without an agent (free):
dotnet run E:\dotnetcore\ca-vs-vsa-agent-benchmark-main\harness\bench.cs -- grade --workspace <dir> --task T01

# Full benchmark (author's harness, run from the author repo or with --root):
dotnet run E:\dotnetcore\ca-vs-vsa-agent-benchmark-main\harness\bench.cs -- run --task all --runs 3 --model haiku --root E:\dotnetcore\CleanArchVsVerticalArch
# dry run (no agent, free):   ... run --task T03 --dry-run --root <this repo>
```

Grading = build exit 0 + `--filter "Category=Baseline|Category=<TASK>"` TRX: correct only when baseline tests AND that task's hidden tests all pass. Results land in `results/` (gitignored; only comparison/screening reports are tracked).

## Task workflow (benchmark tickets)

Each task ticket in `spec/tasks/Txx-*.md` is handed verbatim to a fresh agent session working in one app. When implementing a task manually, follow the ticket exactly (endpoint shapes, status codes, ProblemDetails titles) — the hidden tests in `acceptance/Tasks/` are the oracle.
