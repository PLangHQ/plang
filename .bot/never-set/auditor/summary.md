# auditor — never-set

**Version** v1.

**What this is** A step that reads a variable that was never set now stops with `VariableNotFound`, in every kind of step.

**What was done** Audited 96a394551 against runtime2 aec406663: **PASS**. Report in `v1/report.md`. Open for the architect: a clause's missing variable is added to a held error's list once a run (finding 1). Stale comments (2, 3). Docs next; `architecture.md:121` is wrong and wasn't on the plan's list.

**Code example**
```
- write out %r%, on error key=%k% ignore      %r% holds a failure, %k% never set
  %r%'s error list grows by one each run      event/clause/this.cs, failure.list.Add(missing)
```
