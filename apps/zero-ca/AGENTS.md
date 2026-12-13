# Library Lending (Clean Architecture, zero-library + Result): notes for coding agents

A library lending API: books, members, loans (borrowing, renewals, late fines). .NET 11, EF Core InMemory, hand-rolled CQRS with a Result pattern — **no mediator library, no marker interfaces**.

## Architecture (dependencies point inward)

- **SharedKernel** — a minimal `Result` / `Result<T>` / `Error` (`ErrorType` Validation|NotFound|Conflict|Rule). No dependencies.
- **Domain** — entities (`Book`, `Member`, `Loan`), `{Entity}Errors` code catalogs, `LendingPolicy` (borrow limit, copy availability, loan periods, fines). References SharedKernel only.
- **Application** — use cases grouped by feature: `{Feature}/` holds the command/query record, its handler class and its response mapper in one file per use case. Handlers return `Result` / `Result<T>`; `Error` values are constructed from the `{Entity}Errors` catalogs. `Abstractions/IApplicationDbContext` abstracts persistence.
- **Infrastructure** — `LibraryDbContext` (EF Core InMemory) implementing `IApplicationDbContext`.
- **Web.Api** — minimal-API endpoints in `Endpoints/{Feature}Endpoints.cs` injecting **concrete handler classes** (registered explicitly in `Program.cs` — no scanning). `ResultMapping.cs` converts a failed `Error` to RFC 9457 ProblemDetails and keeps a 500 "Server failure" handler for unexpected exceptions.

## Conventions

- **CQRS with Result, zero libraries** — commands/queries are plain records; handlers are public sealed classes with primary constructors exposing `Handle(message, ...)`. Success returns the value (implicit conversion to `Result<T>`); failure returns an `Error` (implicit conversion too). Never throw for expected domain errors.
- **Error mapping at the edge** — endpoints check `result.IsSuccess` and call `result.Error.ToProblem()` on failure: 404 `{Feature}.NotFound`, 409 conflicts, 400 business rules, 400 `Validation.General` with an `errors` array for validation failures.
- **Field validation** — hand-rolled checks collected into a `(field, message)` list; validators return `Error?` (null = valid).
- **Data** — handlers inject `IApplicationDbContext`. Entities have private setters and constructor-bound state.
- **Time** — always use the injected `TimeProvider`; never `DateTime.UtcNow`.
- **JSON** — enums serialize as strings; create endpoints return `200 OK` with the new id; commands with no result return `204`.

## Build and test

- `dotnet build RoomBookings.slnx` — must stay warning-free.
- `dotnet test RoomBookings.slnx` — runs the visible baseline acceptance suite (HTTP black-box tests, in-process, no Docker needed).
