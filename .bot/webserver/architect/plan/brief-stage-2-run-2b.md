# Stage 2 of webserver, run 2, the rest of it

For the coder, the builder, codeanalyzer and security. The builder's question on 757e383f5 is answered here. The brief for the whole run is `brief-stage-2-run-2.md` beside this file and still holds; where the two differ, this one does. The rulings are in `../summary.md`, "Stage 2, run 2" (decisions 103 to 105). `start.md` has changed in three places: copy it over `test/plan/webserver/start.md` first.

This is a small run. It is four fixes, not a new pass over the module.

## Coder

1. **A redirect ends the request's goal** (103). No step after it runs, not in the goal that called it either. In a `before request` the page's goal never starts. The answer is the 302 alone. `after request` runs, and reads 302 as the status.
   - Today the goal goes on, and by reading, the page's goal after a guard's redirect sends its page as the 302's body. See that red first, with a plain client that doesn't follow redirects: the body is empty, and what the page's goal would have done isn't done.
   - `goal.return` and `on.cancel` already have what stops a goal and what stops an event. Use what is there.
   - A plang test beside `ToLogin`: a guard before `/admin/**` sends the visitor to `/login`, and the page's goal, which saves a file, never ran. Add it to `test/plan/webserver/start.goal` with its comment.
2. **A received page contains its text** (104). `code` answers `contains` itself, as `text` does: whatever the case, and an empty needle as `text` has it. Look at `equals`, `starts with`, `ends with` and `is empty` on a received page in the same test, against a text. If one of them answers something a developer wouldn't expect, fix it if it's the same kind of fix, else tell me. Its row in `EveryTypeTests`.
3. **`%error.id%` can be read** (105), as `message` and `key` are. If a golden or a decider pin moves, pin it again and say which.
4. **What a header's and a cookie's name may be** is one rule written in two places (`answer.Refused`, `cookie.Refused`). One place; each keeps its own message.

If one of these needs a new member on the locked core, stop and ask.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name. `ATimeoutsDeadline_IsTakenOff_AfterTheSleepItWasFor`: leave it. If it is red again, say so.

## Builder

- Build the new test, and `start.goal`'s index if it is built.
- `OnlyANumber` and `AsWhatItIs` as they stand: no rewording. Both should be green.
- Is the redirect's teaching still true? It mustn't say that the goal goes on.
- The plan's tests, all of them, once, with their count.

## Codeanalyzer and security

The whole of run 2 is yours, not only this rest: 918a8baab to the tip. Your points are in `brief-stage-2-run-2.md`. And:

- **Codeanalyzer:** the coder's own choices are ruled in the log's table, so don't raise them again unless the code does something else.
- **Security:** is there a way left for a page's goal to run, or for anything to be written, after a guard has redirected, thrown or cancelled? And `%error.id%`: does knowing the number give a visitor anything?

Runtime2 has a fix this branch doesn't have yet (c37cb067b: a `variable` that comes from outside is never read). It is merged in before the next stage. Don't report what it closes.

## How long

An hour of coding at most. If it looks like more, stop and tell me what is in the way.

## Questions

As before: `verdict.json` with the status `question`, and I answer.
