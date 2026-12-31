# db-stage1: codeanalyzer summary

**Version:** v36 (run 11). **Status: PASS → security.** Code `749735540`. Report: `v36/report.md`.

## What this is

The last run of stage 1 (a SQLite database for plang programs): runtime2 merged in, a build that refuses a data source's
name the step doesn't say, and a database step that refuses a value it could never give back.

## What was done

Read the merge's own choices and the two changes, saw the coder's new tests go red with each fix broken, probed what a
database gets of other values, and benched birth and request A B A B against runtime2. Nothing for the coder or builder.

## Code example

```csharp
// a data source's name is judged with the texts: what the step doesn't say, the answer may not write
var isName = p.Value is IName and not variable.@this;
if (p.Type?.Name != "text" && !isName || ...) continue;
```

## For v2+ after review

For the architect, not blocking: `--test.setting.llm=live` did not run; a root app's request is about 1 ms and 135 KB
dearer than runtime2's; decision 189's 67 KB is only part of the 115 KB. Four small notes in the report.
