# codeanalyzer — birth-cost

**Version:** v1

**What this is:** the one review of `birth-cost` (13682d2fa..6760dd8fb): a run makes only what it asks for, and the
goal loader asks the disk about a `.pr` once for its stat.

**Done:** PASS. Full findings, bench tables, tests and mutations in `v1/report.md`; rows in `Tools/Bench/record.md`.

- Root request 3,427 → 3,106 KB, sub request 207 → 173 KB, root birth 2,090 → 2,018 KB, sub birth 37 → 35 KB.
- Row 6 (`type.HasKind`) saves one empty kind per root start, nothing per sub request: the architect's rule takes it out.
- Minor: the stat now precedes `before load`; the loader births the file reference without the format's check;
  `goal.list.Read` takes `pr` beside `source`; `Extension` makes a throwaway type.

**Next:** coder takes row 6 out (and any of the minor ones the architect picks), then tester. No new review is needed
for a removal of row 6 alone.

```csharp
// row 6, to go
private bool HasKind => _kind != null || !string.IsNullOrEmpty(_word);
public bool Internal { get => OwnInternal ?? (HasKind ? kind.OwnInternal : null) ?? Family._internal; ... }
// as it was
public bool Internal { get => OwnInternal ?? kind.OwnInternal ?? Family._internal; ... }
```
