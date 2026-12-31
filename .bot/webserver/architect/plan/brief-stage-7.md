# Stage 7 of webserver: long running

For the coder, the builder, codeanalyzer and security. Stage 6 is through (3741d1fd5). Stage 3 waits for the signature branch and stage 5 for Ingi, so this one goes first (137). Nothing is merged into runtime2 after it, and docs isn't in it.

**Read first:** `start.md` beside this file, whole; the coder copies it over `test/plan/webserver/start.md` first. The decisions are in `../summary.md`: 132 to 151 are new, "How 39 is met", "How 41 is met" and "How 42 is met" are the design, and where they differ from a number, the number holds. The table "Stage 6 is through" has the rulings. The rows below are in `brief-tests-7.md`, and the test designer has written tests for 109 to 138 (9f5a202ac5).

## Coder

**First, each a commit of its own:**

1. **Runtime2,** if it has moved since 7df3d8fa0. Where the two disagree about what the code should do, ask.
2. **What stage 6 left:** 132 to 135 (rows 135 to 138); an IPv6 server's name in `ToString` and `IsNamed`; the array in `IsKept`; the line that is in both `proxy` and `origin`.

**Then:**

3. **The setup goal again** (138 to 140, 145, 148, 149, rows 109 to 119, 139 and 143). A request takes its setup once, as it arrives, and asks it for everything from then on: today `Respond` and `Run` each ask `Webserver.App` and `Webserver.Route` anew, which is right only while there is one. The server's app is what a setup makes: its events, its settings and the routes the setup added. A new setup is a new such app, made ready beside the old one and put in its place in one go, so nothing is taken off one by one, and a request sees one or the other, whole. The old one goes when the last request that began with it has ended. Which goals ran in the setup, the setup's own app knows. A route added on the running server is the server's, not the setup's.
4. **The numbers** (41, 42, 143, 144, 150, rows 120 to 128 and 144 to 146): `type/metric`. A route counts itself, and the server its goals; no static class. A request costs a few additions. A clock is handed in, so a test can move it.
5. **How many at once** (35, 141, 146, 147, rows 129 to 134 and 140 to 142): a turn is a thing a request holds, and gives back however it ends. The turns are the server's, never a setup's. What a request sends is read before it waits, up to the server's `request.size`; the goal still gets it all through the one body it has today.
6. **The load test** (142), as a mode of `Tools/Bench`, `web`: a server in a process of its own, asked over http and https by another with 1, 16, 64 and 256 at a time. What is asked: a goal that writes a text; one that reads a file and renders a page with it; a POST of 10 kb json; a file of 10 kb. It says for each: answers a second, p50, p95, p99, and the server's highest memory. Then 10,000 connections that are open and silent, and what they hold. It isn't in `run.sh`'s ordinary run; its rows have a table of their own in `record.md`, with the machine named.
   Set `request.concurrent` by it: the number past which more at once gives no more answers a second and only makes each slower. Say in the summary how you read it.

If it needs a member on the locked core, internal ones on `app`, `goal.list`, `actor` and `event` too, stop and ask.

**The tests** are stubs in `SetupAgainTests`, `MetricTests`, `ConcurrentTests` and `InternetRulingTests`, so you write each body to check everything its comment says. None is removed, renamed or made weaker; if a comment is wrong, ask. Rows 139 to 146 were ruled after them, so you write those tests too, and see each red before its code.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

## Builder

- Build the three new plang tests.
- Three times each, live: `set %!webserver.setting.request.concurrent% = 100`; `set %p95% = %!webserver.metric.hour.p95%`; `set %count% = %!webserver.route["/product/%id%"].metric.day.count%`; `write out %server.metric.hour%`. In the third, `%id%` belongs to the route's name and is no variable of the step's. If it can't be written so that both the builder and the run take it, stop and ask: it's what the developer writes.
- A step that comes out wrong: read the whole prompt before you add a sentence.

## Codeanalyzer

The files the stage touched, whole. In particular: is there a moment when a request can see a part of a new setup; who owns the old app until it goes; is anything counted or held for each request that isn't given back when it throws. The bench for a birth and a request against your last row, held memory with its rests, and the load test once more, beside the coder's.

## Security

- Between two setups: can a request reach a page past its guard, or with the old settings and the new routes?
- What can a visitor make the server hold or do again and again: turns, those who wait, numbers, setups? One I leave open on purpose: a visitor who takes a long page slowly holds its turn, for the request's time at most. Say how large a page has to be for that, and how bad it is.
- Who can read the numbers, and do they tell a visitor anything?
- F22, F23 and F24: closed, as ruled?

F15 (`cancel it` with a step after it) and F20 (a guard that only sets a status) wait for Ingi.

## How much

About three hours for the whole chain. Break code to see a test fail only where a silent failure would really hurt: here, rows 112, 113, 132, 134, 139 and 141. If a round starts to find only small things, say so in the verdict and pass it with a list: what is small goes with the next stage's coder.

## Questions

`verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. The chain stops, and I answer. Anything smaller you settle, and say so in your summary.
