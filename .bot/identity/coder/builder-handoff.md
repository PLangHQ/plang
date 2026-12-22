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

Each `*.test.goal` only runs A (`run app …/A, goal=Start`). A's `Start.goal` holds the checks.

| case | A's handler | A's Start |
|---|---|---|
| `yes` | if `/workspace/answered.txt` exists → `AskedAgain` (throws `PermissionDenied` "…was asked again"); writes the mark; `give %identity% permission to %verb% %path% for this run only, return it` (`permission.give`, Run=true) | deletes the mark; runs B → `what A holds`; runs B again (a new app) → refused, "was asked again" |
| `always` | the same mark and second-ask refusal; `give %identity% permission to %verb% %path%, return it` (no Run, no Expires) | deletes the mark; runs B → `what A holds`; runs B again → `what A holds`, asking nobody (a second ask would throw) |
| `no` | `throw error key 'PermissionDenied', status 403, "%verb% %path% was refused"` | runs B → refused, key `PermissionDenied`, "was refused" |

Every case also has `A/B/Start.goal` (`read file …/A/secret.txt`, return it) and `A/secret.txt`.

- **The mark** is `A/workspace/answered.txt`. `test/**/workspace/` is gitignored, and it lies in A's own folder,
  outside the stores' folder (`.data/` is refused to file verbs), so A's System writes it with no permission. A's Start
  deletes it first, so every run starts clean.
- **"A new app" is B run again, not a separate B2 folder:** a different folder is a different app with its own
  identity, and a permission given to B would never cover it.

**Open, for the first run:**
- Does `delete file` of a missing mark fail? On a first run the file isn't there. If it does fail, the step needs `on error ignore` or an `if exists`.
- Does a B that A made take in the os event as its own (`actor.event`, a sub app inherits at the first ask)? If Yes
  fails with B's plain refusal, that's where to look.

## start.goal

`test/plan/identity/start.goal`:
- Stage4: NoAccess → PermissionDenied in the comments.
- Stage5: replaced. The dead `HandleNoAccessKeepsWhatItWasTold` call is gone, and the comments name the C# pins and
  call the three tests.

**Rename:** `test/plan/identity/app/type/path/OutsideThrowsNoAccess.test.goal` → `OutsidePermissionDenied.test.goal`,
rebuilt so the `.pr` moves with it. The draft `start.goal`'s Stage4 call still names the old goal, so change it to
`/plan/identity/app/type/path/OutsidePermissionDenied` in the same commit.
