# loop-once — test-designer

**Version:** v1

**What this is:** what follows a loop in its step is run by the loop, once for each item, and by nobody else. Today it runs once more after a loop that was recovered, ignored, cancelled or answered from the cache, and not at all in a loop inside a recovery.

**What was done:** the plan's tests, before the code.

- `PLang.Tests/Modules/App/Modules/loop/LoopOnceTests.cs`: rows 6-10. 9 of 10 red. Green: row 6 (retry), which already works.
- `test/plan/loop-once/`: rows 1-5 and `start.goal`. Not built, so not run.
- Row 11: the 14 existing loop tests, green.

**Next:** the builder builds the plang tests; then run them and see them red; then the coder.

**Code example:**

```csharp
var result = await Run($"{Loop("[1, 0, 3]")}; {Noted}; {Item()}");
await Assert.That(await Logged()).IsEqualTo("1,0,noted");   // today "1,0,noted,9"
```
