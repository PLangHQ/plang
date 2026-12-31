# db-stage1: codeanalyzer summary

**Version:** v34 (run 10). **Status: FAIL → coder.** Code `6339f6f81`. Report: `v34/report.md`.

## What this is

The last run of stage 1: `goal.IsCached` as one awaited member, a build that refuses in `create data source` what the run
refuses, the words the llm is taught for data sources and `where`, and the last plang tests.

## What was done

Reviewed coder v34 and builder v14. `IsCached`, the shared refusal and the module notes are right. Nothing grew since
run 9 (bench row added). To do:

1. **Blocks:** `database.IsReady` (`module/db/code/Sqlite.cs`, `code/sqlite/this.cs`) is kept on a database that apps
   share, so a second app's added setup step never runs. `setup/AStepAddedBetween` is red for this; confirmed by an
   announced, reverted mutation.
2. A false `TextNotSaid` for `like '\%apple\%'`.
3. `AStepAddedBetween` leaves built files under `running/`.
4. No test holds `## Every db action` in the writer's prompt.

For the architect: whether code should refuse a `Source` the step's words don't have (builder's point 2).

## Code example

```csharp
// today: one app's answer is given to the next one that comes to the same file
if (!database.IsReady) await Ready(database, source, context);
// wanted: remembered for the setup that asks, still one lookup a step
```
