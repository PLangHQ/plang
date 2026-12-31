# Brief for run 11: runtime2 in, one refusal, and stage 1 is ready to merge

The last run of stage 1. The chain is coder, builder, codeanalyzer, security, tester, auditor, docs. **Nobody merges into runtime2:** the architect reads the result and starts that.

**Read first:** `start.md` beside this file; in `../summary.md` 183 to 192. Run 10 is read by the architect and stands (b95ff7bc4, tip 01eb36896).

It's meant to be short: a merge, one check and a page. What else is found goes in the report and the backlog, unless this branch caused it.

## Coder

1. **Merge `origin/runtime2` into the branch** (c37cb067b or later). It has six branches since ours was cut: `file-in-text`, `no-reflection`, `cleanup`, `birth-cost`, `encryption` and the first piece of `signature-bytes`. By a trial, 14 files conflict:
   - Production: `actor/context/this.cs`, `goal/setup/this.cs`, `type/item/content/this.cs`, `type/item/setting/this.cs`. Read what runtime2's side is for in that branch's log (`.bot/<branch>/architect/`) before you choose: `birth-cost` makes things at their first ask, and what we added there follows it.
   - **A `.pr` in conflict is never put together by hand.** Take runtime2's whole; the builder builds it again if it's stale. They are three `handlepermissiondenied.pr`.
   - The goldens (`surface_golden.txt`, `pick_golden.json`) are made again, never put together. Then read the surface golden's diff against runtime2's: each line is one this branch's decisions name. One that no decision names goes to the architect, and isn't pinned.
   - `Tools/Bench/record.md` and `.bot/architect/backlog.md`: both sides' rows stay.
   - What merged with no conflict can still be wrong. `on.cache` belongs to one attempt of an action now (`goal/step/action/attempt/`), and run 7 changed what its key is made of. Look at that one.
   - A rule that is new on runtime2 holds for our files too: pattern 13 in `obp-patterns.md`, and in `CLAUDE.md` the lines on what a Data's wire shape is and that no name is accepted from outside.
2. **A data source's name the step doesn't say is refused** (188; security 20, builder v14). The build already refuses a text the answer writes that the step's words don't hold (`goal/step/this.Validate.cs`). It misses this one because it looks only at what is of the type `text`, and a data source's name is of a type of its own. So it's judged there, as any text is, and not a second time in the db module. It holds for `Source` in every db action, and for `Name` in `create`, `set` and `delete data source`. A variable in the name is judged as today.
   - Tests: a `Source` added to a step that names none, a `Name` that is another than the step's, `users/%user.id%` said and answered, a step written in formal, and a name in other capitals than the step's.
   - `build-checks.md` says it where it says what is invented.
3. **What meets what is new on runtime2,** each with a C# test that says how it is:
   - `insert into users, note=%secret%`, where `%secret%` is what `encrypt` made. It comes back as something `decrypt` opens, or the step stops with a clear error. What it never does is save something nobody can read back, with no word. If neither is so today, stop the step, and say in your summary what it would take for it to work: that is for Ingi.
   - a value that came encrypted and opened by itself, inserted: the open value, as a save to `.json` is.
   - `insert %form% into users`, where a field of the form holds the characters `%user.id%` and came from outside: those characters are what is saved.
   - a file in a value (`body=%file%`, from `read`): its content.
   Where a test here says it already, name it instead.
4. **The two stubs of stage 3** go out of `SelectReadingTests` (`TheSameTransactionUpdatesAll_…`, `TheSameTransactionDeletesAll_…`): runtime2 takes no red test for what isn't built. Row 35f in `start.md` keeps them, for stage 3.
5. `./dev.sh full` on your last commit, with its counts and its reds by name. The bar is runtime2's own reds at the commit you merged: nothing red that isn't red there. One is known, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, since the container runs as root.

Your summary says what stage 1 is as a whole, for somebody who comes to it new: the auditor and docs start there.

## Builder

6. Build what is stale after the merge, and nothing else.
7. Run 10's five steps with a table only another data source has, once more in English and Icelandic: 10 of 10 are refused, and what the programmer reads at the end is that the step has to say its data source.
8. The decider fixtures and the page goldens, if the merge moved them. The llm tests live once (`--test.setting.llm=live`), since this is the gate before runtime2.

## The reviews

- **codeanalyzer:** the merge's own choices (what is neither side's as it was), and 2 and 3. Every file is read already as it was before the merge. The bench's `birth` and `request`, against runtime2's last row and our own; what the db module costs a program that has no database is told in one line (189).
- **security:** 2 and 3, and where runtime2's new doors meet the module's: what is encrypted, who signed a value, a variable from outside. Whether the permission gate and `View.Send` are asked as before the merge.
- **tester:** breaks the check in 2, and nothing else: a write to another database with no word is the one thing here that fails in silence. The rest is read. If the look goes well past ten minutes, the report says why.
- **auditor:** the whole of stage 1 against `start.md`: does it do what "What the developer sees" says, do the parts fit, and what did ten runs of narrow reviews miss? Not again what a reviewer has settled. Known and decided: 172 to 192 in `../summary.md`, and what is in the backlog under `db`.

A finding that changes no production code and hides no fault goes in the report with a pass.

## Docs

9. **The page for developers is `doc/databases.md`,** which is there and says that plang has no database module. It's written anew, not a second page beside it. What it says of files today goes to `doc/files-and-permissions.md`, unless that page has it. What goes on it is in `brief-later.md` beside this file, and at each "the docs say so" in `start.md`. For somebody who writes goals: goals first, few words, and only what a test has shown. What surprises people has a part of its own, with upper and lower case first.
   - `doc/start.md` and `doc/modules.md` say there is none too. `doc/caching.md` gets what a key the step names doesn't know (170), `doc/settings.md` what `%!db.setting%` holds.
   - `os/system/modules/db/start.md`, as `file` and `loop` have one: a few lines and a link to the page.
10. The branch's `claude-md-proposals.md`, and the release notes as runtime2 has them.
11. `test/plan/db/` stays where it is: the plan goes on with events and stages 2 to 4, and its tests move when it's done.
12. **Don't merge into runtime2.** Push the branch and say it's ready.
