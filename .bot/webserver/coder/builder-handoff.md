# For the builder: stage 2, run 2, the rest

No action and no option is new. What changed is what they do.

| What | Now |
|---|---|
| `redirect to "/login"` | sends the 302 and ends the request's goal: no step after it runs, and before a request the page's goal never starts |
| `%error.id%`, `%!error.id%` | can be read: the number the visitor was given |
| `%page% contains "…"`, `equals "…"` on a received html page | asks its text, whatever the case |

**To build**

- `test/plan/webserver/module/response/redirect/FromAGuard.test.goal`, new.
- `test/plan/webserver/start.goal` has one more step (its index is not built today: there is no `.pr` of it).
- `OnlyANumber` and `AsWhatItIs` as they stand. The C# tests of the same two things are green.

**The redirect's teaching** (`os/system/modules/response/redirect.*.md`) says nothing of what comes after it, so nothing in it is untrue. I didn't touch it.
