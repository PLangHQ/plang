# The audit's small ones (76), 9bb0389ad

## Verdict: PASS, nothing blocks

Reading alone, as asked: no build, no bench.

- **`List`'s one `Stat(top)`:** the three answers are the old ones (a file, a folder, not there → `NotFound`). The build
  overlay overrides `Stat` and answers as its `IsFile`/`IsFolder` did. It sits inside `Touch`, so a throw is an answer.
- **A single-file `pack`:** gate, `Stat`, pour, under the one yes. A folder is now said to be one only after the gate, with
  the same key. The name is set on a refusal too; its callers take it only on success.
- The rest: messages, comments, spacing, one unused alias.
