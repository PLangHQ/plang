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

## The codeanalyzer's read of the code (after mine was pushed)

- **Nothing in the repo breaks:** no permission, grant, consent, store or path is keyed on the User's identity; no signature, snapshot or saved row reads it (all ask the identity code). Nothing under `os/` (the builder included) reads `%Identity%`. The only setters are `Executor.cs:46` and `test/list/this.cs:187`; a sub app made by an actor already has none (`SubAppFullPassProbeTests:161-176`).
- **What changes:** three C# tests (`ALocalStartsUser_ActsForTheApp_TheSameIdentity`, the `%Identity%` half of `SetDefault_IsSeenAtOnce_…`, and of `AFreshApp_FirstSaveFails_…`), one plang test (`IdentityIsMyIdentityLocally.test.goal`), and the plan's lines (`start.md:24,52,64`, `start.goal:16,21,31,40`).
- **Outside the repo:** an app with the owner check `if %Identity% is %MyIdentity%` treats its owner at the console as not the owner.

**Together:** the code doesn't need the console User's identity today; decision 4's purpose (8: the owner check in a user's app, 26: a local schedule) does. Keeping or dropping it is Ingi's call on 4, 8 and 26.
