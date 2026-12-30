# db-stage1: codeanalyzer summary

**Version:** v32 (run 9, round 2). **Status: PASS → tester.** Code `7724b6c6f`, HEAD `bfdca5d9f`. Report: `v32/report.md`.

## What this is

Run 9 of the database plan: a build knows the app's data sources and judges each db step on the one it may be on, plus
what run 8 left.

## What was done

v31 failed: goals were ordered by the words of Setup's steps. v32 checks the fix (`build/goal/list` answers the order when
asked, after Setup is built) and the four small ones. All fixed. Probed with throwaway C# tests, deleted.

Carried, small: the build finds a setup goal that is a sub-goal of another file, the run doesn't (from `c864e310e`,
missed in v31); two names (`_build`, `its`). For the architect: point 23's surface yes, request bytes grown earlier on
the branch, `SetupChanged`'s advice for `create data source`.

## Code example

```csharp
// build/setup/this.cs: the candidates include sub-goals, which the run's lookup doesn't take from another file
app.goal.list.Find(name, setup, _goal.Values)   // → _goal.Values.Where(goal => goal.Parent == null)
```
