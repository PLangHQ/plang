# error-type-name: codeanalyzer

**Version:** v1

**What this is.** Three error messages named a value by its C# class (often `this`); they now say its plang type.

**What was done.** Reviewed `c55d8523b`: **PASS**, next tester. Both new tests fail when their change is taken back. No production or test file left changed. Details and two older notes in `v1/report.md`.

**Open.** The coder's reason for no `source.cs` test is wrong for `list`: it is a `[Kinds]` family, so a loaded list kind's reader can reach the message. Only a broken reader would. The architect decides whether that wants a test.

**Example.** `read produced this, not a goal` → `read produced text, not a goal`.
