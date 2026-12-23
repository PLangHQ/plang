# build-checks: the architect's log

## Replaced decisions (the collision check, 2026-12-23, before the plan was sent)

| Was | Replaced by | What changed |
|---|---|---|
| 2: the questions are one error key, `Unconfirmed` | 10 | no key at all: `build.match` answers its questions, and its error only means refused |
| 7, its first point: the retry ends because `Confirm` holds no recovery | 10 | it ends because only a refusal is an error and `FixSteps` runs once; a recovery that fails would have left the first error standing |
| 6's question replaces "does step N use it" | (6 itself) | the plan's older wording is only in its table, as the measured comparison |
| 13, its limit of 0.9 | 14 | 0.5 for an action the answer leaves out; 0.9 stays for one it holds |
| 10, that an error from `Match` always means refused | 18 | only `build.match`'s own does; `FixSteps` takes the key `StepsRefused` alone |
| 20, whole, and the part of 18 on `Route`'s refusal | 21 | nothing is refused for having no destination, so there is no message to write and no key to change |
| 22, that an action after a body may take its answer | 23, 24 | that shape is refused, so a body's query asks only its own body |

The rest of 1-9 stands, and `start.md` says only what holds. Checked against runtime2 0ea52f1b5: every line the plan names is where it says.


## 2026-12-23 — the plan

The plan is `plan/start.md`: a build asks the decider plainly about one action before it refuses an answer because of it, and a call to a goal that doesn't exist is a warning. It waits for `cleanup-errors`, which it is cut from.

| # | Decision | Whose |
|---|---|---|
| 1 | Both fixes, in their own branch, before the never-set variables | Ingi, 2026-12-23 |
| 2 | One place asks: the number's question and the action's question are one list, one key, one goal. A match answers one error, so two keys could not ask about both in one goal | the architect |
| 3 | An action that is certain only through a settled module is asked too (the backlog's F1): the same question answers it, 0.06 where the forced choice gave 0.94 | the architect |
| 4 | A yes lets the writer's answer stand, with no second answer from the writer | the builder's trace |
| 5 | A missing goal is a warning, never a refusal: a goal may be made at run | the architect |
| 6 | The decider is asked about an action where the answer puts it, not whether the step uses it: a mention drops from 0.98 to 0.30, the right action stays at 0.96 (the builder, live, 5 asks each). A yes is 0.9 or more | the architect, on the builder's numbers |
| 7 | The coder's six points (2026-12-23): the retry ends because `Confirm` holds no recovery; only the main work and a recovery ask; a missing goal is read from each file's own steps, before the early return; GoalNotFound and GoalNameClimbs warn, GoalNotBuilt doesn't | the coder's reading, the architect |
| 8 | `add "apple" to %x%` starts a new list when `%x%` is null, as when it was never set (2026-12-23). `set %x.apple% = 2` on a null: decision 9 | Ingi |
| 9 | `set %x.apple% = 2` starts a dict when `%x%` is null ("yes", 2026-12-23). With 8 and `clear %cart%` taught as a set to null (his idea, the same day), it is the plan's stage 3 | Ingi |
| 10 | A question is an answer, not an error: `build.match` answers the questions still open. An error from it means refused. Found while checking the plan: a failed recovery leaves the first error standing, so a denied question would have ended as "unconfirmed", which `LeaveBroken` doesn't take, and the whole goal would fail; a denied number does that today | the architect |
| 11 | The line is Ingi's whole one, with security and the auditor. Stage 1 is measured before stage 3's teaching goes in | the architect |
| 12 | The branch is cut from runtime2 0ea52f1b5 (the merge of `cleanup-errors`), 2026-12-23 | Ingi's "sounds good" |
| 13 | A left-out action's question has its own words and reads the other way: a yes refuses, anything less and the answer stands. Measured by the builder before the template is written (2026-12-23) | the builder's reading, the architect |
| 14 | The left-out question's wording stands (the builder's), and its limit is 0.5, not 0.9: nobody's actions score 0.05 at most, the missing ones 0.93 at least, and a missed yes loses an action without a word (2026-12-23) | the architect, on the builder's numbers |
| 15 | An unlisted action in a body inside a recovery is asked about, as the recovery's; today nothing checks it (2026-12-23) | the coder's finding, the architect |
| 16 | The limit for an action held or used stays 0.9, in the main work and in a recovery: the groups overlap (right ones the sentence doesn't name 0.65-0.78, wrong ones up to 0.86), and at 0.9 no wrong one passes (2026-12-23) | the builder's measuring, the architect |
| 17 | `empty %cart%` is the same as `clear %cart%`: set to null, whatever it holds; taught to the builder's model, no new action (2026-12-23) | Ingi: "it is the same thing, just teach builder llm that clear and empty do the same" |
| 18 | Only a refusal (`StepsRefused`) goes to `FixSteps`; any other error from `Match`, a decider that is down, ends the goal's build. `Route`'s refusal gets that key too and opens its steps (2026-12-23) | the tester's finding 1, the architect |
| 19 | A step with no code always says why: one left open by a question holds an `Error` too, that its answer wasn't confirmed, until the read with the answers (2026-12-23) | the coder's question on a decider that fails during the retry, the architect |
| 20 | A query whose answer the step puts nowhere stays refused, with one retry, but the message no longer asks the writer for a variable the step doesn't name: a later action reads `%!data%`, else the step's own text needs `, write to %…%` (2026-12-23) | the builder's live try, the architect |
| 21 | A query with no destination and no variable of its own to write back to (`sort [3, 1, 2]`) is right as it stands: its answer is in `%!data%`, and the next step can read it. Nothing refuses it; `NoWriteBackTarget` goes. `sort %people% by age` still writes back to `%people%` (2026-12-23) | Ingi ("would write the result to %!data%"), the rest the architect |
| 22 | A query with no destination writes back wherever in the step it runs: at the top, in a body, in a recovery. Not when an action after the body takes the answer (2026-12-23) | the codeanalyzer's probe, the architect |
| 23 | A `variable.set` of `%!data%` after an `if` with a branch is refused (`BodyBesideCondition`): it never runs when the branch is taken, and writes `false` when none is. None of the 105 built if/elseif/else has one (2026-12-23) | the coder's run of 22's case, the architect |
| 24 | A query's answer is taken only by the next action that runs (clauses skipped), as every action that succeeds replaces `%!data%`; a body's answer is its chain's, so it's taken only where the chain's is (an `if` inside a recovery), a recovery asks what follows its clause (2026-12-23) | the architect, from reading; run red by the coder |
| 25 | A `variable.set` that writes a query's answer back onto that query's own input is the query's, not the loop's: each item of a `foreach` runs it. `write to %r%` on a loop stays the loop's answer (2026-12-23) | the tester's short run, the architect |
| 26 | `sort %!app.basket%` writes back, as `add`, `remove` and `reverse` do; only `%!data%` itself is left alone (2026-12-23) | the tester's short run, the architect |
| 27 | A loop's item runs the actions after the loop through the step's own chain (`action.list.Start`, from the one after the loop up to the loop's keeps), not through a copy of it in the loop (2026-12-23) | the coder's run of a clause in a loop, the architect |

**identity's 11 plan tests are moved** (plang-builder, 32c52a7ad, 2026-12-23), each rebuilt and compared whole: only paths differ, but for two old misbuilds that now come out right (`Always`, `No`: `goal=Start` was left out) and one warning. plang: 334 of 335, one skipped.

**Stage 1's C#** (plang-coder, 91d3db8c8, 2026-12-23): in, read by the architect and right; the codeanalyzer has it. Run first: a denied number does fail the whole goal today, its good steps' code too. It doesn't go round, as the plan said; corrected. Two C# tests wait for the builder's goals. The coder is on stage 2, the builder on the goals and templates.

**Stage 1's goals and templates** (plang-builder, 618d2f8a8, 2026-12-23): in, read by the architect and right. The numbers' text didn't move by a byte, and the two waiting C# tests are green. Asked for: a fixture for the action section (each place, no code, a number and an action together). The measuring waits for a calmer machine.

**The codeanalyzer's v1 on stage 1** (817834ad6, 2026-12-23): the shape holds; FAIL for five missing pins. All nine findings are ruled: `Kind` stays (the templates read it), the pins are the coder's, a named place replaces a null, and what judges one step moves from the list's `Read` to the step after stage 3, as a commit of its own. They go in after stage 2.

**The first measurements** (plang-builder, 877e742ce, 2026-12-23): on the real state `permission.check` in the recovery, only named, scores 0.02-0.03 (a no), `permission.request` 0.95-0.97. The permission step built right 10 of 10, but the decider listed `permission.request` each time, so nothing was asked and it doesn't show stage 1 yet. All 20 builds were identical: whether a cache answered is being checked. A right action in the main work that the sentence doesn't name (`empty %cart%`, `variable.set`) scored 0.80-0.86, under the 0.9 limit: more cases are measured before the limit moves.

**Stages 2 and 3 and v1's fixes** (plang-coder, adfa12406, 1d4796393, af0d1a03b, 2026-12-23): in, read by the architect and good; the codeanalyzer has them. The plan had missed that `Replace` doesn't cover a path: two adds at once to `%user.cart%` lost rows (1 of 20 left), fixed by the coder. Two small things sent back, from reading, to be seen red first: a write two levels deep on a null can go round forever when an event answers the birth, and a bare name's birth can answer a newer null. Left: `Read`'s split.

**The two small things and `Read`'s split** (plang-coder, 04873bced, e4a367080, 2026-12-23): both findings were real, each seen red first; a third case (the null removed in between) came with them. The step reads and judges its own line now (`goal/step/this.Judge.cs`), and the list gathers. One change asked for: `Judge` takes one context. All the coder's stages are done; the codeanalyzer reviews the range up to here, the builder is measuring.

**Stage 1 is measured** (plang-builder, 2026-12-23): the permission step right 10 of 10, built fresh each time (the decider's score moved between 0.51 and 0.64, the code didn't). On `clear %x%, write to %y%` no right first answer was turned wrong by a refusal, and once a right answer that left out a certain `list.remove` (0.94) stood, which by the code means it was asked about. The 14 other cases: none worse (`early` was built once, two runs lost to the vault). Not seen live yet: a question about an unlisted action in a recovery. For the record: `empty %cart%` gets `list.remove` as certain in 4 of 6 builds. The teaching of `clear` starts; whether `empty %cart%` is null too is asked of Ingi.

**The codeanalyzer's v2** (6c8858774, 2026-12-23), up to a52ce34c4: the behaviour holds (every way a null is reached, events, the path's loop), the split's refusals are byte-identical at six throw points, the bench didn't move. FAIL for missing pins. F1 (two branches of the birth) and F2 (`add` on a list's null row makes a list) are pinned by the coder; F3 (two walks over a file's calls after a build) and F4 (`ElseWithoutIf` read from any cause, not reachable) are closed with no change.

**v2's pins, and an older hang fixed** (plang-coder, d1f8fa631, 2026-12-23): the three pins are in, each seen red. Writing them found that `add` to a list under a `!` name (`%!data.cart%`, `%!app.basket%`) never ended: `Replace` answered the holder there, not the value, and `Change` took that for a newer one. runtime2 has the same line (0ea52f1b5, read, not run); it gets the fix with the merge. Read by the architect and right; the codeanalyzer checks it with the pins. The coder's part is finished.

**The C# is through its review** (plang-codeanalyzer, 2026-12-23): PASS on d1f8fa631, the three pins and the hang's fix each red without their line. Left before the tester: the builder's teaching of `clear`.

**The restart, 2026-12-23 about 10:05.** Every checkout came back as a fresh clone on some other branch, and scratchpads were wiped. Nothing pushed was lost. Gone: the builder's teaching of `clear` (written again, b4bbc718d, in progress) and all its kept builds. So stage 1's numbers above (the permission step 10 of 10, `clear … write to %y%`, the 14 others) stand as reported, and can't be read again. Of the 20 further permission builds the builder remembers 13 right, 1 wrong and 6 with no answer: not used as numbers, but the 1 wrong is unexplained, so the step is built 20 times again after the teaching, files kept, any miss read whole.

**The teaching read** (b4bbc718d): one meaning, taught once, no words matched. One line sent back: the decider's "false" for `variable.set` ("changes no variable's value") is also untrue of `add`, `sort` and `list.remove`, so it would pull a `variable.set` into them. Those three are measured too.

**The teaching, first round** (plang-builder, 0af925723, builds kept in its home folder, 2026-12-23): `clear %cart%` null in all 13 that built (2 lost to the vault), `empty %cart%` 15 of 15; `add`, `remove … from` and `sort` untouched, 3 of 3 each. Misses: `clear all variables` 4 of 5 (5 of 5 with the old teaching, so ours), `remove %cart%` 4 of 5 (0 of 5 with the old, against the plan's 5 of 5: the setups to be compared), `tæma %karfa%` 0 of 3 (backlog). Second round written (e0be2488c), not measured: the vault stopped answering at 10:51 (`getsecret` exit 1; also about 10:24 and 10:37).

**`remove %cart%`, the cause** (plang-builder, 2026-12-23): the two old numbers had two setups, 5 of 5 with nothing set before it (expected, to be measured again) and 0 of 5 after a list. After a list the decider offers `list.remove` and `variable.set`, never `variable.remove`, so the fix is in `variable.remove`'s own description, not in the writer's notes (the architect's guess, wrong). Waiting on the vault.

**Why the measuring needed the vault** (Ingi, 2026-12-23: all keys should be in system.sqlite): plang saves the decider's key in the app's settings (`.data/setting/data.sqlite`) the first time it asks, but the measuring scripts made a new app for each run, so each build fetched the key again. Changed: one lasting app per job, the key saved in it once; a run's kept files leave `.data` out. The builder goes on now from a kept app that has the key.

**The teaching, second round** (plang-builder, 80ddc9ba5, 2026-12-23), measured in lasting apps with no vault: `clear all variables` 10 of 10, `remove %cart%` after a list 10 of 10 (the old teaching built `list.remove(ListName=%cart%, Value=%cart%)` 5 of 5, nothing said), with nothing set before it 8 of 10 (old 4 of 5; enough), `tæma %karfa%` 3 of 3 on the words just before the last change (old 0 of 5). The words are read, right, and frozen for the full table; then the re-pins, and the tester.

**The builder is done** (c17a1f651, 2026-12-23), old teaching to final: `clear %cart%` and `empty %cart%` 15 of 15 each; `clear %x%, write to %y%` 0 of 8 to 8 of 8; `remove %cart%` after a list 0 of 5, silent, to 4 of 5 (the miss also sets null), with nothing set 4 of 5 to 8 of 10; `clear all variables` 5 of 5; the other steps 48 of 48; `tæma %karfa%` 0 of 5 to 1 of 5 (given up to keep `remove`; backlog); the permission step 19 of 20, the miss from the module question, not stage 1's (backlog). Suites: C# the known red, plang 335 of 336, 1 skipped. Still missing: a real build seen asking; the builder does it with `on error retry once`. The tester has the branch.

**The new warning found something real** (2026-12-23): the finished plans' indexes don't run. Three were run by the architect. item-doors names its tests without `.test`, a cause nobody had seen; kind-is-type and snapshot point at places that are gone, known since 2026-12-20. Backlog, with the finished plans' tests; not this branch's.

**A real build asks, and takes the answer** (plang-builder, 3ba8b26e0, 2026-12-23): `get %url%, on error retry once` came out right 13 of 13 with its first answer. A number the words don't write as digits is always a question, and its step holds no code until it is answered, so the whole path (`Match`, `Confirm`, the decider, `Match`) ran each time; shown by the code, not seen, since debug can't show a goal under a file's first (backlog). The ask costs about 0.3 s, inside the builds' own spread.

**The tester's v1** (plang-tester, fc3ef7ec5, 2026-12-23): FAIL, small; no new red (C# and plang against the parent by name), four findings, all taken. (1) A decider that fails inside `Confirm` was handled as a refusal, and the writer asked again: the hole was the plan's (18). (2) Test 15 passed with `clear` built as `remove`: it asks `variable.exists` now. (3) No test for a loop's null item, (4) none for a whole build with a yes: the coder's. Found with (1), from reading: `Route`'s refusal (`NoWriteBackTarget`) doesn't open its step, so its retry can't work; the coder runs it first.

**`Route`** (plang-coder, 09cd34c1f, 2026-12-23): run first, and as read: the retry's good answer was never taken. The write-back is the step's now, `step.list.Read` is the one place that refuses, every refusal has the key `StepsRefused`, and a query refused beside another step is told of at once. Read by the architect and right. One test stays red until the builder's line in `Compile` (18). Next: 19, then the codeanalyzer reads both.

**The builder's clause and a live try** (plang-builder, 323872e1a, 2026-12-23): `FixSteps` takes `StepsRefused` alone; the decider-down test is green. `sort [3, 1, 2] by size` still ended broken 3 of 3: the refusal asked for a destination, the writer invented `%result%`, and `Cover` and the picks refused it. The step is the programmer's to fix, so the message changes (20), not the checks.

**Ingi's correction** (2026-12-23): `- sort [3, 1, 2]` writes its answer to `%!data%`. Checked: an action that succeeds sets `%!data%`, and the next step's first action reads it before its own answer replaces it. The refusal (from 2026-10-01) was built on the opposite, and I ruled 20 without asking where the answer goes. The coder takes the refusal out, with what 09cd34c1f added for it; the builder tries three sorts live.

**The codeanalyzer's probe** (2026-12-23, no verdict yet): the write-back walks only a step's top-level actions, so `if %x%, sort %people% by age` sorts nothing and says nothing. Older than the branch, fixed here because the method is open (22). Steps indented under an `if` are their own steps and are not affected. The coder's next hash holds 19, 21 and 22; the codeanalyzer reviews it together with 09cd34c1f.

**The tester's rerun** (plang-tester, 9de2d3fe8, 2026-12-23): PASS at 323872e1a, all four findings closed, no new red. 19, 21 and 22 had no code yet: one more short run when the codeanalyzer has passed them. Its note: the loop in the test of a decider that fails during the retry runs zero times today; 19 changes that test.

**19, 21 and 22** (plang-coder, afc048357 and 9b2c80df7, merged d9d5eecb1, 2026-12-23): read by the architect and right; the write-back is on the action list, recovery included, and a decider that fails during the retry ends the build with both causes and the good step's code saved. Running 22's case showed that a set after an `if` loses the answer (23). Reading it showed that `Route` lets any later reader of `%!data%` take a query's answer, so `sort %people% by age, count %orders%, write to %total%` loses the sort (24). Both older than the branch.

**The sorts, live** (plang-builder, fcf15c74e, 2026-12-23): the notes sentence on where a query's answer goes is corrected, no pin moved. `sort %people% by age` 3/3 written back, `sort […] and write it out` 5/5 with `%!data%`, the `if` with `write to %sorted%` 3/3 with the set inside the body (never after it), some by the retry. `sort [3, 1, 2] by size` builds `size` as a field and fails at run by name: the step was the architect's own invention, and `by X` stays a field, as `sort %files% by size` needs. **The codeanalyzer** (d9d5eecb1): PASS on all but `Route`; an input that calls a method (`%people.first()%`) is left alone too (21), in the coder's next hash with 23 and 24.

**23, 24 and the method path** (plang-coder, 120afedb6, 2026-12-23): 24 was as read, three shapes red first. Read by the architect and right, with one word left: a body is handed its chain's `taken`, for an `if` inside a recovery; "a body decides alone" was the architect's mistake. `sort [3, 1, 2]` and then `write out %!data%`, live: 3/3, prints [1,2,3] (plang-builder, 3cd1cd659).

**The codeanalyzer's v3** (plang-codeanalyzer, 7886dc1e1, 2026-12-23) on de314bf4c, with the one word for an `if` inside a recovery (plang-coder, 31120c9bc, red first): FAIL, small, tests only. (1) The write-back's "whole variable" guard had no pin: a row `[1, %people%]`. (2) `ItsKey_TakesOneDigest…` held a bound of 2 against a measured 1.9987; it becomes 3, the other state being over 5. The code held everything; the bench wasn't run, as no part of it measures what moved. The tester's short run on 19 and 21 to 24 started at the same commit.

**The two tests** (plang-coder, 67cf47ccf, 2026-12-23): the row `[1, %people%]` is in, red with the guard removed. The cache key's bound is 2.5, not 3: measured, the good state is 2.00 and the other 3.09 (the comment's "over five" was old), so 2.5 sits between them. No production file differs from de314bf4c.

**The tester's short run** (plang-tester, bb3718ae0, 2026-12-23): FAIL, small; 19 and 21 to 24 held. (1) A sort that ends a `foreach` step replaced the list with the loop's `{count, complete}`, as the loop takes trailing sets of `%!data%` for its own: 25. Old at the top of a step, new inside an `if` since 22. (2) `sort %!app.basket%` did nothing and said nothing: 26. Two lists in one text fail, on the parent too: backlog. The codeanalyzer had passed af7655517 (43101e169).

**25 and 26** (plang-coder, 65feacca6, 2026-12-23): in, red first, read by the architect and right but for a `%` trimmed by hand. Running them showed that a clause in a loop replaces `%!data%`. Reading why: the loop has its own copy of how a chain runs. It starts no `if`'s branch, and it doesn't ask a nested loop whether it already ran the rest (both from reading; the coder runs them first). All 18 loops in the built files run a call, so nobody had met it: 27, in this branch, as the file is open. Older than the branch.
