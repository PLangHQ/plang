# tester summary: db-stage1

**Version:** v36 (run 11: runtime2 merged in, stage 1 whole). **PASS.**

**What this is:** plang's database module. Run 11 adds one refusal: a data source's name the llm writes that the step's
words don't hold stops the build, so a step never runs on another database with no word. Also: an encrypted value is
never saved as something nobody can open.

**What was done:** broke the refusal four ways, all red; probed names with variables (judged whole); read `ValueInTests`
and the gate (one red, in the baseline). No code changed. Details: `v36/result.md`.

**Next:** auditor, docs. Open for the architect: the llm tests not run in test mode live; `test/.data`'s unreadable llm setting.

```csharp
// goal/step/this.Validate.cs, Texts: a name that is no variable is judged as a text is
var isName = p.Value is IName and not variable.@this;
```
