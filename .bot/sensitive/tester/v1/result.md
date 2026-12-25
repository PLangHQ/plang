# tester v1 on sensitive: PASS

Head 1cad7a1ae, parent runtime2 d200c5ae4. Two findings, neither blocking.

## Findings

1. **A screen's answer has no test (decision 45).** `PLang/app/module/screen/type/screen/display/this.cs:300` writes it in
   `View.Bare`. With `View.Out` there, the whole C# sweep and `plang --test` stay green. The other four places of 45
   (archive, window post, window call, the link to a parent) each go red. The goal that would show it: a goal shown on a
   screen that returns a secret; today the page gets an error, without the line it would get `****` as if it were the
   value. The test designer left it out because it needs a screen.
2. **A dict given as a program's `Parameter` runs the program with nothing (older than the branch).**
   `probe/dictparameter`:
   `terminal.start(App="echo", Parameter=%form%)` answers `""` with no error. runtime2 does the same with a plain dict.
   With a secret inside `%form%` nothing leaks, but the step doesn't stop and name the field as decision 20 says
   (`Environment=%form%` and `Header=%form%` do). The branch touches the file (`terminal/type/program/this.cs`).

## 1. Rows runtime2 saved (decisions 29, 63): pass

A worktree at d200c5ae4 wrote, the branch read, on copies of one app folder. Made-up keys, a local fake server.

- Identity: the same public key, signs and verifies.
- llm key and decider key: compare equal to what was saved, show `****`; the llm key arrives in `Authorization`.
  (The decider key was compared, not sent.)
- Terminal environment and http default headers with a secret: the program and the server get the characters.
  runtime2 sends `****` for both.
- Store rows holding a list, a dict and a nesting with nulls (temporary C# test, `App.store`): read back, nulls are
  nulls, the store's signature holds. Rows of values signed by `sign` first are refused (`DataHashMismatch`), on
  runtime2 too.
- Signed `.plang` files written by runtime2: the signature holds, an altered one is refused. A null inside reads as
  `{value: null}`; runtime2 reads its own file the same way.
- The other way: the settings rows the branch writes are the same as runtime2's (ids, times and keys aside), and
  runtime2 reads the branch's keys, identity, rows and files.

## 2. Gate at 1cad7a1ae: pass

C# 7498: 7465 passed, 1 failed (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, known), 32 skipped.
`plang --test` 346: 345 passed, 1 skipped, 0 stale. Tree clean after.

## 3. Are the tests true?

Behaviour taken out, then reverted:

| Decision | Taken out | Red |
|---|---|---|
| 20 | terminal input written as for showing | 2 |
| 20 | save to a url written as for showing | 5 |
| 45 | archive, window post, window call, link to parent | 13 |
| 45 | screen answer | **0** (finding 1) |
| 66 | the slot written instead of what was judged | 33 |
| 72 | json pastes plang's bytes | 6 (only 1 under the `Sensitive` filter) |
| 77, 79 | headers and body to another origin, path client, error addresses | 39 |
| 79 | a refused redirect's error | 2 |
| 84 | a variable option not settled once | 25 |

## 4. As a person writes it: pass

`person/Start.goal`, built by plang-builder from its words. The first build made step 11's header one text
(a build check, fixed by decision 86); rebuilt at 1cad7a1ae, all 21 steps run: the right password verifies and the
wrong one doesn't; the request, the program and `login.txt` get the characters; every showing is `****`; `%form%`
stops the post, the save (no file) and the hash.

## Rerun at d105caf2c, after the fixes (decisions 88 to 90): PASS

- Finding 1: the screen's answer goes through the parent link's writing, which the link's tests pin. The screen's own
  call has no test; the architect accepts that.
- Finding 2: fixed. `Parameter=%form%` is one argument, the dict's json; with a secret inside the step stops and names
  `form.PL_PASS` (`probe/rerun`). A loop over a dict still goes key by key.
- `person/Start.goal`: all 21 steps behave as before.
- `plang --test` 346: 345 passed, 1 skipped, 0 stale. C# only for the classes touched (`SensitiveReadOnce` 115,
  `SensitiveLeaving` 23, `CallTests` 16, `MatchTests` 82), all green; the codeanalyzer runs the sweep on this head.

## Notes

- With all answers piped into stdin at once, the permission question after three `ask`s reads end of input. Fed line by
  line it works. Seen on the branch only; I did not compare with runtime2.
- No coverage file: I used the mutations above instead.
