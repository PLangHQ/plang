# db-stage1: codeanalyzer summary

**Version:** v31 (run 9). **Status: FAIL → coder.** Code `c864e310e`, HEAD `5879aade8`. Report: `v31/report.md`.

## What this is

Run 9 of the database plan: a build knows the app's data sources and judges each db step on the one it may be on, plus
what run 8 left (upsert and ids, the open databases as their own type, small fixes).

## What was done

Read the production diff, probed the build order, mutated the `Judge.cs` fix (held, reverted), ran the bench parts and
timed the upsert and opens against `810b25ad1`.

One fault: the goals are ordered by the words of Setup's steps, so a goal named like a table is built before the setup
goal it needs. Four small findings go with it. For the architect: how the order should be decided (it may need a line in
`Build.goal`), the two-identical-steps refusal, point 23's surface yes, and request bytes grown earlier on the branch.

## Code example

```csharp
// build/setup/this.cs: Users is moved ahead of ShopTables because Setup says "create table users" first
foreach (var step in goals.Where(goal => Is(goal.Path!)).SelectMany(goal => goal.Step.Items()))
    foreach (Match word in Regex.Matches(step.Text, @"[\w-]+")) place.TryAdd(word.Value, place.Count);
```
