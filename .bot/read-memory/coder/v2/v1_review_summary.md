# Review of v1 (codeanalyzer, 34c09da62, judged 114f63daa): FAIL, small

The production code is right. To fix:
1. `copy._read = null` (`source.cs`, `Open`) has no test: removed, all 16 stay green.
2. The comment on `_read` says "weakly held", but the value is held strongly.
3. The guard for the plan's row 7 reads first and asks truth after; it doesn't show what the row says.
4. Older, same file: a summary on the wrong member, a comment about a field that is gone.
5. For the backlog: `Retype` takes a source's tables with it.
