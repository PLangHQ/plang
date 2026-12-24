# security — never-set

**Version:** v1. **PASS** at 48a818130, one Medium open.

**What this is:** reading a variable that was never set now stops the step, asked in the action's dispatch before the action starts. A call or tool argument with no value is bound as a name, so the callee never reads the caller's variable of that name. One catch around an action.

**What was done:** read the diff and probed it with formal-step goals. Details in `v1/result.md`, findings in `../security-report.json`.

**Open:**
- 1, Medium: `IndexNotSet` (`PLang/app/type/item/variable/code/Index.cs`) prints the index root's value. Drop the value, keep name and type.
- 2, 3, Info: see `v1/result.md`.

```
%prices[user.plan]%   with no plan  →  … %user% holds dict = '{name: a, password: FAKE-SECRET-123, …}'
```

**Next:** coder fixes 1; re-run that probe; then auditor.
