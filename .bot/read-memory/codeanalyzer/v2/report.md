# read-memory — codeanalyzer v2

Read: `114f63daa..30a6ea54c`, with both production files and the test file whole. **Verdict: PASS.** Next: **tester**.

## v1's points

1. `copy._read = null` — has its test, `OpenedInTwoContextsForNoWrite_IsLetGo`. Line removed (run): that test alone is red.
2. `_read`'s comment — says the value is held strongly, until when, and why. Correct.
3. Row 7's guard — asks truth first, then reads. Kept-parse lookup removed (run): that test alone is red.
4. The two older comments — fixed.
5. `Retype` — in the backlog.

The production diff since 114f63daa is comment lines only (checked by filtering the diff), so v1's passes, its
locked-core answer (no added member) and its bench row stand.

## Left, not blocking

- **Older, in a touched file (I missed it in v1):** `PLang/app/type/item/source.cs:7, 9, 110, 126` name `Mint` and
  `Ready`. Neither exists under `PLang/app/type`; the parse is `Value`. Comments only.
- `ReadIsLetGoTests.cs:202`: the comment above the two-context test is hard to read. It means: the copy the second
  context reads off must not carry the first context's table.

## Tests

`ReadIsLetGoTests` 17/17 on the tip. The classes around it were not rerun by me (coder's counts). No full run exists
for this commit; the task said not to make one. Mutations reverted, tree clean.
