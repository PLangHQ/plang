# two-answers: the log

## 2026-12-28 — the plan

Cut from `last-answer` while its last test run was going. The plan is `plan/start.md`: eleven small bugs in order, two hours, the first branch worked the lighter way.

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
