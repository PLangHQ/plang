# Stage 5 left for stage 10

## Why the goals aren't shipped

The handler's answer comes back renamed. A composed `goal.call` returns the handler's `return %!data%` as a Data named `Data`; `give` signed it under its own name. The Store view hashes the name (`View.cs:197`, `kind/plang/writer.cs:43-47`), so the held `y` fails `verify` (`DataHashMismatch`) and never counts.

The architect ruled the name stays in Store's hash: in the store a row's name is its key (121), so leaving it out would let a signed row move to another key. A value in flight is hashed in Out, which writes no name. So the fix is 131's flip to Out, and that needs stage 10's reader (116).

## Stage 10 takes

- `give` and `check` sign and verify in Out, through the composed `sign`/`verify`.
  - `give`'s door to the signer goes (`give.cs:53`, `Signing.Sign(new sign { View = Store })`).
  - Check's door goes too (`Default.Check` → `action.Signer.Verify(new verify { View = Store })`). With it go `verify.View` and `check.Signer`, unless the composed door takes the view.
- `signature.Hashed` goes (`type/item/signature/this.cs:112`).
- `PermissionRequestTests.ARequest_IsAnsweredByThePlacesApp_SignedByIt_KeptInTheAskersExecution` comes off `[Skip]` and goes green.
- The two goals go back into `os/` and the builder bot builds them:
  - `stage10/os/system/event/PermissionDenied.goal` → `os/system/event/`;
  - `stage10/os/system/permission/HandlePermissionDenied.goal` → `os/system/permission/`.
- Their plang tests go in `test/plan/identity/`, each at the path of what it tests:
  - `y` counts this run and not after a new app;
  - `a` survives a new app;
  - `n` stays denied;
  - a step with no retry gets the action re-run;
  - a 404 handler carries through;
  - another key passes by;
  - a denial on a place outside the test app answers `PermissionDenied` with `ChannelEof` as its cause, quickly (run once from an interactive terminal: it must never block).

## To trace in stage 10

- What renames the answer: `goal.call`'s return (`module/goal/call.cs`, `goal.return`, the frame's answer), and whether 116's "a value is handed on, never copied" already covers it.
- `%!error.path%` / `%!error.verb%`: `PermissionDenied` has `Path` and `Verb`, but `app.error.@this` lists no such members. `EveryMemberAnOsFileNavigates_IsOnItsClassesMemberList` refused them in teaching files, so the teaching uses `%path%`/`%verb%`. `PermissionDenied.goal` reads `%!error.path%`: check it navigates at run on the subclass, and that the os-file navigation check accepts it once the goal is in `os/`.
- A consent refusal has the same key and no `Path`: `request` then refuses (Path is required), and the original error stands. Pin it.

## Codeanalyzer v49 notes (not blocking, for stage 10)

- `Default.Counts(row, held)`: the `held` flag is a fork on where the row came from. Once give/check are in Out and the row's origin says where it lives, see whether the held/stored rule can be the row's own answer.
- `app.Start` asks `build is { Enabled.Value: true }` while `app.Mode` asks the same question. One question, one answer: `Start` should ask `Mode` (or `Mode` the build), not both read `build.Enabled`.
- A sub app's origin (its maker's actor) answers its maker's live `Mode`, so the build load in a sub app made by a run that turned its own build on would pass over an unbuilt event. The root and the app that turns it on fail closed (pinned). Decide whether an actor origin answers its maker's birth mode.
