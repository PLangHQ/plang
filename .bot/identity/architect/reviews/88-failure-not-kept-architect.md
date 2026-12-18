# 88: a failure is not a value to keep — the architect's own pass, with the codeanalyzer's

The codeanalyzer's trace came in before my own was written; mine below is my reading of the code, then where it differs.

## The chain (I agree with the codeanalyzer's on 1–3)

1. A failed use leaves the variable failed and its reference gone: two writes in `Data.Value()` (`data/this.cs:364-374`): the item fails the Data it is handed (`content/this.cs:90-100`, `Fail` sets `Error`), and `:371-372` keeps the failure's `Empty` as the value (no look at `Success`).
2. The Data handed is the variable's own: a step's `%doc%` resolves to the stored Data and asks its value door (`source.cs:170-182`); `Held`, `Given`, `Use`, `Settle` do the same on a `Follow` result.
3. The stamp is today's channel: the reader sees the failure because it is on the variable's Data.
4. **Two meanings on one field:** `Error` on a stored Data also means "this variable holds a failure", on purpose (`Settle`'s doc tells a reference that names nothing from "a variable that holds a failure", `data/this.cs:136-138`). A use's failure is written into the field that means the variable is one.

**Root (the same as its):** the carrier of a use's outcome and the holder of the variable are one Data.

## The codeanalyzer's fix, and my question about it

Its fix: NEW internal `Use()` on data beside `Open()`: the item is handed a Data of the use's own; only a success is kept on the variable. `source.cs:182` and `Held` call it. Probed: the step still sees the failure, the variable keeps its file reference, the file back reads; the sweep doesn't move.

**My question:** data already has two doors for "use this value": `Value()` ("THE value door — I am going to use this value", `:356-364`) and `Open()` ("A USE opens the value", `:376-385`). A third, `Use()`, is a second answer to the same question (pattern 12). The reader already has a Data of its own: the step's parameter Data in `source.cs` (`data`, the one the source item is asked through). Could the referenced item answer on that Data (the use's own, so the item convention holds) with the success kept on the variable by `Value()`'s own rebind? To compare with the coder's trace before Ingi.

**Not covered by either, to say to Ingi:** a C# caller that reads `variable.Get(name).Value()` directly still uses the variable's own Data; a signed file read's signature carried onto the use, not the variable (`content/this.cs:102`).

## The no-new-door shape, probed (the codeanalyzer)

Two edits: `Value()`'s rebind keeps only a success (`data/this.cs:371`, `Success &&`); `source.cs:182` asks the variable's item on the step's own Data. Probed: the step sees the failure, the variable keeps its file, the file back reads. The sweep and `plang --test` don't move.

**But it loses half of what Ingi described:** "variables are only materialized on first use, .Value()". With it, a reference read never materializes the variable: a file decodes at every read, an unread json is parsed at every `%x%`. So the requirement has two halves: a successful first use materializes the variable; a failed use leaves it as it was. `Use()` keeps both but is a third door; the no-door shape keeps only the second.

**A shape to probe for both halves:** materializing may be the item's own, as a file's content already keeps its bytes on the item (`content/this.cs:112-117`) and keeps nothing on a failure. If an item keeps what it read (a source its parsed value), a reference read shares the item, so the variable is materialized by its first successful use with no rebind of the variable's Data, and a failure keeps nothing anywhere (pattern 8, the value answers). Sent to the codeanalyzer.
