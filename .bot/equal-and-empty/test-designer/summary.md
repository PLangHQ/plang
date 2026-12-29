# equal-and-empty — test-designer v1 (part 1)

**What this is:** `\%` is to be a plain `%` in any text of plang, read where `\n` is read. Tests first; no production code.

**What was done:** C# rows 1–7h in `PLang.Tests/Modules/App/Modules/variable/PlainPercentTests.cs`, row 7h in `.../builder/PlainPercentBuildTests.cs` (37 cases: 27 red, 10 green), five plang tests and `start.goal` under `test/plan/equal-and-empty/`.

**Green today, kept as guards:** the parser on `\\%a%`, `\% off`, `50\%`; a plain `50\% off` and `C:\temp "q"` read back from formal; a template `\%%name%` read back; `Cover` on `"C:\\%name%"`; a file read plainly; 7g's `'\%%name%\%'`.

**7b:** built directly as a text marked a template with no variables. Through the signed wire, a text holding a readable `%a%` fails its hash, on an `Out` and a `Store` read (backlog, for security).

**Next:** the coder implements part 1; then the builder builds the five plang tests.

```plang
- set %like% = "\%apple\%"
- assert %like.length% equals 7
```
