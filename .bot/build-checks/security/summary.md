# build-checks: security

**Version:** v1, FAIL at d6ed8ad09.

**What this is:** the branch asks the decider yes/no before a build refuses an action, warns on a call to a missing goal, lets `add` and member writes fill a null, writes a destination-less query back, and runs a loop's items through the step's chain.

**What was done:** reviewed and probed; details in `v1/result.md`, findings in `../security-report.json`. Both are in `PLang/app/type/item/variable/list/this.cs` `Ensure`:

```
- list.add(ListName=%identity%, Value="x")   / stack overflow, process dies
```

**Next:** the coder's fix (decision 28), then re-run both formal repros and the event case (a before-set that re-nulls), and check the path form in `variable/code/this.cs`.
