# v20: after codeanalyzer v38 and the coder's v43

**Nothing is mine.** The review says the builder's part holds; its six findings are production C#, fixed in 4e9823d957.

Read against what I committed in 9413053d70:
- The coder's commits since touch `PLang/`, `PLang.Tests/` and `Tools/Bench/record.md` only: no teaching, no `.goal`,
  no `.pr`.
- The teaching still says what the code does. A table's moments are insert, update, delete, select, and a column's
  update and select, which is what is now refused outside of (finding 2).
- The 14 event tests ran in the coder's gate on 4e9823d957: plang 661, 660 pass, 1 skipped, none stale.

I changed, built and ran nothing.
