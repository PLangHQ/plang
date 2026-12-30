# db-stage1: codeanalyzer summary

**Version:** v26 (run 7, the end, third round). **Status: FAIL (small, one test) → coder.** Code `95dd830f6`.
Report: `v26/report.md`.

## What this is

A program has more than one database. Run 7's end: a database whose file is deleted or replaced while the program runs
does what a restart would, and no write answers success and is lost (decision 169).

## What was done (the review)

v25's findings are fixed: a step on a closed database is 179.7 KB again, and that the program's database was there is kept
once. The production code passes; no member added to the locked core; the `db` bench holds.

One finding: `ANameThatBecameALink_IsNotMadeWhereItLeads` (`SqlConnectionTests.cs:177`) stays green with `Make`'s
`Look(all, asker)` (`sqlite/medium/file.cs:122`) removed, since `Exists` refuses a link leading outside first. A link
leading to a name inside the app, expecting `PlaceMoved`, goes red without the line (tried, reverted).

## Code example

```csharp
System.IO.File.CreateSymbolicLink(opened.At("sub/shop.sqlite"), opened.At("sub/other.sqlite"));
await Assert.That(stopped!.Error.Key).IsEqualTo("PlaceMoved");
```

## Next

The coder: that test. Then security, then the tester.
