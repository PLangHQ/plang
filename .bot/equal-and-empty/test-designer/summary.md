# equal-and-empty — test-designer v1 (part 1)

**What this is:** `\%` is to be a plain `%` in any text of plang. Tests first; no production code.

**What was done:** C# rows 1–7 in `PLang.Tests/Modules/App/Modules/variable/PlainPercentTests.cs` (22 cases: 16 red, 6 green), five plang tests and `start.goal` under `test/plan/equal-and-empty/`.

**Green today, kept as guards:** the parser on `\\%a%`, `\% off`, `50\%`; `Cover` on `"C:\\%name%"`; a file read plainly (both contents).

**Next:** the coder implements part 1; then the builder builds the five plang tests.

```plang
- set %like% = "\%apple\%"
- assert %like.length% equals 7
```
