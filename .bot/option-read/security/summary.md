# option-read: security

**Version:** v1. Verdict **pass**, judged 71ffec8a5 against runtime2 d26355f4e.

**What this is:** an option a step gave that can't be read now stops the step, and an option whose variable is empty
reads as its setting, else its default. The review asked whether a setting or an unreadable option can widen what
runs, what is permitted, what is signed or cached, or what a secret shows in.

**What was done:** diff read; temporary probes for the terminal start and for secrets in errors (removed); one fix
tried on the terminal line and reverted. Details in `v1/result.md`, findings in `../security-report.json`.

- **F1 (medium, coder):** `Environment=null` lets the setting's environment into a clean, trusted start.
- F2, F3 (low, by design): a saved setting behind an empty cache key or `always` flag.

**Code example** (the fix for F1):

```csharp
var isStep = asking?.Property["Environment"]?.Value is { IsNull: false } || ...
```

**Next:** coder for F1, then the auditor. `channel.set` comes as its own diff and isn't reviewed. semgrep is not
installed in the security container.
