# Book circulation report

Operations wants to know how much each book circulates and how much it earns
in late fees.

## API

`GET /books/{id}/circulation?from=yyyy-MM-dd&to=yyyy-MM-dd`

Response `200`:

```json
{
  "bookId": "…",
  "from": "2030-03-01",
  "to": "2030-03-07",
  "loanCount": 4,
  "activeLoans": 1,
  "totalFines": 6.00
}
```

## Rules

- A loan belongs to the report when the UTC date of its `borrowedAt` is between
  `from` and `to`, both inclusive.
- `loanCount`: number of those loans (any status).
- `activeLoans`: number of those loans that are still `Active`.
- `totalFines`: sum of the `fine` of those loans.
- `from` after `to`: `400` with title `Validation.General`.
- A range longer than 92 days (`to - from + 1 > 92`): `400` with title `Validation.General`.
- Unknown book: `404 Books.NotFound`.
