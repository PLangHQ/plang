# two-answers: the log

## 2026-12-28 — the plan

Cut from `last-answer` while its last test run was going. The plan is `plan/start.md`: eleven small bugs in order, two hours, the first branch worked the lighter way.

**Replaced decisions** (read through before the merge, 2026-12-28)

| Was | Replaced by | What changed |
|---|---|---|
| 3, the flag `Line` | 4 | `Prefix` and `Postfix`; the default (nothing is added) stays |
| the first 9, an argument on the disk's `Move` | 9 as it stands | the disk makes the list itself, nothing is added to the core |
| the plan's item 4, the culture | struck in the plan | the coder ran it, and there is no bug |

| # | Decision | From |
|---|---|---|
| 1 | **The waiting question leaves the branch.** It was first on the list, and the architect had told Ingi that it loses files today. It can't: only `channel/type/message` makes an ask that waits, and nothing in plang is such a channel. It goes with the web's channel | the architect, by reading; told to Ingi 2026-12-28 |
| 2 | **`before splitting a list, call Check` goes to `prompt-cleanup`:** the decider doesn't list the event, and what it's sent is read whole first | the architect, 2026-12-28 |
| 3 | **`append` adds exactly what it's given; a line is a property on the action,** `Line`, false by default and named for the word that turns it on. The break comes after the text, `\n` on every machine | Ingi, 2026-12-28 ("I think the default is not to add a new line. If you write append line done, then it should be on the property"); where the break stands and its form: the architect |
| 4 | **`Prefix` and `Postfix`, two texts on the action, in place of `Line`** (3's flag goes; its default stays: nothing is added). A flag for a line was the architect's, and wrong: what stands between can be anything | Ingi, 2026-12-28 ("who says it's a line? Maybe you want to have dash between those"; "the prefix and postfix or something like that") |
| 5 | **`path.Append` takes the action in place of a string:** `Append(file.Append action, context)`, on `path`, the file's and the url's. The surface golden is pinned again with this decision. The disk's own `Append` isn't part of it and stays, so bytes can't be added yet | Ingi, 2026-12-28 ("Yes, you can change the path append to take in the action. That's correct.") |
| 6 | **The file's channel gets one internal member that `save` and `append` both go through:** it judges the value for secrets, opens it and writes it in the file's format, and hands the bytes on. Not a copy of that code in `append`, which would put the check for secrets in two places | the coder asked; Ingi, 2026-12-28: "I get you. Yes, I'm okay with that." |
| 7 | **`append` to a `.json` file stops with an error in this branch,** whatever the file holds. Adding to the list in it, and one writer at a time for a file, are a branch of their own right after, `json-append` | Ingi, 2026-12-28: "Okay, let's go for it." |
| 8 | **A plain request has no lowest speed; its timeout is its limit.** Item 10 reads the body as it arrives, so the rule of 1 KB a second over 30 seconds met plain requests for the first time, and would refuse a short llm answer that takes 40 seconds (llm calls have a two-minute timeout). It leaves `ReadLimitedBytes`; a download keeps it (`http/code/body.cs`) | the coder's question; the architect, 2026-12-28, read in the code, not run |
| 9 | **What a folder move takes away goes entry by entry, from a list,** never by a recursive delete: each entry alone, with its own folder held. The list is what the old target holds right before it is renamed aside, each entry covered by the folder's own yes (`Place.Under`; an app's store stops the move), and what the copy itself copied or made. An entry not on it stays, and the step's error names the folder where the rest is. The old folder is put back only when the new one isn't in its place. Nothing is added to the locked core: the architect first asked Ingi for an argument on `Move` that handed it the gate's list, and his question ("Shouldn't we get a permission on the folder itself?", 2026-12-28) showed it isn't needed, as the yes to a folder covers what it holds (permission-gate 62) | plang-security, run on f2d9a7e42: a sub app's move emptied its maker's folder, 4 of 4; the coder and plang-codeanalyzer, by reading; the architect, 2026-12-28 |
| 10 | **Appends that run at the same time lose some of what's written, and that is `json-append`'s to fix,** not this branch's: its lock is one writer at a time for a file, and its test 5 is red for it | plang-builder and plang-codeanalyzer, both run; the architect, 2026-12-28 |
| 11 | **A file written to after its copy goes with the folder it was in,** when a folder moves to another disk: the list is by name. `mv` does the same | plang-codeanalyzer (v1, 2), by reading; the architect, 2026-12-28 |
| 12 | **A request whose answer breaks off midway is `IOError`,** where it was `HttpError`: its body is read as it arrives now, and a download answers the same. A connection that is refused is still `HttpError` | plang-codeanalyzer (v1, 3), run; the architect, 2026-12-28 |
| 13 | **No bench on this branch.** `json-append` is cut from it and gets its bench as usual, so its row covers these changes too | Ingi, 2026-12-28 ("I think we can skip it for this, can't we?") |
