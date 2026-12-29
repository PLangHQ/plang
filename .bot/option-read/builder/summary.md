# option-read, builder

**Version:** v1.

**What this is.** The plang tests of part 1 (an option that can't be read stops the step), built before the C# change.

**What was done.** All 8 goals are built and committed. Run with `--test.list=plan/option-read`: 5 pass, 2 fail.

- Red as expected: `ANameThatIsntThereStops` (the step doesn't stop, so `%key%` is never set) and
  `AStatusThatCantBeReadKeepsTheError` (`%!error.list%` is empty).
- `ATimeoutThatCantBeReadIsTakenByOnError` was reworded with the architect's yes: the build refuses a bad value it can
  see (`PropertyType`), so a called goal sets `%wait%`.

**What's next.** Nothing for the builder until part 2.

```plang
- call Fill
- write out "made-up words", timeout after %wait%, on error set %key% = %!error.key%
```
