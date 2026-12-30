# codeanalyzer: encryption

**Version:** v13, decision 60 on `encryption-shape` (23cc8140c..cbfb44c10). **Verdict: PASS.** The decision 64 commits on top are not reviewed.

## What this is
`%x!note%` is about a value and stays in the app: neither signed nor sent. `%x.note%` is on it, and is both. Only the store, a saved run and what the app closes for itself hold what is about a value.

## What was done
Review only: `v13/report.md`. No stale signature and no believed outside field found. Open, not blocking: the "view plang keeps" question is restated at five sites; the action reader's guard, `Hop.IsAbout`'s parent condition and the added member's gate have no test; a `!` note on a part is silently lost (older), and fixing that needs `IsAbout` to look at every level.

## Code example
```csharp
// write side: the view answers
if (View.Properties(record) is { } properties) { ... }
// read side: restated at each reader
case "properties" when view == View.Snapshot || view == View.Store:
```
