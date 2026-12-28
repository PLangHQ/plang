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
