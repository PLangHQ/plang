# security — never-set

**Version:** v1. **PASS** at 8a20f517e. Nothing open.

**What this is:** reading a variable that was never set now stops the step, asked in the action's dispatch before the action starts. A call or tool argument with no value is bound as a name, so the callee never reads the caller's variable of that name. One catch around an action.

**What was done:** read the diff and probed it with formal-step goals. Details in `v1/result.md`, findings in `../security-report.json`.

**Fixed:** 1, Medium: `IndexNotSet` printed the index root's contents. Fixed in 8a20f517e (`PLang/app/type/item/variable/code/Index.cs`), probe re-run on a build of that commit. Findings 2 and 3 are Info.

```
%prices[user.plan]%   →  … the index %user.plan% holds nothing (%user% is a dict)
```

**Next:** auditor.
