# Brief: coder, plang.js stage 2a

Read `../plan.md`, `../stage-2a-page.md`, `test-coverage-2a.md`; `../summary.md` for a decision's words. Then the tests: `PLang.Tests/Wire/js/plang/` (SendTests, ShowTests, GoalTests, FailureTests; `Site.cs` is the stand-in, its doc comment the names they stand on).

**Do:** what stage 2a lists, in `js/plang/`, until the 28 are green. No server code, no C# production change.

## Settled
- The entry script is `js/plang/app/start.ts`; it sets `window.app`.
- The cap on one line of an answer: 16 MiB.
- The contract: `plang request <METHOD> <absolute url>`, made in one place.
- A send signs a copy: the caller's Data keeps its own signature or none.
- Errors also go to `console.error`.
- Goal-call form and `on.click` have no test. Build `on.click` only if it falls out of how elements hold events; else leave it and say so.

## OBP and names
As stage 1's brief (`brief-coder.md`): a type is one folder that reads, writes and shows itself; nothing asks what kind a Data is; the first asker loads it; **C# wins** on a name (read `PLang/app` first, change `Site.cs`'s names and say so). TypeScript strict, no external library, nothing built committed.

## For the tester
Break code only where a silent failure would really hurt. A full test run used to take under 5 minutes; a step that takes much longer says why.

## Gate
`./dev.sh full` on the last commit, with counts and reds by name. No `.pr` by hand.

## Report
What you built; names that differ; what is red and why; what in the plan didn't hold.
