# build-checks: security

**Version:** v2, PASS at 2b8713349 (v1 failed d6ed8ad09).

**What this is:** the branch asks the decider yes/no before a build refuses an action, warns on a call to a missing goal, lets `add` and member writes fill a null, writes a destination-less query back, and runs a loop's items through the step's chain.

**What was done:** v1 found two endless recursions in the null birth (`PLang/app/type/item/variable/list/this.cs`). The coder fixed both; v2 re-ran them through the built `plang`. Details in `v1/result.md`, `v2/result.md`, `../security-report.json`.

**What the fix looks like:**

```
- list.add(ListName=%identity%, Value="x")   / was a stack overflow, now VariableNotWritable
```

**Next:** nothing owed. One Info: more than about 1,000 simultaneous writers to one name would get `WriteUndone` (from reading).
