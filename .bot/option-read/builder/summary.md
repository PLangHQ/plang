# option-read, builder

**Version:** v1.

**What this is.** The plang tests of part 1 (an option that can't be read stops the step), built before the C# change.

**What was done.** 7 of 8 goals built and committed. Run with `--test.list=plan/option-read`: 4 pass, 3 fail.

- Red as expected: `ANameThatIsntThereStops` (the step doesn't stop, so `%key%` is never set) and
  `AStatusThatCantBeReadKeepsTheError` (`%!error.list%` is empty).
- Red, not expected: `ATimeoutThatCantBeReadIsTakenByOnError`. The build refuses the step (`PropertyType`): it knows
  `%wait%` holds "soon" from the step above (`EmitCheck` in `PLang.Generators/Emission/Property/Data/this.cs`). Its
  `.pr` is not committed.

**What's next.** The architect decides on the wording. Suggested, and tried in a probe (builds, and passes today):

```plang
Start
- call Fill
- write out "made-up words", timeout after %wait%, on error set %key% = %!error.key%
- assert %key% equals "DurationParseFailed"

Fill
- set %wait% = "soon"
```

After the change to the goal: rebuild that one file and commit its `.pr`.
