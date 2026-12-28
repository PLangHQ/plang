# kept-values — codeanalyzer summary

**Version:** v3, done. **Verdict: PASS** at 013f20642.

**What this is:** a file or a url kept or sent in plang's format is opened and written as its value; a csv opens to a `table`; a kept signature can be compared and verified.

**What was done:** v1 FAIL, v2 PASS. v3: the rework under Ingi's rule (decisions 5-20) read; awkward csv files and signatures over changing files probed; dump/paused-run exclusion, table's write, a kept signature's end and hash, and `verify`'s unreadable line each seen red; a write and a save measured against the parent in Release, the same (`v3/report.md`).

**Left open, not blocking:** the writer asks which view it has; table rows are `Data` or strings by where they came from; a naming line in `verify.cs:25`.

**Code example:**
```csharp
var unread = bearer?.Peek().IsFinal == false;   // reading failed, not a failed result that was signed
if (bearer is { Success: false } && (unread || bearer.Signature == null)) ...
```
