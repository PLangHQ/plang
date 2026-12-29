# equal-and-empty — test-designer v1 (part 1)

**What this is:** `\%` is to be a plain `%` in any text of plang. Tests first; no production code.

**What was done:** C# rows 1–7, 7b, 7c, 7d in `PLang.Tests/Modules/App/Modules/variable/PlainPercentTests.cs` (27 cases: 20 red, 7 green), five plang tests and `start.goal` under `test/plan/equal-and-empty/`.

**Green today, kept as guards:** the parser on `\\%a%`, `\% off`, `50\%`; `Cover` on `"C:\\%name%"`; a file read plainly (both contents); 7b, a marked value from another plang.

**7b:** the content is `100\% sure`, a text the parser reads no variable in. A sender's Out view fills a marked template in before sending, so a marked text with a readable `%a%` fails its hash today.

**Next:** the coder implements part 1; then the builder builds the five plang tests.

```plang
- set %like% = "\%apple\%"
- assert %like.length% equals 7
```
