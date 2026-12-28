# loop-once — codeanalyzer

**Version:** v1, at 824ea3bc3 against runtime2 45bf5ca48. **Verdict: FAIL → coder.**

**What this is.** What follows a loop in its chain is run by the loop, once for each item, and by nobody else.

**What was found** (details in `v1/report.md`): a loop learns its actions from `Attach()`, which only the `.pr` readers
call. A step's code read from formal and written by `step.Set` runs the loop's actions once, after it (parent: once per
item). Tried fix: the formal reader attaches each chain it finishes.

```csharp
foreach (var action in await cursor.Actions(null)) list.Add(action);
list.Attach();   // and the same for a recovery's list and an if's body
```

Everything else holds: no double attach, plain steps cost the same bytes, mutations go red.

**Next:** coder fixes and adds a test, then `./dev.sh full`.
