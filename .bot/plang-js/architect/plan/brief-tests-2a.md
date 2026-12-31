# Brief: test designer, plang.js stage 2a

Read `../plan.md`, `../stage-2a-page.md`, `test-coverage-2a.md`; `../summary.md` for a decision's words.

**Do:** the tests for stage 2a, red today, beside stage 1's in `PLang.Tests/Wire/js/plang/`, on its harness. The stand-in server writes its answers with plang's own serializer. plang tests wait for 2b. Production code is not yours.

**Read first:** `webserver`'s plan of a signed request (`git show origin/webserver:.bot/webserver/architect/plan/start.md`, "What a signed request is").

**Keep it small:** one test for a behaviour. Break code only where a silent failure would really hurt. A full test run used to take under 5 minutes; if yours makes it much longer, say why.

**Send me** (`ph-architect-plang-js`): what you wrote, what is red and why, what in the plan didn't hold.
