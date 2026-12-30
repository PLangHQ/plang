# Stage 2 of webserver: a server that answers

For everyone in the chain: coder, builder, codeanalyzer and security. Nothing is merged after it, and docs isn't in it.

**Read first:** `start.md` beside this file, whole. The coder's first step is to copy it over `test/plan/webserver/start.md`, which is older. The decisions are in `../summary.md`, with Ingi's words; its table "Replaced decisions" says what no longer holds. What tests what: `brief-tests-2.md` beside this file (its table's numbers are the rows below) and `.bot/webserver/test-designer/test-plan.md`. The rules are `CLAUDE.md` and `Documentation/v0.2/obp-patterns.md`.

It is built in two runs, each reviewed before the next. **This is run 1.** Run 2 has its heading at the end, so it's known what stands on this. Build only run 1.

## Run 1: the server, its addresses, and a request's app

A server starts, answers a GET by running a goal, and stops. What the goal writes with `write out` goes out as a text or json. No events, no body, no cookies, no status of one's own yet.

### Coder

**In the core,** each with Ingi's yes (68). Re-pin `surface_golden.txt` with that number, and only the lines these make:

1. **A request is a thing an app is made from,** a third beside the code and an actor (`app/origin/`). It answers who the user is, where the output goes, how long the app lives (the server's life, never the starting actor's: doubt 6) and which cache a request's checks use. The rest it answers as the server's app does. A page's own `cache for …` stays the request's own until stage 7 (row 42).
2. **`%!user%`** (`os/system/shortcut/user.goal`), and **`identity`, a member of the actor that can't be written.** Nobody can be known in this stage, so it's empty for every request.
3. **`%Identity%` is the caller's, in a goal run as System too:** empty in a request, never the app's own. `%MyIdentity%` stays the app's.
4. **A setting a sub app hasn't got is its maker's,** also one made while it runs. What a sub app sets is its own.

`developer` comes in stage 3. A member beyond these comes to me first.

**Beside the core, from stage 1's reports:**

5. `goal/list/this.cs`: a goal that is held asks the disk at most once a second whether it changed (78). That is a call's rule, in `Find`: a call less than a second after the disk was last asked about the goal, by a load or by a call, answers the held one. A load asks every time, as now. So of the tests in `LoaderAsksTests`, only `AHeldGoalCalledByItsName_AsksOneStatAndReadsNothing` moves: right after a load it asks nothing. One whose `.goal` is there and whose `.pr` is gone is refused as not built (79). In the same file, the small ones from the codeanalyzer's v2: `held` and `read` as names, `Remove` finding its row by a walk where there is an index by `.pr`, a goal read again going last in the list.
6. `event/on/this.cs`, the refusal of a name that is no event: it names what was asked for. Its fixed example made the builder bind before every step.
7. `PlangConsole/Program.cs`: SIGTERM is taken as Ctrl+C is (91).

**The server** (`app/module/webserver/`, "The parts" in the plan):

8. `webserver.start` and `webserver.stop`. The server is one of the starting actor's tasks (doubt 6). It has an app of its own, where the `on start` goal runs and which holds its settings; each request's app is made over that one. `port 0` takes a free port, and `%server.port%` says which. With no `host` it listens on this machine's own address only. `Microsoft.AspNetCore.App` comes back to `PLang.csproj`, and only the file behind `[Code]` knows it. An app that starts no server must not pay for it: say what a root app's birth costs before and after.
9. The settings `request.size`, `request.timeout` and `stop.wait`. Only `stop.wait` does anything in this run.
10. **One `path`,** made once from what came in. The route, `%!user.path%` and (in run 2) the event ask that same one.
11. `route.add` and `route.remove`, and what "Addresses" in the plan says: the most exact one wins, a number that isn't one is a 404, another method is a 405, a value has a plain name of its own (80), an address that is one variable whole is what it holds (77). `route.static`'s list takes a variable among its addresses too; the action itself stays `NotBuiltYet`.
12. **What is refused from the first request on:** anything but GET and HEAD on a route that doesn't say `no signature` is a 401, its body unread and no app made (84). A route that says it takes the request, without its body until run 2. What stands in `X-Signature` is not looked at and makes nobody known.
13. **An error says its status and nothing else** to the visitor in this run, and the whole error is on the `error` channel.

**Rows that are green after it:** 2, 4 to 17, 18 (route and setting), 25, 27, 28, 41 (a variable), 43 to 48.

**The plang tests that are green after it,** once the builder has built them: `RoutesAreThereFirst`, `OnStartFails`, `ThePortIsTaken`, `NobodyAnswers`, `WhileItRuns`, `FromAPage`, `NoServer`, `ANumberInThePath`, `TheExactOneWins`, `TheSameAddress`, `AnotherMethod`, `NoRoute`, `FromAVariable`, `APostIsSigned`.

**The tests:** a stub (`Assert.Fail`) keeps its name and its comment, and you write its body so that it checks everything the comment says. None is removed, renamed or made weaker. If a comment is wrong, ask. The stubs of run 2 stay red, and are listed as that.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

### Builder

- Build the 14 plang tests above. A step that comes out wrong: read the whole prompt before you add a sentence.
- Measure what couldn't be measured in stage 1, three times each, live: the steps that read `%!user.path…%` and `%!user.identity%`, and `set user as developer` (its set, not what it does). `port 0` and `%server.port%` too.
- `/system/webserver/RequireSignature` and what stage 1 taught stay as they are.

### Codeanalyzer

The files the run touched, whole. In particular:

- the request as an origin: does it answer only what differs, and does any place ask "is this a request"?
- where the server's life, a request app's life and the starting actor's meet, and what is left behind when each ends
- the one `path`: does anything else read the address as it came in?
- the bench for a birth, a request and held memory, now with ASP.NET in the package

### Security

Your own points from stage 1, as they are built: F2 (names in the path), F3 (nobody is nobody), F6 (a goal whose `.pr` is gone), F7 (a POST without a signature). And:

- send it addresses as raw lines on a socket, and try to reach a goal by one the route list doesn't show
- a setting of the maker's that a request's app now reads: can a page show one that is sensitive, and can a page's own set reach the server's
- what a stranger can make it hold: connections that send nothing, headers that never end

### Throwaway apps

In `/workspace/plang/scratch/`. Stand outside a folder when you delete it, and delete built apps there before a full test run: `NoBuiltGoalIsRefused` finds their `.pr` files.

### Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. The chain stops, and I answer.

Ask, and don't build, when it would need a member on the locked core that isn't among the four, or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.

## Run 2, after this one is reviewed

What comes in and what goes out: `%!user.data%`, `.cookie`, `.header`, `.ip`; the size and the time; `write out` of a file and of each kind, at once; status, header, cookie (an action of its own, 90) and redirect; `before request` and `after request`, for all and for a pattern; the visitor's number and the thrown message. Rows 1, 3, 18 (event), 19 to 24, 26, 29 to 40, 41 (`LoadUser`) and 42, and the other 16 plang tests. It gets its own brief.
