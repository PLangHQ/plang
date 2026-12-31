# Brief: coder, plang.js stage 3a

Read `../plan.md`, `../stage-3a-server.md`, `test-coverage-3a.md`; `../summary.md` (38 to 42) for Ingi's words. Then the tests in `PLang.Tests/Wire/js/plang/` (ElementTests, EventTests, NavigateTests, BeforeAfterTests, and one each in GoalTests and ShowTests; 18 of 2a's moved to `element`).

**Do:** what stage 3a lists, in `js/plang/`, until the 47 red are green. No server code, no C# production change.

## Settled
- The test designer's choices 1 to 5 stand: `on.click` on any element; `app.type.error.on.show.before/after`, handed the error; an event's `when`; `show` undoes `hidden` and the element's own `display:none`, not a stylesheet's; `focus` and `scroll` of many take one; an error on nothing names the selector.
- The depth limit of goal calls from answers: 16.
- A `navigate` with no address arrives as `"value": null` with its type, and must stay a `navigate`: a null value of a type is still of that type (read how C# does it, `data/reader/this.cs` and `type`, before changing `Type.read`).
- One place decides what an element does with a verb; errors and askers stay as 2a left them.

## OBP and names
As `brief-coder.md`: a type is one folder that reads, writes and shows itself; nothing asks what kind a Data is; the first asker loads it; C# wins on a name. TypeScript strict, no external library, nothing built committed.

## Gate
`./dev.sh full` on the last commit, counts and reds by name. No `.pr` by hand.

## For the reviewers
Judge this stage's change and what it touches. Break code only where a silent failure would really hurt; a step that runs long says why.

## Report
What you built; names that differ; what is red and why; what in the plan didn't hold.
