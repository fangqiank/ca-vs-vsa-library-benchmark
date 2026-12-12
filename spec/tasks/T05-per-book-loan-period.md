# Books can have their own loan period

Some books are reference material that must come back quickly; others are slow
reads. Each book needs its own loan period instead of the global 14 days.

## API changes

- Books get `loanPeriodDays`.
- `POST /books` and `PUT /books/{id}` accept an optional `loanPeriodDays`.
  When it is missing on create, the book uses `14`.
  When it is missing on update, the book keeps its current period.
- `GET /books/{id}` and `GET /books` return `loanPeriodDays`.
- Validation (`400`, title `Validation.General`): whole number between 1 and 90.

## Behavior changes

- Borrowing uses **that book's** loan period: `dueAt = borrowedAt + loanPeriodDays`.
  The book's period replaces the global 14-day rule. The loan period is captured
  when the loan is made; later changes to the book do not affect existing loans.
- Renewals (`POST /loans/{id}/renew`) extend `dueAt` by the **book's** loan period
  days from its current value.

Existing books in the database get `14`.
