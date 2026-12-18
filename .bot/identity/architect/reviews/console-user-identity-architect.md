# If a console User has no identity — the architect's read of the decisions and the plan

Ingi asked to investigate before deciding "the console start sets no identity on the User". My part: the decision log and the plan. The codeanalyzer takes the code, the goals and the docs.

## The decisions that rest on a console User having the app's identity

- **4** (Ingi): "þegar við keyrum console/windowapp/scheduled þá fær user sama identity og system, þegar það er external þá kemur identity frá þeim aðila annars er það tómt". Console, window app and scheduled: the User gets the System's identity; external: the caller's, else empty.
- **5:** `%Identity%` and `%MyIdentity%` are the identity itself, so `if %Identity% is %MyIdentity%` works.
- **8:** the app never fills its own identity in for a caller, so `if %Identity% is %MyIdentity%` is true only in a local run. This is the purpose: a goal tells the owner at the console from an outside caller by that check.
- **26:** a scheduled run gets the identity of whoever set up the schedule: a local schedule the app's.
- **41:** the local start sets `user.Identity = system.Identity`; a request sets the signer or nothing.
- **46:** a User's role answers none, never the app's; the start sets it.
- **81:** a local run's `%Identity%` sees `set default` at once.

## The plan's tests that pin it (start.goal)

- line 16: in a local run, `if %Identity% is %MyIdentity%` is true.
- line 21: a User nobody set an identity on has an empty `%Identity%`, never the app's (46, a request's).
- line 31: after `set default identity`, a local run's `%Identity%` is the new one at once.
- line 42: a failed first save: the next ask makes one identity, the same for `%MyIdentity%` and a local run's `%Identity%`.

## What a none would do

Signing is always the System's (Ingi is right: `%Identity%` plays no part in signing). But `%Identity%` is not for signing: it is "who is asking", which a goal reads to decide what the caller may do. With none at the console, `if %Identity% is %MyIdentity%` is false for the owner at the console, the same as for an unsigned stranger, so an owner-only goal (8's purpose) refuses its owner locally, and a local schedule (26) runs as nobody. It reverses 4, 8 and 26, not only 41.

So the console sets it, as 4 says. What is left is how, with no `Self`: the console start sets the User's identity to the System's (Ingi's "when console starts, set user identity same as system").
