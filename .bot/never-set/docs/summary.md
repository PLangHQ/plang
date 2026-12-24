# never-set — docs summary (v1)

**What this is.** A step that reads a variable that was never set stops with `VariableNotFound`, instead of acting as if the step had left the option out.

**What was done.** Documentation only, from the auditor's list; see `v1/result.md` for the files. Verdict pass; the merge into runtime2 waits for Ingi's go. No claude-md or character proposals.

**The pattern developers meet most.**

```plang
- set default %big% = false
- if %n% is greater than 100, set %big% = true
- if %big% is true, write out "big"
```

Without the first line the last step stops whenever `%n%` is small.
