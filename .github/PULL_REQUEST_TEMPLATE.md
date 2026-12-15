## What this PR does

<!-- One or two sentences. If a reviewer cannot tell what changed from this,
     the description is not finished. -->

## Why

<!-- The problem, the ticket, the bug report. Link the work item:
     Azure Boards: AB#1234
     GitHub issue: Closes #123 -->

## How I tested it

<!-- The exact thing you ran or clicked. "It builds" is not a test.
     Example: ran the API locally, POSTed a booking for room 3 on 2026-12-20,
     got 201 and the row appeared in the list endpoint. -->

## Risk and rollback

<!-- What breaks if this is wrong, and how we undo it.
     Example: touches the booking overlap check; revert this commit and
     redeploy, no schema change. -->

## Checklist

- [ ] The PR does one thing. Unrelated clean-ups are in a separate PR.
- [ ] I read my own diff, line by line, before asking for review.
- [ ] New or changed behaviour has a test, or I said above why it does not.
- [ ] The build passes locally with warnings as errors.
- [ ] No secrets, connection strings, tokens or customer data in the diff.
- [ ] Public API changes are noted above.
- [ ] Work item is linked.

## Notes for the reviewer

<!-- Optional. Where to look first, what you are unsure about, what you would
     like an opinion on. This is where you say "I am not happy with the
     method name" so it does not become a comment on line 240. -->

---

<!--
Comment convention used in this repository. Prefix every review comment:

  Blocking:   must be fixed before merge (bug, security, data loss)
  Suggestion: I think this is better; the author decides
  Nit:        taste or formatting; never blocks, never argue about it
  Question:   I do not understand this yet; answer, then resolve

No prefix means "blocking". If you are not sure, use Question.
-->
