# Library Lending: functional requirements (baseline)

Both reference apps implement this spec exactly. The shared acceptance suite in
`acceptance/Baseline` is the executable version of it: an app is correct when
every `Baseline` test passes against it.

The domain is a library that lends books to members.

## 1. API conventions

| Topic | Rule |
| --- | --- |
| Transport | JSON over HTTP, camelCase property names. |
| Enums | Serialized as strings (`"Active"`, `"Returned"`). |
| Timestamps | ISO 8601 UTC with a `Z` suffix (`2030-01-15T09:00:00Z`). Clients always send UTC. |
| Dates | `yyyy-MM-dd` (`DateOnly`). |
| Money | JSON number, 2 decimal places. |
| Create | `POST` that creates a resource returns `200 OK` with the new id as a JSON string. |
| Commands with no result | Return `204 No Content`. |
| Errors | RFC 9457 `ProblemDetails`. `title` is the error code, `detail` is a readable message. |
| Validation errors | `400`, `title` = `Validation.General`, plus an `errors` array. |
| Business rule errors | `400` with a specific code (for example `Loans.BookInactive`). |
| Missing resources | `404` with `{Feature}.NotFound`. |
| State conflicts | `409` with a specific code (for example `Loans.NoCopiesAvailable`). |
| Unexpected exceptions | `500`, `title` = `Server failure`. |
| Clock | "Now" always comes from the `System.TimeProvider` registered in DI. Never `DateTime.UtcNow`. |

Error codes follow `{FeaturePlural}.{Reason}`. When a request breaks more than
one rule, validation errors win; beyond that, the order is not specified and
tests only ever break one rule at a time.

## 2. Books

A book has `id`, `title`, `author`, `copies`, `dailyLateFee`, `isActive`.

| # | Use case | Endpoint | Success |
| --- | --- | --- | --- |
| B1 | Add book | `POST /books` `{ title, author, copies, dailyLateFee }` | `200` id. New books are active. |
| B2 | Get book | `GET /books/{id}` | `200` book. |
| B3 | List books | `GET /books?minCopies={int?}` | `200` array of **active** books ordered by title. `minCopies` keeps books with `copies >= minCopies`. |
| B4 | Update book | `PUT /books/{id}` `{ title, author, copies, dailyLateFee }` | `204`. Existing loans keep their daily late fee. |
| B5 | Deactivate book | `POST /books/{id}/deactivate` | `204`. `isActive` becomes `false`. |

Rules:

- `title`: required, at most 200 characters. Unique across all books, case-insensitive.
- `author`: required, at most 100 characters.
- `copies`: 1 to 100 inclusive.
- `dailyLateFee`: greater than 0 and at most 10.

Errors:

| Code | Status | When |
| --- | --- | --- |
| `Validation.General` | 400 | B1/B4 field rules fail. |
| `Books.NotFound` | 404 | B2/B4/B5 with an unknown id. |
| `Books.TitleNotUnique` | 409 | B1/B4 title already used by another book (case-insensitive). Renaming a book to its own title is allowed. |
| `Books.AlreadyInactive` | 409 | B5 on an inactive book. |
| `Books.HasActiveLoans` | 409 | B5 while the book has an `Active` loan. |

## 3. Members

A member has `id`, `email`, `name`.

| # | Use case | Endpoint | Success |
| --- | --- | --- | --- |
| M1 | Register member | `POST /members` `{ email, name }` | `200` id. |
| M2 | Get member | `GET /members/{id}` | `200` member. |

Rules:

- `email`: required, valid email address, at most 200 characters. Stored trimmed
  and lower-cased, and returned that way. Unique, case-insensitive.
- `name`: required, at most 100 characters.

Errors:

| Code | Status | When |
| --- | --- | --- |
| `Validation.General` | 400 | M1 field rules fail. |
| `Members.NotFound` | 404 | M2 with an unknown id. |
| `Members.EmailNotUnique` | 409 | M1 email already registered. |

## 4. Loans

A loan has `id`, `bookId`, `memberId`, `borrowedAt`, `dueAt`, `returnedAt` (nullable),
`status` (`Active` or `Returned`), `fine`.

The standard loan period is **14 days**: `dueAt = borrowedAt + 14 days`.

| # | Use case | Endpoint | Success |
| --- | --- | --- | --- |
| L1 | Borrow | `POST /loans` `{ bookId, memberId }` | `200` id. Status `Active`, `borrowedAt` = now, `dueAt` = now + 14 days. |
| L2 | Get loan | `GET /loans/{id}` | `200` loan. |
| L3 | Return | `POST /loans/{id}/return` | `204`. Status `Returned`, `returnedAt` = now, `fine` computed. |
| L4 | Member loans | `GET /members/{id}/loans` | `200` array of the member's loans (any status) ordered by `borrowedAt`. |

Validation rules for L1 (all return `400 Validation.General`):

- `bookId`, `memberId` are required (non-empty GUIDs).

Business rules for L1:

| Code | Status | When |
| --- | --- | --- |
| `Books.NotFound` | 404 | Unknown book. |
| `Members.NotFound` | 404 | Unknown member. |
| `Loans.BookInactive` | 400 | The book is inactive. |
| `Loans.BorrowLimitExceeded` | 409 | The member already has 5 active loans. |
| `Loans.NoCopiesAvailable` | 409 | Every copy of the book is already on loan. A book with `copies` books `copies` simultaneous active loans, no more. |

A returned loan frees its copy: only `Active` loans occupy copies.

Errors for L2-L4:

| Code | Status | When |
| --- | --- | --- |
| `Loans.NotFound` | 404 | L2/L3 with an unknown id. |
| `Loans.AlreadyReturned` | 409 | L3 on a returned loan. |
| `Members.NotFound` | 404 | L4 with an unknown member. |

Fines: when a loan is returned after `dueAt`, `fine = dailyLateFee * daysLate`,
rounded to 2 decimal places, where `daysLate` is the number of whole or partial
days between `dueAt` and `returnedAt`, rounded **up**. On-time returns have
`fine = 0`. The fee in effect is the book's `dailyLateFee` **captured when the
loan was made**; later fee changes do not affect existing loans.

## 5. Known seeded defect

Both baselines ship with the **same** bug on purpose, so task `T03` has
something to find: the copy-availability check treats "every copy is on loan"
as available, which allows lending more copies than the library owns. The rule
in section 4 is the correct behavior. No `Baseline` test covers it; `T03` tests do.

## 6. Test contract (architecture-neutral)

The acceptance suite treats each app as a black box over HTTP, hosted in-process
with `WebApplicationFactory<Web.Api.Program>`. To stay testable, both apps must:

1. Expose `Web.Api.Program` (project `src/Web.Api/Web.Api.csproj`).
2. Resolve time only from the DI-registered `TimeProvider`.
