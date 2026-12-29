# own-names — codeanalyzer

**Version:** v1, at c3dcc04ef against runtime2 eb1834c49. **Verdict: FAIL → coder.**

**What this is.** `!` names answer what plang says before the value's properties.

**What was found** (details in `v1/report.md`): `!type` reads grew from 184 to 1,192 B (`IsAnswer` asks `Exits` first);
a note set beside a member write is lost (`list/this.cs` copies on rebind); a first write beside a use can still lose the
note or bring the signature back (older; a lock or a new binding per property write).

```csharp
=> !fact.Success || !fact.Peek().IsNull || fact.Peek() is global::app.IExitsGoal;
rebound.Attachment = expected.Attachment;
```

**Next:** coder fixes the first two; the architect decides on the third.
