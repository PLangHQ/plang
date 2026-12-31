# v16: run 11

## Read this first
1. **Icelandic step 5 is not always refused on the first build.** `teldu línurnar í notes, skrifaðu í %count%`, in a
   build that already fails on steps 1–4, came back as a lone `variable.set(%count% = %!data%)` with no error in 4 of
   6 counted builds (and in most later ones). The read is gone.
   - It does not reach a program that builds: with steps 1–4 naming their data source, step 5 is refused with the
     same message in 6 of 6, and with step 5 naming it too, the goal builds (3 of 3).
   - Cause: the decider offers only `variable.set`, or `file.read`/`file.list`. `línurnar` is "lines". `raðirnar`
     ("rows") is refused 30 of 30 (6 builds, 5 steps). I changed no teaching: "count the lines in notes" is fairly
     read as a file, and an Icelandic example added for it would fit this one sentence.
   - Run 10 used the same words and got 5/5 from one build a language. That was luck.
2. **A lone `%!data%` set passes the build checks** (for the architect's backlog; C#, not this branch's). When the
   writer is offered no action that reads, `write to %x%` alone is accepted, with no warning. `%!data%` is then
   whatever the step before it answered.
3. **A lone Icelandic "count the lines" builds as a file read.** In an app whose only table is `notes`, with that as the
   goal's one reading step: `file.read(notes)` or `file.list(notes)` in 9 of 9, saved with an `Unsure` warning.
   With other count steps beside it, or as `raðirnar`, it is `db.select`.
4. **`test --test.setting.llm=live` could not run here.** Test mode takes the key from the environment only, and my
   container must not have one. I ran the same 13 tests as ordinary goals instead (below).
5. **`test/.data` holds an llm setting that can't be read any more.** Running a test there as an ordinary goal ends
   `SettingsUnreadable (400): ... 'app.module.llm.setting' could not be read. Set it again`. I believe it was saved
   before the runtime2 merge; I have not verified that. If so, a developer with a saved key meets the same after
   upgrading. I did not touch the file.

## 1. Stale
Nothing. The coder's gate on 058e502de has 0 stale. Nothing was built into the repo.

## 2. The five steps (scratch app, cache skipped)
Goal on `shop`, steps on `notes`, `orders`, `update notes`, `delete from orders`, count of `notes`.

| | English | Icelandic, run 10's words | Icelandic, `raðirnar` |
|---|---|---|---|
| builds | 6 | 6 | 6 |
| steps 1–4 refused | 24/24 | 24/24 | 24/24 |
| step 5 refused | 6/6 | 2/6 | 6/6 |

- Every refusal ends `say it in the step, in data source X`, and the build ends `StepsBroken` with those messages.
- The writer added no `Source` at any retry.
- When step 5 passes, the final error names steps 1–4 only; step 5 is named on the build after they are fixed.

## 3. Goldens and live llm tests
- Fixtures and goldens: the coder made them again and the gate is green. Nothing moved for me.
- Live: the 13 llm tests, copied into a scratch app with a freshly saved key and run with
  `--module.llm.setting.cache=skip`: 12 pass. `LlmCache` asserts a cache hit, so it can't pass with the cache skipped;
  run without that switch it passes. Answers were asked of OpenAI, not read from the `.test.llm.json` files.

## Keys
First build with the keys ended `MissingLlmKey` as expected, the second saved `CheckKeys`. The scratch app, its
`.data` included, is deleted.
