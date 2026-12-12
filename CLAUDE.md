# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Purpose

Benchmark demo comparing **Clean Architecture** vs **Vertical Slice Architecture** for AI coding agents. Reproduces the experiment from Milan Jovanović ("Clean Architecture vs Vertical Slice for AI Agents"): the same small meeting-room booking domain is implemented twice, once per architecture, so the same feature requests can be handed to an agent on both and compared by cost / tokens / files touched / speed.

The `Booking` entity and CancelBooking use case are **intentionally duplicated** in both implementations — each is self-contained, like the benchmark's separate solution folders.

## Commands

```bash
dotnet build                            # build all (net10.0 targets, .NET 11 SDK)
dotnet test                             # run all tests
dotnet test --filter "FullyQualifiedName~Cancels_existing"   # single test
dotnet run --project src/CleanArch.Api      # Clean Architecture API → http://localhost:5001
dotnet run --project src/VerticalSlice.Api  # Vertical Slice API    → http://localhost:5002
```

Endpoints (both APIs seed 3 bookings at startup, one with fixed id `00000000-0000-0000-0000-000000000001`):

```bash
curl http://localhost:5001/bookings                                        # GET list
curl -X POST http://localhost:5001/bookings/00000000-0000-0000-0000-000000000001/cancel   # → 204
# again → 409 (already cancelled); unknown id → 404
```

## Toolchain note

Targets are `net10.0` (to match the benchmark) but only the .NET 11 SDK (11.0.x) is installed. The SDK compiles net10.0 fine; runnable projects (APIs + test projects) set `<RollForward>LatestMajor</RollForward>` so they execute on the installed .NET 11 runtime. Do not remove that property. New projects must use `net10.0`.

## Architecture

### Clean Architecture — `src/CleanArch.*` (4 projects, dependencies point inward)

```
CleanArch.Api            Minimal API endpoints + DI wiring + seed (references Application + Infrastructure)
CleanArch.Infrastructure BookingDbContext : DbContext, IApplicationDbContext (EF Core InMemory)
CleanArch.Application    IApplicationDbContext, MediatR Commands/Queries + Handlers (e.g. Bookings/CancelBooking*, Bookings/GetBookings*)
CleanArch.Domain         Booking entity with Cancel() business rule
```

CQRS via MediatR 12.5.0 (Apache-2.0; v13+ is commercially licensed — do not upgrade). Commands implement `IRequestHandler<TCommand, TResult>`, endpoints send via `IMediator`. One use case touches ~6 files across 4 projects. The `IApplicationDbContext` wrapper is kept deliberately — it reproduces the "context tax" the benchmark measures.

### Vertical Slice — `src/VerticalSlice.Api` (single project)

```
Features/Bookings/CancelBooking.cs   Command + Handler + Endpoint in ONE file
Features/Bookings/GetBookings.cs     Query + Response + Handler + Endpoint in ONE file
Common/Persistence/BookingDbContext.cs
Domain/Booking.cs
Program.cs
```

Same CQRS/MediatR patterns, same use case touches ~3 files with 80% of the logic in the single feature file. New features go in a new `Features/<Area>/<FeatureName>.cs` file; shared persistence lives in `Common/`, entities in `Domain/`.

## Testing

Both test projects (xUnit, `tests/`) mirror each other: cancel existing booking → true, unknown booking → false, already-cancelled → `InvalidOperationException`, plus GetBookings returns all mapped / empty list. Handlers are constructed directly against an EF Core InMemory `DbContext` (no real database, no MediatR pipeline in unit tests).

## Extending the benchmark

When adding a feature (e.g. the video's other tasks: reschedule booking, premium-member discount, room usage report, room opening hours), implement it in **both** architectures following each one's conventions — that parallelism is the point of the repo.

## Agent benchmark harness

`harness/bench.ps1` runs identical task prompts through headless Claude Code (`claude -p --output-format json`) against both architectures and reports avg cost / duration / output tokens / files changed, with a VS-vs-CA delta table.

```powershell
# Baseline must be committed (reset = git checkout/clean over each arch's folders).
powershell -ExecutionPolicy Bypass -File harness/bench.ps1 -TasksFile harness/tasks.example.txt -Runs 3 -Model opus
# -DryRun prints the plan without invoking claude; results append to harness/results/*.csv (gitignored).
```

Each run is a fresh session (like the video's no-memory setup); the default `-ExtraArgs` is `--dangerously-skip-permissions` so headless runs don't stall on permission prompts. Keep task prompts architecture-neutral — no project names or file paths.
