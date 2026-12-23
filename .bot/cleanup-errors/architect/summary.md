# cleanup-errors — the architect's log

## 2026-12-22 — the plan

Ingi chose cleanup before the next big branch, in two or three small branches. This one takes the places where plang gives a wrong answer and says nothing. The plan is `plan/start.md`; the coder starts on it now. The builder measures `action-event-path` with Luna meanwhile, on its own branch.

| # | Decision | Whose |
|---|---|---|
| 1 | Cleanup first; the errors before `ToString()`, dead code and leftovers; code a big branch rewrites anyway is left to it | Ingi, 2026-12-22 |
| 2 | `encrypt` and `decrypt` refuse until plang can encrypt; the actions stay in the vocabulary | the architect; Ingi told, real encryption is his |
| 3 | The default cache key takes the action's place (its goal's address, step and action) and a digest of its parameters as they resolve; one that can't be written fails and asks for a named key | parameters: Ingi (event-action 11); the rest the architect |
| 4 | An `on error` filter that can't be read doesn't match | Ingi (identity 188) |
| 5 | A stored type name the app doesn't hold declines; only a read of that setting fails | the architect |
| 6 | `llm.query` with `OnStream` refuses before it asks; streaming belongs to the provider branch | the architect |
| 7 | Tests go straight into the concept tree, with no `test/plan/` folder: they pin behaviour that should already hold | the architect |

Open: the table of options that can't be read (codeanalyzer), what a `.csv` save writes today (coder), a packed value's window (a design).

**Decision 8** (Ingi, 2026-12-22): real encryption is its own branch after the cleanup, with a new key of its own in the System's store, not the identity's. The first version encrypts for the app itself and for someone else (Ingi, 2026-12-22: "both local and for friend on encryption"). The rest is in the backlog, "`crypto.encrypt` and `decrypt`".

**Decision 9** (the architect, 2026-12-22, on the coder's shape for item 2; adds to 3): the action answers its own key. In it: the actor's name, the place, module and name, and a digest of the step's rows, the frozen defaults and the settings' answers, settled and opened. A missing variable goes in as "holds nothing" (replaces "fails as the action would" in the plan's first version). A named key that is empty is the step's error. All of 1-5 were red on today's code (the coder, run), so what the plan had by reading is now shown.

**Decision 10** (the architect, 2026-12-22): a question (`if`, `assert`) over a value whose read failed answers that failure; an unset variable stays null. The coder's item 7. The other options in the table wait for Ingi: `run git push %branch%` with `%branch%` unset runs `git` with no arguments today (by reading). The codeanalyzer works out whether the rule can stand in one place (the slot's own typed read) instead of at 67 sites.

**Decision 11** (Ingi, 2026-12-22): a variable that was never set stops the step when an option names it; empty and null are allowed; `if` and `assert` keep null. Not built here: its own branch comes next. The codeanalyzer compares two places for the rule.

**Status 2026-12-22:** the coder has pushed 1-7 (1e123eb15). C# green but the known red; `plang --test` 327 of 334, four red from item 7: they end with `assert %!error% is null` where no error is current, and that read fails instead of being unset. The codeanalyzer reviews 1-6; my notes are in `review-notes.md`. **Open, Ingi's:** nothing current is unset (null to a question, still refused by `set`), as `%!event%` already is. His "error" (2026-10-12) was about a name that doesn't exist; `%!error%` with no error was never asked.

**The coder's trace of `%!error%`** (2026-12-22, read by me in the code): four small places, no member added. (a) `current` answers unset; (b) `Get` below it asks whether there is one; (c) a shortcut whose goal answers no value is unset, since settling the answer adds an error to it (that is why `if %!event%` fails today too); (d) the build's "does this name exist" check asks whether the name is a shortcut instead of running it, so `!event` leaves the hand-written list. Keys become VariableNotFound. It also ends a made-up error being written into the text `"is %!error%"`. Two C# pins and two goals change. **Waits for Ingi's yes.** Corrected to him: a name that doesn't exist is not an error in a question today; that is its own item, with the never-set branch.

**Item 2 is not done (2026-12-23):** the built test EachValueHasItsAnswer (f298c3821) is red: the second id gets the first one's cached answer. By my reading an option from a `.pr` is an unread `source` when the key is made, and its rows are null, so the text as written (`%id%`) is hashed; every built list or dict option with a variable inside is the same. The C# pins handed in ready-made lists. With the coder, red tests from `.pr` text first. **The rule from it:** a pin about what a step holds reads the action as the loader does.

**The builder's part is done** (d53f75003): both cache tests built, the teaching pass (encrypt/decrypt refuse, the key and its limit, no streaming) with the pins re-read, and BareLiteralJudgedByForm is green, so the baseline's one plang failure is gone. `plang --test`: 328 of 334, five red (the four `%!error% is null` and EachValueHasItsAnswer).

**Correction (2026-12-23):** the os PermissionDenied event builds right 2 of 3 on Luna, not 3 of 3 (the builder's own check cut long values short). I had taken it off the backlog; it's back, with its cause: the check's refusal names goal.call as the way out. Of the 96 builds kept, 2 had a right first answer turned wrong by a refusal.

**Decision 12** (the architect, 2026-12-23, on the codeanalyzer's v104 and my notes, 14 findings): item 2 FAILS, 1, 3, 4, 5 and 6 pass. To the coder: the unread option (the bug); one running digest instead of one per leaf (a hit with 10,000 rows is 450-700 ms and 199 MB, before 3 ms), walking only what the step wrote and writing what a reference names whole; pins for the place, the frozen defaults, the seed and the marks; the action answers its own `Rows`; the helpers move to the digest; three small ones in items 1 and 6. No new `item` virtual. **No change:** a value that is new every time (`%NowUtc%`) never hits, which is what the step says; its entries stay until they expire. **Waits for Ingi:** item 7, with `assert` reading each operand twice.

**Decision 13** (Ingi, 2026-12-23: "1. yes"): `%!error%` and `%!event%` are null in `if` and `assert` when there is no error or event, and the same for the current goal and test. `set` still refuses it. Built here, after the item 2 list, as the coder traced it (a to d), with `assert` reading each operand once.

**Decision 14** (Ingi, 2026-12-23: "2. yes"): the never-set rule is the small check just before an action starts, with no locked core. A name that doesn't exist (`%!app.nosuch%`) becomes an error in the same branch.

**Decision 15** (Ingi, 2026-12-23: "3 yes"): the two build fixes come first, in their own branch, `build-checks`: an action the writer holds that isn't listed is asked of the decider instead of refused, and a call to a goal that doesn't exist is a warning after the build. The builder traces the first; for the second, `action.Callee` already looks up every named goal and drops the ones it doesn't find, so the pass that writes GoalUnreached can say it.

**Order now:** cleanup-errors, `build-checks`, the never-set branch, then `ToString()` and text compares, then dead code and the finished plans' tests.

**Item 2 is fixed** (2026-12-23, 4a78d4f17, ffb44cb49, ac310d166, 719543a56; tip 44ea36fa0): the built test is green, `plang --test` 329 of 334 with only the four `%!error%` tests red. There were two causes: a call's parameter was unread text, as I had read it, and an llm message holds its variable as plain characters, which I hadn't seen. The rule now: an option that holds variables adds its text as written and what each variable holds; nothing is rendered. A 10,000-row key costs 156 ms and 61 MB (was 450-700 ms and 199 MB). I accept 1.6 of one digest: the rest is what makes a file inside a list count by its content. **Accepted as not done:** the check on an action inside the walk (`goal.call` would start to bind an action given as Parameter), and the choice table for enums (some have no plang name). My reading of the new code has no finding. With the codeanalyzer, then security (1, 2, 4). The coder is on item 7.

**Item 7 is built** (2026-12-23, bbaf1a0f0, tip d2a75e90c): the four `%!error% is null` tests are green unchanged, SurfaceTests did not move, `plang --test` 331 of 334, none red, two goals waiting for the builder. My reading has no finding. Two things to know: a text with a `%!…%` that isn't set keeps it as written (`is %!error%`), by text's own rule; and `%!goal%` read from C# with no goal running is null, not unset. **Left on the branch:** the codeanalyzer (items 2 and 7), security (1, 2, 4 and the shortcut's read), the two `.pr`, tester, docs. Then the merge is Ingi's.

**The codeanalyzer's v105** (2026-12-23, 88ab26fa2): item 7 holds, item 2 holds but for one missing test (the text as written is in the key, and nothing goes red without it): the coder's. Signatures hash the same bytes as before, 24 of 24. A 10,000-row key costs 96 MB through a variable and 111 MB from a `.pr` (was 199 MB); accepted. All plang tests green: 333 of 334, one skipped. **Security is reviewing** 1, 2, 3, 4 and 7. Then tester, docs, and the merge on Ingi's go.

**Decision 16** (the architect, 2026-12-23, on security's v1: FAIL, three Medium, two Low, all probed): fixed here: (1) an option that names a variable adds what it holds, not only its name (`join %users%, cache` gave the old list's answer); (2) who signed a value is in the key, by the signer's public key; (3) `channel.set` refuses `Encryption` and `Signing`, which it took and ignored; (4) a file's path beside its content. (5) a docs line, and the cache's bound in the backlog. The key missed something three times, so the coder first lists everything a step can read of a value it's handed, each in the key or with a reason. `Data.Encrypt()` / `Decrypt()` are dead; with the other dead code, for Ingi. The tester goes on with everything but item 2.

**Teaching** (plang-builder, 363b577eb, 2026-12-23): `channel.set` says `Encryption` and `Signing` are refused at run and are still written, so the refusal shows. The line on the cache's growth comes out of `on/cache.examples.md` again (the architect's mistake: the writer reads that file and could add a key or shorten a time nobody asked for). **For the docs bot:** `io-channels.md` (a channel can't encrypt or sign with its own key yet), and on the cache's developer page: each different value is kept until it expires, so a step cached on what users type should have a short time or a named key; a called goal's unpassed variable isn't seen by the key; a step using `%NowUtc%` never hits; name a key for very big values.

**The tester so far** (2026-12-23): security's finding 1 confirmed on three built goals (`join`, `count`, `get the first item`), rerun on the new hash, the `join` one kept in `test/module/on/cache/`; the assert tests made only one side unreadable for some kinds (code right, rows added by the coder in this round).

**Decision 17** (the architect, 2026-12-23, on the tester's notes; adds to item 3): an `on error message` filter that is an empty text matches no error. Every message contains the empty text, so it took every error, while an empty `Key` takes none. A saved row `{choice, kind: gone}` answers a .NET text as its reason: fixed here if it can decline in `Record.cs`, else backlog. The tester is done with everything but item 2: nothing else blocks.

**The coder's round** (739a95cb6, 2026-12-23), all of security's 1-4 and the tester's: in. The key has its table now (`coder/summary.md`), which found two more that nobody had: a file's exact bytes, and what a file read with its variables filled renders to. My reading: nothing wrong found; one brace lost its line (`channel/type/goal/this.cs`, end of the constructor). Left out of the key with a reason, for security to judge: a signature's nonce, times and hash, and `%x!signature.expired%`. The goal channel's constructor still takes `encryption` and `signing`, unused: removing them moves the locked surface, so they go to Ingi with the other dead code. The full gate ran before the last merge; the codeanalyzer runs it again. **For the docs bot too:** `io-channels.md:64,75,76,240`. Now: codeanalyzer → security → tester → docs → Ingi's go.

**Decision 18** (Ingi, 2026-12-23: "when docs is done you can merge"): the go for merging `cleanup-errors` into runtime2, once the codeanalyzer, security and the tester have passed it and docs is done. The docs bot does the merge. This go is for this branch only.

**The codeanalyzer's v106** (7e9923640, on 739a95cb6, 2026-12-23): PASS, five small points, the coder's: two unpinned lines in the key, `created`/`updated` missing from the table, the url's pin, one brace. The whole gate is green but the known red (the mode-0 file), `plang --test` 333 of 334, one skipped.

**Decision 19** (the architect, 2026-12-23): a url counts in the key by what it holds, as a file does. Its content is sampled once per reference, so a hit costs one request for each `read` that made a new one. By its address alone it would need a special case in the key, and a page that changed would answer as before. A step that must not send one caches the `read`, or names a key; docs say so. The key's cost is accepted (10,000 rows: 109 MB through a variable, 127 MB from a build file; a 5 MB file that was read: 80 ms and 63 MB) and is in the backlog under Speed.

**Security and the tester started** on 739a95cb6, beside the coder's small points.

**Docs** (plang-docs, 71a0a143b, 2026-12-23): all seven points are in, with two new pages (`docs/modules/cache.md`, `docs/modules/channel.md`); read by the architect and right. Left: the stale modifier section in `architecture.md`, and the url line, which waits for the coder's count of requests. The merge waits for security and the tester.
