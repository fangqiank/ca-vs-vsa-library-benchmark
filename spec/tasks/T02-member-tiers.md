# Premium members get a longer loan period

We are launching a Premium membership. Premium members keep books for 21 days
instead of 14.

## API changes

- Members have a `tier`: `Standard` or `Premium`.
- `POST /members` accepts an optional `tier`. When it is missing, the member is `Standard`.
  An unknown tier value returns `400 Validation.General`.
- `GET /members/{id}` returns `tier` (as a string, like the other enums).
- New endpoint `PUT /members/{id}/tier` with body `{ "tier": "Premium" }`:
  - Success: `204 No Content`.
  - Unknown member: `404 Members.NotFound`.
  - Unknown tier value: `400 Validation.General`.

## Loans

- When a `Premium` member borrows, `dueAt` is `borrowedAt + 21 days`.
- The period is decided when the loan is made. Changing a member's tier does
  not change the due date of loans they already have.
- `Standard` members get the standard 14-day period, exactly as today.

Existing members in the database become `Standard`.
