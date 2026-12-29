# codeanalyzer: file-in-text

**Version:** v1, the one review of the branch.

**What this is:** a file in a text is its content, a folder is its path, and `exists` asks the value (`variable.defined` keeps "is set").

**What was done:** review of the C# 8b03d0c29..738e44ed8. PASS, nothing blocks. Full findings: `v1/report.md`.
- The `catch` in `Data.IsEmpty` (`PLang/app/data/this.cs:702`) should go: no test needs it, and it leaves `%dir%` failed after an `assert`.
- A path built from a file variable (`"%c%.bak"`) now holds the content.

**Since:** the coder removed the `catch` (097d3042d); the teaching (7960fa925) is reviewed: PASS, four places against each other or out of date (T1-T4 in `v1/report.md`), for the architect to rule.

**Example:**
```csharp
// before: a failure is written onto the variable's own Data
try { return await value.IsEmpty(_context); }
catch (AppException ex) { Fail(ex.Error); return false; }
// after: the step answers the same error, the variable is untouched
return await value.IsEmpty(_context);
```
