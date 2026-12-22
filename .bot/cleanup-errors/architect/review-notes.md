# My reading of the coder's seven fixes (2026-12-22)

Read from the diffs, before the codeanalyzer's report. To be merged with it into one list for the coder.

1. **Item 7, a question reads its operand twice** (pattern: ask once). `assert`'s `Unread` opens every operand with `Held()`, then each check opens it again (`module/assert/code/Default.cs`). A template renders twice, and a big text or list is read twice. The failure stays on the operand after the first read, so the check can ask first and look at `Success` after, as `Operator.Truth` does.
2. **Item 2, `Mark(digest, …)` and `Sha256(context)` are stray helpers.** The first argument is the thing: a digest takes a word itself (`digest.Add(text)`), and the hash's list answers its kind.
3. **Item 2, `value is @this action`** inside the walk is a type check on the value it is handed (pattern 12). An action could answer its rows, as a list and a dict do (`Rows`). `Rows` is an `item` virtual, so an override is no new surface; what else walks `Rows` has to be traced first.
4. **Item 2, the cost of a hit**: a list of 10,000 rows is settled, opened and hashed row by row on every lookup. The codeanalyzer measures.
5. **Item 1, `data<binary>.From(Context.Error(…))`** is `Context.Error<binary>(…)` (`actor/context/this.cs:206`).
6. **Item 6**, no finding: no `[Flags]` enum in `PLang/app`, so nothing plang writes as "a, b" is refused on the way back.
7. **Items 3, 4 and 5**, no finding.

A limit the coder names, still a wrong answer: `call GetPrice, cache for 10 minutes`, where `GetPrice` reads `%product%` without being passed it, answers the first product's price for every product. Older than this branch. In the backlog.
