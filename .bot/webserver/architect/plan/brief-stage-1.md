# Stage 1 of webserver: words and doubts

For everyone in the chain: coder, builder, codeanalyzer and security. No server is built in this stage. It answers two questions before anything stands on them: does the builder understand the new steps, and does plang do what the plan takes for granted. Nothing is merged, and docs isn't in it.

**Read first:** `start.md` beside this file, whole. The decisions are in `../summary.md`, with Ingi's words; its table "Replaced decisions" says what no longer holds. The rules are `CLAUDE.md` and `Documentation/v0.2/obp-patterns.md`.

## Coder

**1. The plan's place.** Copy `start.md` and `start.goal` to `test/plan/webserver/`. The copies here stay for now.

**2. The actions, without what they do.** Each step under "What the developer sees" needs its action, with its options, its return type and its teaching (`os/system/modules/<module>/`), so the builder has something to choose. `Start` answers an error, key `NotBuiltYet`, 501. No ASP.NET, no `csproj` change.

My suggestion for where each one lives. It's settled by what the builder gets right, so say so if you see a better way:

| Step | Formal |
|---|---|
| `start webserver, host plang.is, port 443, certificate "…", key "…", on start call ConfigureWebserver, write to %plang%` | `webserver.start` |
| `stop webserver %plang%` | `webserver.stop` |
| `require signature` | `webserver.require`; in an event, see 7 below |
| `add route "/product/%id%(number)", call /product/Show`, with `POST`, `max 20 mb`, `timeout 5 min`, `no signature`, `to %plang%`, `to webserver plang.is` | `route.add` |
| `add static route "/robots.txt", "/css/**"`, with `cache 30 days` | `route.static` |
| `remove route "/summer" from %plang%` | `route.remove` |
| `set response status 201`, `set response header "X" to "y"`, `set cookie "theme" to "dark", expires in 30 days` | `response.set` |
| `redirect to "/login"` | `response.redirect` |
| `before request, call LoadUser`, `after request, call SaveRequest` | `on.event` on `%!webserver.request.on.start%` |
| `before request to /order/**, /admin/**, …` | `on.event` on `%!webserver.request["/order/**"].on.start%`, one for each path |
| `set layout "/ui/layout.html"` | `variable.set` of `%!ui.setting.layout%` |
| `set %!webserver.setting.request.size% = 16 kb` | `variable.set` |
| `set user as developer` | `variable.set` of `%!user.developer%` |

A flag is false by default and named for the words that turn it on. The types a step names (`webserver`) are the module's own, and hold nothing yet.

**3. The seven doubts,** "To be tried first" in `start.md`. For each: what you ran, what happened, and what it means for the plan. By running, never by reading. A server isn't needed: a sub app over the same folder (`run app`) stands for the request's app.

- **1** (`%user%`, set by an event's goal, is there in the goal that runs after) decides the most. Try it as the plan has it: the event bound in the maker's app, taken in by the sub app, its goal setting the variable.
- **2** (a called goal stays old). If it does: the test red first, then the fix in `goal/list/this.cs`. It adds no member. Ask the disk no more often than `birth-cost` left it for a goal held already; say what it costs. If it doesn't, keep the test.
- **4**: also whether a program can write over `%!user.identity%`, and what `%Identity%` says then.
- **6**: which of the two you'd do, and why: the server as one of the starting actor's tasks (`app/this.cs`, `Settle`), or something else.
- **7**: `/system/webserver/RequireSignature.goal` as `start.md` says. Whether the writer can be taught to write that call for the words `require signature` is the builder's part.

The other tests you write to find out needn't stay. Say which did.

**Leave:** the six additions to the locked core (decision 68). They come in stages 2 and 3, and nothing here needs them for good. If a doubt can't be tried without one, try it, say so, and take it out again.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name. `start.goal`'s tests aren't written yet, so they aren't among the reds.

## Builder

**Measure the words.** Every step in the table above, each option by itself and those that come together, as they stand in `start.md`. Three times each, live. In your report, a row for each: the step, what it should be, what came, how many of three.

- Then the same steps said in another way, as somebody who hasn't read the docs would (`start a web server on port 8080`, `when a request comes to /order, …`, `return status 201`).
- The ones I doubt: `set response …` and `set cookie …` going to `variable.set`; `add route` going to `list.add`; `on start call …` read as an event; two paths in one `before request to`; `%id%(number)` read as a variable that isn't there; `set error channel as SaveError` still right with the new modules beside it.
- A step that comes out wrong: read the whole prompt first, say what was wrong in it, then teach. Two actions told apart by their examples use the same variable name in both.
- That what built right before still does: the fixtures the teaching rule in `CLAUDE.md` names, re-pinned where they move, the difference read.
- **The words aren't changed to make them build.** If they can't be taught, that's a question.

## Codeanalyzer

- The new files, whole: the options and their names, the teaching, each action in the module it belongs to.
- The fix from doubt 2, if there was one: its path, and what it asks the disk.
- Whether what the coder found about 1, 3, 4, 6 and 7 follows from what was run.

## Security

- The answers to 1, 4 and 6, read as somebody who sends requests: can anything that comes from outside end up as who somebody is.
- What "What must hold" and "What a signed request is" in `start.md` are missing. This is the time to say it, before stage 2 is written. The hole in `read https://…` and the 5 minutes are there already.

## Throwaway apps

In `/workspace/plang/scratch/`. Stand outside a folder when you delete it, and delete built apps there before a full test run: `NoBuiltGoalIsRefused` finds their `.pr` files.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. The chain stops, and I answer.

Ask, and don't build, when it would need a member on the locked core that isn't one of the six, when a step's words can't be made to build, or when a doubt turns out against the plan. Anything smaller you settle, and say so in your summary.
