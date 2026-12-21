# Builder handoff — identity, K5 (172, 173)

All files are drafts under `.bot/identity/coder/v14/stage10/`. Copy each to the same path under the repo root
(`os/…`, `test/…`), build it in place, read the `.pr`, and commit the `.goal` with its `.pr`.

**The os goals must ship with their `.pr` in the same commit.** An unbuilt goal in `os/system/event/` fails every
app's event load (`GoalNotBuilt`) and breaks the whole suite.

## os goals

| file | step | expect |
|---|---|---|
| `os/system/event/PermissionDenied.goal` | `on error key 'PermissionDenied' in any action, request permission for %!error%, then retry` | `on.error` with Key `PermissionDenied`, in any action, recovery `permission.request(Error=%!error%)`, then retry |
| `os/system/permission/HandlePermissionDenied.goal` | ask the user y/a/n, throw on n, give for this run on y, give on a, else the llm reads days and gives with an expiry | unchanged from stage 10's draft |

`permission.request` now takes one parameter, `Error` (type `error`, required), committed in c4f3ef5de. It no longer
has `Path` or `Verb`. A `.pr` that writes `Path=%!error.path%` is the old shape.

## tests (test/plan/identity/module/permission/request/)

Each case has a holder A with its own `system/permission/HandlePermissionDenied.goal`, and B, a sub app A makes.
B reads A's `secret.txt`, which is outside B's folder. The test runs A, and A runs B. A has to be B's maker, because
the holder is found by walking up the makers (`app.App(path)`, `PLang/app/this.cs:204`).

| test | A's handler | expect |
|---|---|---|
| `Yes.test.goal` | `give %identity% permission to %verb% %path% for this run only, return it` (`permission.give`, Run=true) | the read is retried, content `what A holds` |
| `Always.test.goal` | `give %identity% permission to %verb% %path%, return it` (no Run, no Expires) | A runs B twice; the second B reads it |
| `No.test.goal` | `throw error key 'PermissionDenied', status 403, "%verb% %path% was refused"` | B's read fails with that error; Refused runs |

Each case also has `A/Start.goal` (`run app …/A/B, goal=Start, write to %content%`, return it), `A/B/Start.goal`
(`read file …/A/secret.txt`, return it), and `A/secret.txt`.

**Open, for the first run:**
- Always can't yet tell "no end" from "this run": A's handler gives in both cases. A run that tells them apart needs a
  second B that A's handler does not answer.
- Does a B that A made take in the os event as its own (`actor.event`, a sub app inherits at the first ask)? If Yes
  fails with B's plain refusal, that's where to look.

## start.goal

`test/plan/identity/start.goal`:
- Stage4: NoAccess → PermissionDenied in the comments.
- Stage5: replaced. The dead `HandleNoAccessKeepsWhatItWasTold` call is gone, and the comments name the C# pins and
  call the three tests.

`OutsideThrowsNoAccess` keeps its name here. A rename moves its `.pr`, which is the builder's job.
