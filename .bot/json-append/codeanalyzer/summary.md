# codeanalyzer — json-append

**Version:** v1, done. **Verdict: PASS** at 43a9b6b27.

**What this is:** `append` to a `.json` file adds to its list, and one file is written by one step at a time and never read whole while it is.

**What was done:** the production diff and the two changes after it read; unusual json files probed; the lock, the put-back and the read's wait each seen red (reverted); bench run, with A B runs for the two numbers outside their bands (`v1/report.md`).

**Left open, not blocking:** a copy over a file that breaks halfway leaves new content with the old tail; findings 3, 4, 6; the uncancellable wait (architect: stays).

**After this branch:** the architect asked, by reading only: can a write that opened a value fail to come at all, so `source._read` stays held? One line.

**Example (the open copy find):**
```
await source.CopyToAsync(target);  // fails halfway: the old tail stays behind the new beginning
catch { target.SetLength(target.Position); throw; }
```
