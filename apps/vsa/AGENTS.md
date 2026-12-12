# Room Bookings (Vertical Slice): notes for coding agents

A meeting-room booking API: rooms, members, bookings. .NET 11, EF Core InMemory, MediatR CQRS, one project.

## Layout

- **`Features/`** — everything for one use case lives in one file under `Features/{Area}/{UseCase}.cs`: the command/query record, its MediatR handler, its response mapper, and the endpoint mapping extension. Small shared helpers (e.g. `RoomValidations`, response records used by several use cases) live next to their closest use case.
- **`Domain/`** — entities, `{Entity}Errors` code catalogs, `BookingPolicy` (slot rules, overlap, pricing) and the `SharedKernel` exception hierarchy.
- **`Common/Persistence/`** — `BookingDbContext` (EF Core InMemory), injected directly into handlers.
- **`Program.cs`** — DI wiring; `ExceptionMapping.cs` maps exceptions to ProblemDetails.

## Conventions

- **CQRS with MediatR** — commands/queries implement `IRequest<T>`; handlers are public sealed classes with primary constructors, auto-registered by `AddMediatR`. Endpoints inject `IMediator` and call `Send`.
- **Errors, not result types** — handlers throw `NotFoundAppException("{Feature}.NotFound")`, `ConflictAppException(code)`, `BusinessRuleAppException(code)`, or `ValidationAppException(errors)`. `AppExceptionHandler` maps them to RFC 9457 ProblemDetails where `title` is the error code; validation failures return 400 `Validation.General` with an `errors` array. Unexpected exceptions become 500 `Server failure`.
- **Data** — handlers inject `BookingDbContext` directly. Entities have private setters and constructor-bound state.
- **Time** — always use the injected `TimeProvider`; never `DateTime.UtcNow`.
- **JSON** — enums serialize as strings; create endpoints return `200 OK` with the new id; commands with no result return `204`.

## Build and test

- `dotnet build RoomBookings.slnx` — must stay warning-free.
- `dotnet test RoomBookings.slnx` — runs the visible baseline acceptance suite (HTTP black-box tests, in-process, no Docker needed).
