# last-answer

The plan: `plan/start.md`, the tests: `plan/test.md`. Cut from runtime2 fd2306a4c (`permission-gate` merged).

| Stage | Status |
|---|---|
| 1, a `%!data%` of its own | tests |
| 2, a write never waits for itself | tests |
| 3, the build's checks | tests |
| What `permission-gate` left | tests |

## Decisions

| # | Decision | From |
|---|---|---|
| 1 | **`%!data%` is the last data given to the goal you're in: first what came in, then each answer.** An event doesn't change the program's | Ingi, 2026-12-26 (`schema` 203); 2026-12-27: "Yes on !data" |
| 2 | **A channel's goal gets its message as `%!data%`, and `%message%` goes** | Ingi, 2026-12-28: "I think we should change the channel message to !data" |
| 3 | **Before an action, `%!data%` is all the action's properties** | Ingi, 2026-12-28: "it should be all the properties for the action" |
| 4 | **Every action's answer overwrites `%!data%`, a set's too.** A goal that needs what came in more than once keeps it first, `set %file% = %!data%`. Dropped: a set that leaves it alone (the architect's), and only an action that isn't void changing it | Ingi, 2026-12-28: "we can't do only void, so all !data is overwritten each time" |
| 5 | **What came in is bound as a call's parameters are:** each property settled where the step is, none opened. So `Value=%!data%` is the program's last answer there, never the properties themselves | the architect, 2026-12-28 |
| 6 | **Before a goal, `%!data%` is all the data sent to it,** a dict of what it was called with; empty when nothing was. Before a step, where nothing is sent, it's the step (the architect's) | Ingi, 2026-12-28: "Yes, it should contain all the data that is being sent" |
| 7 | **The build refuses a calculation nobody uses the answer of, and the writer is asked again.** Actions that only answer carry a mark that says so. Talked over and dropped: the action updating its variable itself, and the build adding the set, since `add %tax% to %total%` and `add %price% and %tax%` build the same and only the words tell them apart | Ingi, 2026-12-28: "Yes", to building it and to the mark |
| 8 | **On the test designer's first run:** a goal called with nothing has an empty dict in `%!data%`, so it's a dict each time; `%where%` goes with `%message%`, since the error says its goal and step; a run saved in an event's goal is tested through a real event; a file written to a channel is held whole today, so streaming it isn't this branch's, only that it gets no worse | the architect, 2026-12-28 |
| 9 | **On the plang rows' first run:** 24 and 25 stop for good in a real run and pass under `plang --test`, since a test's output takes the whole text first and holds nothing while the value is read. That is the order the real stream gets in stage 2, so the two are alike then, and test mode isn't changed. 24's C# test holds it; 25 has the same cause, and the tester runs its app once for real at the end. No step can append to a file (the plan's own example did): asked of Ingi, and what such a step builds as today is probed | the test designer's run; the architect, 2026-12-28 |
| 10 | **The mark of 7 is `[Calculation]`,** asked as `IsCalculation` on the catalog's action, which a question answers yes to as well. .NET's `Pure` is dropped by the compiler, so it can't serve. The surface golden is re-pinned with decision 7 | the coder's proposal, under Ingi's yes (7); the name told to him 2026-12-28 |
| 11 | **A key the words don't write is asked of the decider,** as a number is. Not the coder's two ways: a status's standard reason would take `NotFound` on a plain `on error call X` too, which then stops catching the other errors with nothing said; a list of keys is a new thing on the core. Rows 33 and 34 say so now | the architect, 2026-12-28 |
| 12 | **An action's properties are made by the first event that asks for them,** a program's event, and never for a C# event such as debug's. The codeanalyzer's review of stage 1 (7f781e519): `Given` made them for each bound event, 6 to 22 KB an action, and read values in a debug run that must read none. They come from `SnapshotParams` as now: a door of its own beside it would be a second one, on a locked interface. No member for the frame with `!data` at five places either | the codeanalyzer; the architect, 2026-12-28 |
| 13 | **How it's asked:** `before.Start` is handed what makes the Data, and only an event that reads it calls it. No virtual on `item`. (`before.Start` is on the locked surface, which the architect missed; the new argument waits for Ingi's yes, asked 2026-12-28, and isn't committed before it.) **An action still reads its options itself, after its before events,** as it does today: a variable the event's goal sets is seen by the action. So `%GUID%` or `%Now%` in an option can differ between what the event was shown and what the action runs with; the docs say so. One read for both would take the first away | the coder's proposal; the architect, 2026-12-28, told to Ingi |
| 14 | **On the review of the build checks (5de2d58ed):** `%!data%` first is refused in an indented block as in a one-line one, since they are two ways to write the same thing (the architect had told the coder to leave it). A calculation whose next step has no code yet is asked again beside that step, in the same retry, so no step breaks for a reason the writer never saw | the codeanalyzer; the architect, 2026-12-28 |
| 15 | **Security's one finding (b01c05b64, medium, read and not run) questions 13.** A before event used as a check (`before each http.request, call OnlyMyServers`) judges what it was shown, and the action then reads its options again, so an app it covers can change the variable in between. A file is safe, since the path is judged again where it is used. The gap is older than this branch (`%!event.item%`), and `%!data%` invites it. The architect now holds that the action runs with what a program's event was shown; the price is that a variable the event's goal sets no longer reaches that action. Asked of Ingi 2026-12-28, and 13 stands until the answer | plang-security; the architect |
| 16 | **Four more callers belong to stage 1:** an llm step's validator, its goal on a tool call, a tool the model calls, and a request's goal for each chunk and for progress. The architect's table missed them; the auditor found them by reading. The rule is the plan's own: a goal that something other than a step calls has a `%!data%` of its own, first what it is handed. Their other names stay | plang-auditor; the architect, 2026-12-28 |
| 17 | **A goal's own frame keeps `!data`, so nothing a goal answers lands in its caller's.** The cause behind 16: each caller had to remember a frame, the plan's table named four of them, and the auditor and the coder found eight more. `Keeper` is already asked of each frame, and the goal's answers for this one name; a behaviour, no new member. A caller still hands its goal what comes first. **`%chunk%` and `%progress%` stay in the program's variables** (16 said they'd leave): about ten tests read them after the request, and it's a matter of its own, in the backlog. The template's `callGoal` and plang's own browser goals are handed nothing and need only the frame | the architect, by reading; the coder's list, 2026-12-28 |

### Replaced decisions

| What | By | Now |
|---|---|---|
