# builder — encryption — v1

**What this is.** The builder's part of the encryption branch: what a step is taught for the new actions and options, and the plang tests built from words.

**What was done.**
- Stages 3, 4, 2b: teaching for `encrypt`, `decrypt`, `save … use encryption`, keys and passwords; `Contract` on `sign` and `verify`; `%x!signature%` and `%x!sender%`.
- Stage 5: `sign`, `verify` and `resume` taught as they are now, type pages for `encryption` and `encryption.key` (`os/system/type/`), the plan's tests moved from `test/plan/encryption/module/` to `test/module/`.
- Every step of `Documentation/v0.2/encryption.md` was built once in a scratch app; each came out as the page says.
- After stage 5: 601 plang tests, 600 pass, 1 skipped.

**Open.**
- The llm tests live, on the final commit, when the architect asks.
- `os/system/modules/variable/set.examples.md` ends with four examples that have no `Formal:` line.
- `set %!crypto.setting.…% = …` inside a long goal often gets no first answer from the decider (backlog).

**Pattern of the change.**
```
- resume %run%, don't wait   => snapshot.resume(Snapshot=%run%, Parallel=true)
```
