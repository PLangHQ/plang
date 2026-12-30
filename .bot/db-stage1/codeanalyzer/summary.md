# db-stage1: codeanalyzer summary

**Version:** v27 (run 7, the end, fourth round). **Status: PASS → security, then the tester.** HEAD `952d81059`.
Report: `v27/report.md`.

## What this is

A program has more than one database. Run 7's end: a database whose file is deleted or replaced while the program runs
does what a restart would, and no write answers success and is lost (decision 169).

## What was done (the review)

v24 to v26 reviewed the production code and its fix rounds (`v24/` to `v26/report.md`); it passed at v26 (`95dd830f6`).
v26's one finding, a test that passed without the line it names, is fixed: announced mutation, one red, reverted.

## Code example

```csharp
var other = opened.At("sub/other.sqlite");   // inside the app: the gate has nothing against it
System.IO.File.CreateSymbolicLink(opened.At("sub/shop.sqlite"), other);
...
await Assert.That(stopped!.Error.Key).IsEqualTo(place.Moved.Key);
```

## Open, not blocking

- A backup copied over a database with `cp` isn't seen (`v24/report.md`): the architect's, whether the docs say so.
- The moved-link tests have no `RunOn(OS.Linux)`, and `Look` looks on Linux only.
