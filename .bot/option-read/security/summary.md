# option-read: security

**Version:** v1. Verdict **pass**, judged 2978ec510 (first 71ffec8a5, then the two commits after it) against runtime2
d26355f4e.

**What this is:** an option a step gave that can't be read now stops the step, and an option whose variable is empty
reads as its setting, else its default. The review asked whether a setting or an unreadable option can widen what
runs, what is permitted, what is signed or cached, or what a secret shows in.

**What was done:** diff read; temporary probes for the terminal start and for secrets in errors (removed). Details in
`v1/result.md`, findings in `../security-report.json`.

- **F1 (medium): fixed** in 2978ec510. `Environment=null` had let the setting's environment into a clean, trusted start.
- F2, F3 (low): a saved setting behind an empty cache key or `always` flag. Ruled to stand (decision 55).
- `channel.set` reading its own options: nothing new.

**Code example** (the fix):

```csharp
var isStep = asking?.Property["Environment"]?.Value is { IsNull: false } || ...
```

**Next:** nothing for security. semgrep is not installed in the security container, so it wasn't run.
