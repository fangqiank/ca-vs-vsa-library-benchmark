# Library Lending (Vertical Slice, zero-library): notes for coding agents

A library lending API: books, members, loans (borrowing, renewals, late fines). .NET 11, EF Core InMemory, hand-rolled CQRS — **no mediator library, no marker interfaces, errors as exceptions**. One project.

## Layout

- **`Features/`** — everything for one use case lives in one file under `Features/{Area}/{UseCase}.cs`: the command/query record, its handler class, its response mapper, and the endpoint mapping extension. Endpoints inject the **concrete handler class** (handlers are registered explicitly in `Program.cs` — no scanning). Small shared helpers (e.g. `BookValidations`, response records used by several use cases) live next to their closest use case.
- **`Domain/`** — entities, `{Entity}Errors` code catalogs, `LendingPolicy` (borrow limit, copy availability, loan periods, fines) and the `SharedKernel` exception hierarchy.
- **`Common/Persistence/`** — `LibraryDbContext` (EF Core InMemory), injected directly into handlers.
- **`Program.cs`** — DI wiring; `ExceptionMapping.cs` maps exceptions to ProblemDetails.

## Conventions

- **CQRS, zero libraries** — commands/queries are plain records; handlers are public sealed classes with primary constructors exposing `Handle(message, ...)`. Endpoints inject the handler directly and await it — no bus, no dispatch indirection.
- **Errors, not result types** — handlers throw `NotFoundAppException("{Feature}.NotFound")`, `ConflictAppException(code)`, `BusinessRuleAppException(code)`, or `ValidationAppException(errors)`. `AppExceptionHandler` maps them to RFC 9457 ProblemDetails where `title` is the error code; validation failures return 400 `Validation.General` with an `errors` array. Unexpected exceptions become 500 `Server failure`.
- **Data** — handlers inject `LibraryDbContext` directly. Entities have private setters and constructor-bound state.
- **Time** — always use the injected `TimeProvider`; never `DateTime.UtcNow`.
- **JSON** — enums serialize as strings; create endpoints return `200 OK` with the new id; commands with no result return `204`.

## Build and test

- `dotnet build RoomBookings.slnx` — must stay warning-free.
- `dotnet test RoomBookings.slnx` — runs the visible baseline acceptance suite (HTTP black-box tests, in-process, no Docker needed).
