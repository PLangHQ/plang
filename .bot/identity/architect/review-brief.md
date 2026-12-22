# Brief for the last reviews: tester, security, auditor, docs

You come in this order, one at a time, before `identity` merges into `runtime2`. This says what you can't get from the code: where to start, what is already settled, and what I most want you to try.

## Start here

- What the branch does: `.bot/identity/architect/plan/start.md`. It says only what holds.
- Why, and who decided: `.bot/identity/architect/summary.md`, decisions 1–204. The replaced ones are the table at the top.
- Each behaviour and the test that proves it: `test/plan/identity/start.goal`.
- What was reviewed: `.bot/identity/codeanalyzer/`, v97–v102 are over decisions 192–204, the last is PASS. `.bot/identity/tester/v18` PASS, `.bot/identity/security/v3` PASS. The auditor's v1 found the four things decisions 202 and 203 and their commits fix; its v2 is PASS.
- The branch's parent is `runtime2` at 4fb4d5043, and the branch holds all of it. Compare against that commit.

## The state you should find

`env -u OPENAI_API_KEY ./dev.sh full` at 630f182d4, all C# except one, and plang (the coder's full gate on that hash):

| Modules | Types | Wire | Data | Generator | Runtime | plang --test |
|---|---|---|---|---|---|---|
| 1778, 1 red | 1092 | 688 | 937 | 195 | 1462 | 332: 331 pass, 1 skipped |

The one red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`. It is red on `runtime2` too. Any other red name is a finding. There is no `baseline-failures.txt`: this line stands in for it.

## Settled, so not findings

- Startup costs more than on `runtime2` (+452 KB, +3.7 ms once per process, and +29 KB at a root's birth): decision 190. A server request is in band.
- The llm only proposes a length of time; the user's `y` gives it: decisions 189 and 191. "yes" and "always" in words may be refused.
- An app runs a program or loads a DLL from its own folder with no question: decision 194, Ingi's.
- No old `.data` is read: a store written before this branch is deleted.
- A crash inside the sqlite package (`SqliteConnection.Deactivate`), seen a few times in the C# test run and never in a plang program. The cause isn't found; the backlog has everything known. If you see it, keep the whole stack and tell me.
- A name with characters that only show as blank is still asked about: decision 198 says why.
- An app's own text can still draw on a terminal it shares (security v1, 3): in the backlog, for after the merge.
- After the merge, in the backlog: an `on error` filter that can't be read takes every error today (Ingi's rule: it doesn't match, so the error goes up); the other options of that shape.

## What I most want tried

- **Tester:** the permission path end to end (the gate's refusal, the os event, the holder's goal, the row that is kept, the retry), and every pin that would stay green if access were given too widely. Also decisions 178–197, the newest and least tested; your six pins from v17 are in, and 192, 193, 195 and 196 came after you.
- **Security:** anything that ends in access the holder didn't sign for: a forged, replayed or expired permission, one app acting for another, a path written two ways, `.data` reached by any verb. Also the signature checks at every read of a `.plang` value, and where a private key could leave (a view, an error text, a snapshot, a log). To run: whether an app's own output to a shared terminal can change how the question after it looks (hidden text, a moved cursor, a false question).
- **Auditor:** what the others can't see one file at a time: decisions that don't fit each other, one question answered in two places, and docs that say what the code no longer does. Decisions 192–201 came fast, in the last day: check them against the older ones and against `start.md` first.
- **Docs:** `docs/modules/llm.md`'s table still has old option names (`Messages`, `Tools`, `ContinuePreviousConversation`), and `.bot/identity/claude-md-proposals.md` waits for you. The auditor's list of stale docs, with file and line, is `.bot/identity/auditor/v1/report.md`, finding 5, and `.bot/identity/auditor/v2/report.md`, "For docs": all of it is yours. The user docs on snapshots and callbacks say that one signed with no end is good for the signing window only when it comes from outside, so a callback kept for later is signed with an end long enough, and that `resume` refuses one past its end (203). The user docs on permission also say what an app's own folder means (192, 193): an app may do anything in its folder, an app inside it included, so it can act through that app; don't run one from a folder that holds your home or plang itself; plang's file rules hold for plang's own steps, so a program or DLL an app ships runs as you and can read what you can, with no question asked (194), and a program held to a folder reads the `.data` in it too (in the backlog); an app's `.data` can't be a link (link the whole app folder), and no app can be in a folder named `.data`; on Windows, don't unpack plang where every user can write (a folder made in `C:\`); a permission on a URL with a `*` also covers an address with `%2F` in it, which many servers read as `/`, so give one only for a server you trust with all of it.

## Rules that stop people

- A `.pr` is never edited by hand, not for a mutation either. If a check needs one changed, say so and leave it.
- Production C# and `.goal` files change only through Edit or Write, one file at a time, never sed or a script. A mutation is announced first and reverted.
- No key is needed for any of this. Don't fetch, ask for or print one. Builds of `.goal` files are the builder bot's.
- The machine is shared. Before a long run, check with plang-coder and plang-codeanalyzer that neither is measuring.

## How to report

Send your verdict to `plang-architect` with `SendMessage`: PASS or FAIL first, then numbered findings, each with the file, what goes wrong and how you saw it. Say which ones you ran and which you only read. I rule each one and send the fixes out; the next bot starts when yours are closed.
