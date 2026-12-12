# Let members renew a loan

Members keep returning books and immediately borrowing them again just to get
more time. Add a way to renew an existing loan instead.

## API

`POST /loans/{id}/renew` with no body

- Success: `204 No Content`. The loan keeps its id, book, member and fee.
  `dueAt` moves 14 days later **from its current value** (not from today), so
  renewing immediately after borrowing gives 28 days total.
- Unknown loan: `404 Loans.NotFound`.
- Returned loan: `409 Loans.AlreadyReturned`.

## Rules

- Renewals are unlimited; a loan can be renewed any number of times, each time
  extending `dueAt` by 14 days from its current value.
- `returnedAt` and `fine` are not affected by renewing.
- The standard loan period is 14 days and does not depend on when the renewal happens.
