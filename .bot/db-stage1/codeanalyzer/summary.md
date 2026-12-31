# db-stage1: codeanalyzer summary

**Version:** v35 (run 10, round 2). **Status: PASS → security.** Code `e06747226`. Report: `v35/report.md`.

## What this is

The last run of stage 1: `goal.IsCached` as one awaited member, a build that refuses in `create data source` what the run
refuses, the words the llm is taught for data sources and `where`, and the last plang tests.

## What was done

v34 failed on one fault: a database that apps share remembered "set up" for all of them, so a second app's added setup
step never ran. The coder now keeps that per data source, and fixed the three small findings. Verified, with the new test
seen red when the fix is broken. Nothing left for the coder or builder.

## Code example

```csharp
// before: one answer for every app that comes to the database
if (!database.IsReady) await Ready(database, source, context);
// now: the answer for this app's data source, still one lookup
if (!database.IsReady(source)) await Ready(database, source, context);
```

## For v2+ after review

For the architect, not blocking: only the teaching stops the writer adding a `Source` the step doesn't say; the reason
for run 10's bytes belongs in the branch's decisions.
