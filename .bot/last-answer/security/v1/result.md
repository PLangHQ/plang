# last-answer: security v1 (48b7ce2f7, read only; nothing run)

Method: read the diff against runtime2 (fd2306a4c) for the four questions the architect asked. The codeanalyzer was
measuring, so I ran nothing. NOT RUN: any probe of an inherited event on a sub app, a real-run stream write.

## 1. A secret reaching a new place through `%!data%` (before an action)  — nothing found
- `Action.Given` settles each option with `data.Settle()`; a template that holds a secret stays a secret
  (`text.Rendered` writes in `View.Out`, "one a secret is written into is a secret"), so `%!data%` in an event goal
  masks on `write out`, stops with `SecretInside` on a request/file/program (`View.Send`), and is null in a snapshot
  (`View.Snapshot`). It is not demoted to plain text.
- A maker's event on a sub app's action already read the action through `%!event.item%`. `%!data%` is the same read
  made easier, not a new reach. The maker is the sub app's authority (its event is its policy).
- Info: `Given` binds the action's handler once for the events, and `Dispatch` binds it again, so a handler's constructor
  runs twice for each action with a before event bound. Constructors must stay side-effect free (see the
  `IKindValidatable` pattern); today none found that is not.
- Info: an option whose `FinalValue` is not a `Data` goes into the dict as it is. Check it is a plang value, never a
  runtime object, or a debug dump names it by C# type. Not found to happen.

## 2. The permission handler's `%!data%` — the asking app can't change it (read)
- `identity`, `path`, `verb`, `folder` are made in the gate on `system.Context.Child`, from the place the gate judged and
  `context.App.filesystem.root.Full`. The sub app's variables are not in that context; each is a copy of a value
  (a value never changes). It is the same values the handler was given as parameters before; only a second door.

## 3. An event sees one value, the action runs with another (decision 13) — more than the docs, rate medium
- The event is given the options settled at `Given`; `Dispatch` reads them again after the events. The window is the
  whole run of the before events (a goal call, possibly slow) plus the clauses.
- Attack: a maker's inherited before event judges `%!data.Path%` (a policy: "refuse a path under /secret"); the sub app
  has a parallel goal that flips `%p%` between the judgement and the dispatch; the action runs with the path the event
  never saw. Same shape as the `permission-gate` v1 finding, but for an event used as a policy.
- It is not new: before this branch an event read `%!event.item%` live and the action read again, so the same window
  existed. What is new is that `%!data%` makes the event a natural place to write a policy, and a policy that checks a
  copy and then lets the action read again is the check/use gap.
- Not a hole in the file gate: a file verb is judged again by `path.Authorize` and acts on the place it answers.
  It is a hole in an event used as a security check, for any action (`http`, `terminal`, `setting`).
- Fix, for the architect (it adds to a locked surface only through the already-asked argument of `before.Start`): either
  hand the action the very options the event saw (what decision 13 says would take `%GUID%`/`%Now%` changes away),
  or say in the docs that **an event is not a policy for a value a variable can change: use the permission gate**,
  and keep decision 13's sentence about a variable the event's goal sets.
  Proposed rating: medium (needs a maker's event used as policy, plus a sub app's parallel goal); write it down in the
  docs now, then decide.

## 4. Stage 2: the stream write reads before it holds, and clears the signature — fine, two notes
- `settled` is a copy for a variable (`Settle(view)` answers a copy), so `settled.Signature = null` does not clear the
  variable's own signature. Where `data.Signature == null` and settled is the same object, it is a no-op.
- The old order held `_writing` while `Open` read the value (the hang found on permission-gate, decision 72): gone.
  `Encode` still runs under the lock, and an `AppException` from the read is now the answer (key kept).
- Note: a variable that held another identity's signature is now written under the writer's own signature (sign-if-missing).
  A forwarded value is attested by the forwarder, no longer carries the original signature through. By decision ("signed by
  whoever writes it out"); say it in `callbacks.md` so nobody reads a forwarded write as the first signer's.

## Others read
- `event.call.Start` now pushes a frame in every run, also with no frame before (C#-only run): fine; the frame ends
  with the call (`await using`).
- `on.error` `Recover`: `!data` is copied from the failed action's `!data`. A recovery sees what the failed action found;
  a secret in it is masked as anywhere.
- `Snapshot` reader: a goal's name as a string is read back as text, not as a goal; callers that expect a goal get a
  text. Only a name not yet looked up, so a forged snapshot cannot name a goal it could not already call.

## Verdict
Pass. No critical/high open. One medium (3), two info.

## Addendum: decision 13 run for real (48b7ce2f7 built, a local http server counting what arrives)
Setup: M binds `on.event(... http.request.on.start, When=before, Action=goal.call(Name="Check"))` whose goal sleeps 400 ms;
the sub app B takes it in; B starts a parallel goal that rewrites its own `host.txt` at 150 ms; B then runs `http.request`.
Probes: `ev.py`..`ev7.py` (scratchpad, not committed).

| What the address is made of | Event was shown | Request went to | Result |
|---|---|---|---|
| `%GUID%` in the url, no flip (control) | .../4689... | .../6f41... | differs, 1/1 |
| `%Now%` in the url | .../03:40:52.18 | .../03:40:52.69 | differs, 1/1 |
| a variable the parallel goal sets (plain, and `%!app.setting.name%`) | /safe | /safe | does NOT flip: variables and settings never cross flows (3 tries) |
| a file the option names, read late (`file.read` lands a reference) | `/host.txt` (the reference, not an address) | `/evil` (what the file held when the action read it) | **differs, 2/2** (also the form that looked early) |

So a hostile sub app alone can send the request to an address the event never saw: its own file, rewritten while a slow
event runs. The event sees the reference, not its content. A policy would have to open the file itself, and then the file
can change after that read. Not shown: an event that reads the file and judges its content then loses the race (my probe's
event read failed, so that form is not measured). Decision 15 (the action runs with exactly what the event was shown)
stays needed, and a reference an event is shown stays a reference: the docs must say an event doesn't judge what a
reference holds. Rating: medium for an event used as a policy; no effect on the file gate.

## Addendum 2 (read only): a frame's `%!data%` in a snapshot (1162a07bc, decisions 17, 18) and `remove` (468992b24)
Where a snapshot goes: a `.plang` file or a db row the developer keeps; a message channel's ask, serialised to the wire
for whoever answers (`channel/type/message/this.cs`, a browser once a web channel ships); an error's `%!error.callback%`.
It is signed (integrity), not encrypted: whoever holds the bytes reads them. Its view (`View.Snapshot`) drops what is typed
secret (null) and the app's `!` variables (`variable/list/this.Snapshot.cs:25`), but keeps each frame's own rows, which
now include `!data`.
- Before: `!data` lived in the context's memory (a `!` name), so it was never saved. Now it is a frame's parameter, so it
  is: the content of the file just read, a db result, an http body, an llm answer, in every frame of the stack.
- A developer chooses variables, not the answer of the last step; nothing there is marked secret unless the type says so.
  A multi-tenant app that `select`s another user's rows and then asks the user a question sends those rows in the ask.
  Rate: medium, latent (the wire ask needs a web channel; a file/db snapshot stays with the developer).
- Smaller than leaving `!data` out: **only the innermost frame needs its `!data`.** The stopped step runs again after
  the resume and may read the last answer. An outer frame's `!data` is overwritten when its call action returns
  (decision 4: every action's answer overwrites it), and the resume goes on "the action after each call", so it is
  never read. So write `!data` of the outer frames as null, and for a snapshot that leaves the machine (the ask, the
  error callback) say in `snapshots.md` that the innermost `!data` goes with it, or write it as null there too if the
  asking step is `output.ask` (it reads nothing of the last answer). Verify by a test: resume from an ask whose outer
  frames' `!data` was nulled, and the run ends the same.
- Not run.

`remove` (468992b24): read, nothing found. A name a frame keeps is set in that frame as not-there (a bare null in the
snapshot, read back as not set), so a goal's own parameter no longer deletes its caller's variable of that name (the
old hole was a goal destroying its caller's state). A name no frame keeps goes the same way as before (`_variables`). It
can't remove another frame's row, nor a system name (`!app`, the identity) which no frame keeps; `remove %!data%` only
ends this frame's. A real null value keeps its own record, so it isn't taken for a removed name.

## Addendum 3: the snapshot on cb2d8924c (decisions 22, 23), read, and `SavedDataTests` run (9 of 9 pass)
Is anything left in a snapshot of what a goal was handed or answered that no variable holds? Nothing found.
- `!data` is the frame's private `_answer`, never in `Parameter`; `Set`/`Holds`/`TryGet` route it; a frame's `_arguments`
  still lists the name `!data` (a name only, no value).
- `!event!data` is read from the event frame's `!data` (`call/list/this.cs` `Event`); `Properties.Set("data", ...)` is gone from
  the event, so the saved event holds `item` (a program item: step, action, goal, a variable's name), never a value.
- The other saved members of a frame: `property`, `Tags`, `Caller`, `Event`, `Error`, `Parameter`. An error writes flat
  (`error/this.cs` `Write`: id, message, key, status, time, fix, links, causes); no subclass overrides `WriteSpecific`, so
  `Params` (each option's final value), `Detail` (raw llm/http bodies) and `Data` are not written. `Variables` is set only
  under `--debug`/an assertion and isn't a snapshot member.
- Notes, not findings: (1) an error's `Message` is text a producer wrote and can quote a value (`%x% (a text) has no
  'content'`): it rides with the snapshot as before this branch. (2) A parameter a caller binds for a goal (a validator's
  `%response%`, a tool call's state, a channel's chunk) is a named variable of that frame, saved like any variable: by design.
  (3) A resumed event frame has no `!event!data` (null), as the coder wrote.
Run: `./dev.sh test SavedDataTests`, 9 total, 0 failed.

## Addendum 4: decision 15, two runs on the PlangConsole build of 48b7ce2f7 (decision 15 not built; the claim is tested as the code is today)
1. A file, opened by the check (`file.read(Path=%!data.url%)` in the event's goal, then a 400 ms sleep; the sub app rewrites
   host.txt at 150 ms; host.txt reset before each run, final content checked = /bad, so the rewrite happened):
   the check read `/good`, the request went to `/good`. 4 of 4 valid runs (the first run, then 3 of a second batch; the
   other runs of that batch printed nothing I kept). The event's `%!data.url%` and the action hold the same file, which keeps
   what it has read: as the architect read. (The form `%!data.url.content%` failed in the check, so it isn't measured.)
2. No file, no race: `Url=%addresses.random%`, list [good, bad], 20 runs: the check saw good and the request went bad 4,
   saw bad and went good 4, same 12 of 20. So a value worked out at each read is read twice and the two differ at random.
Meaning: the file case is safe as the code stands once opened; a value worked out at each read (random, %Now%, %GUID%) is not,
and decision 15 (the action runs with the value the event was shown) is what closes it.

## Closed: decision 25 (Ingi, with Addendum 4 in hand)
`random`, `%GUID%` and `%Now%` are new at each read, for the event and for the action. The medium of finding 3 is closed as
**accepted risk**: an event can't check a value that is new at each read, in an app someone else wrote (the docs say it).
A file never was the problem. Verdict stays pass.

## Addendum 5 (two-answers f2d9a7e42, asked by the architect; separate branch, recorded here for want of a folder)
1. **A folder moved over a folder (`file.move Overwrite=true`): FAIL, high — run.** The old target is renamed to `.GUID.part`
   and later removed with `System.IO.Directory.Delete(kept, recursive: true)` (and `lands`/`moved` the same). .NET's
   recursive delete lists a folder, takes each entry's kind from the listing and opens a sub folder by its name, so a sub
   folder swapped for a link to somewhere else after the listing is walked into and emptied. The entries the path "asked
   about first" are not the ones deleted. A sub app owns its folders and sees the `.GUID.part` name in a listing.
   Run (`mv.py` in the scratchpad): maker M with `private/` (300 files), sub app B with `dst/` (8 sub folders of 2,500 files)
   and `src/`; B runs one step `file.move(Source="src", Destination="dst", Overwrite=true)`. A flipper (outside, in the
   harness: it waits until the walk is inside one sub folder, then swaps the full ones for a link to `M/private`)
   emptied **M/private: 0 of 300 left, in 4 of 4 tries.** The same flipper swapping before the walk began (all 8 at once)
   deleted nothing: a link is unlinked as a link, so it is the swap *during* the walk that wins. A plang flipper would be
   slower, but the app chooses the window (more files, deeper tree). Not run: a plang flipper.
   Before the branch each entry was deleted through its judged place with its folder held; this brings back the
   permission-gate v1 finding for delete.
   Close: no recursive delete by name. Remove the kept folder with a walk that holds each folder: `openat(fd, name,
   O_DIRECTORY|O_NOFOLLOW)` for a sub folder (ENOTDIR/ELOOP: it is a link or a file, `unlinkat(fd, name, 0)` removes it as it
   is), recurse on the new fd, then `unlinkat(fd, name, AT_REMOVEDIR)`. That is the `Folder` class's own way (`O_PATH` +
   `/proc/self/fd`), extended to a tree; every `Directory.Delete(.., recursive: true)` in the file (the kept folder, the
   failure's `lands`, the other disk's `moved`) goes through it. A smaller closing: move the kept folder where the app cannot
   reach it (the runtime's own temp, not beside the target) before the delete, and still walk by fd.
   What the copy leaves readable: a file is created with its source's mode (`UnixCreateMode`), so closed from birth; a folder
   is made, closed to its source's mode plus owner rwx before anything is in it, and set to the source's mode at the end.
   The only open moment is the empty folder at `Create` before `Mode` (umask 0755 of nothing). Nothing found.
2. **`exists`/`stat` on a url follow redirects (`path/http/this.cs`): read only, nothing found.** Each hop builds a new
   `path.http` for the `Location`, asks `nextPath.Authorize(verb, context)` and runs `SendWithHops` on it, which signs
   the request for its own `_uri`; the cap is 5; a body is re-sent only to the same origin (`step.IsOrigin`). Same as `read`
   (`Bytes` shares `Send`). Notes: an answer for a refused hop is the refusal (an error), not false, so `exists` tells a
   denied hop from a missing one; a redirect from https to http is allowed if the gate says yes. Not run.
