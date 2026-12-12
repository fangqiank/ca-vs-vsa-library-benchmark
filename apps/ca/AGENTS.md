# Library Lending (Clean Architecture): notes for coding agents

A library lending API: books, members, loans (borrowing, renewals, late fines). .NET 11, EF Core InMemory, Wolverine CQRS.

## Architecture (dependencies point inward)

- **SharedKernel** — `AppException` hierarchy (`NotFoundAppException`, `ConflictAppException`, `BusinessRuleAppException`, `ValidationAppException`). No dependencies.
- **Domain** — entities (`Book`, `Member`, `Loan`), `{Entity}Errors` code catalogs, `LendingPolicy` (borrow limit, copy availability, loan periods, fines). References SharedKernel only.
- **Application** — Wolverine use cases grouped by feature: `{Feature}/` holds the command/query, its handler and its response mapper in one file per use case. `Abstractions/IApplicationDbContext` abstracts persistence.
- **Infrastructure** — `LibraryDbContext` (EF Core InMemory) implementing `IApplicationDbContext`.
- **Web.Api** — minimal-API endpoints in `Endpoints/{Feature}Endpoints.cs`, `AppExceptionHandler` mapping exceptions to ProblemDetails, Program wiring.

## Conventions

- **CQRS with Wolverine** — commands/queries are plain records (no marker interface); handlers are public sealed classes named `*{Feature}Handler` with primary constructors exposing a `Handle(message, ...)` method, discovered by `AddWolverine`. Endpoints inject `IMessageBus` and call `InvokeAsync<T>`.
- **Errors, not result types** — handlers throw `NotFoundAppException("{Feature}.NotFound")`, `ConflictAppException(code)`, `BusinessRuleAppException(code)`, or `ValidationAppException(errors)`. `AppExceptionHandler` maps them to RFC 9457 ProblemDetails where `title` is the error code; validation failures return 400 `Validation.General` with an `errors` array. Unexpected exceptions become 500 `Server failure`.
- **Field validation** — hand-rolled checks collected into a `(field, message)` list; a single `ValidationAppException` at the end.
- **Data** — handlers inject `IApplicationDbContext` (resolve `LibraryDbContext` from DI). Entities have private setters and constructor-bound state.
- **Time** — always use the injected `TimeProvider`; never `DateTime.UtcNow`.
- **JSON** — enums serialize as strings; create endpoints return `200 OK` with the new id; commands with no result return `204`.

## Build and test

- `dotnet build RoomBookings.slnx` — must stay warning-free.
- `dotnet test RoomBookings.slnx` — runs the visible baseline acceptance suite (HTTP black-box tests, in-process, no Docker needed).
