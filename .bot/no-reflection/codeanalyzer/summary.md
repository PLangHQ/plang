# codeanalyzer: no-reflection

**Version:** v1.

**What this is:** an action's options are written into its class by the source generator instead of being found with
reflection when a program runs.

**What was done:** a first measurement (`v1/measure.md`), then the one review of head 84c0d9a5d (`v1/report.md`).
Verdict FAIL, small: the `clr` filter is gone from the catalog's rows (only an added DLL could show it), stale comments
in touched files, repeated attribute lookups in `Discovery`, `Resolver` made by name. Next: coder, then tester.

**Example:** `ICodeGenerated.Property => new() { new property { Name = "Name", Type = …, Records = true }, … }`.
