# Bug: we lent more copies than we own

Support ticket from the front desk:

> Our copy of "Clean Code" has 2 copies in the system, but we currently have
> 3 active loans for it. A member borrowed the last copy yesterday and the
> system happily lent it out again today. The shelf is empty — there is no
> third copy.

Each copy can only be on one active loan. A book with `copies` copies can have
at most `copies` simultaneous `Active` loans; further borrows must be rejected
with `409 Loans.NoCopiesAvailable`. Loans that have been returned free their
copy and must not block anything, and other books are unaffected.

Fix the bug.
