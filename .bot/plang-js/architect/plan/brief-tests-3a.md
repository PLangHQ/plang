# Brief: test designer, plang.js stage 3a

Read `../plan.md`, `../stage-3a-server.md`, `test-coverage-3a.md`; `../summary.md` (38 to 42) for Ingi's words.

**Do:** the tests for stage 3a, red today, beside 2a's in `PLang.Tests/Wire/js/plang/`, on its harness and stand-in. 2a's tests that send an element through `call` move to `element`. Production code is not yours.

**The stand-in writes** `element`, `call`, `event` and `navigate` records itself (plang has no C# types for them); the values in them are written by plang's serializer.

**Keep it small:** one test for a behaviour. Break code only where a silent failure would really hurt. A full test run used to take under 5 minutes; if yours makes it much longer, say why.

**Send me** (`ph-architect-plang-js`): what you wrote, what is red and why, what in the plan didn't hold.
