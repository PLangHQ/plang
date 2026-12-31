# v17: stage 7, long running

From `brief-stage-7.md`, on 25ab92f4b. runtime2 hasn't moved since 7df3d8fa0, so there is nothing to merge. The baseline
is v16's gate on 5c23a0868 (one C# red, `ATeachingFileThatCantBeRead_…`) and the test designer's stubs, all red.

Each part is a commit of its own, its tests red first.

1. **What stage 6 left** (132 to 135; an IPv6 server's name; the list in `IsKept`; `proxy` and `origin` read alike).
2. **The setup again.** `type/setup` is one run of the `on start` goal and all it made: the app it ran in (events,
   settings), its routes, and the goals that ran in it. The server holds one. A request holds the one it came to, from its
   birth to its end, and the last holder's release ends it. A new one is made beside it and put in its place in one write.
   - Which goals ran: a C# event on the setup's own actors (`event.code`, as the test runner has), taken off when the
     goal is done. No new member in the core.
   - Whether one changed: the goal list it came from loads it again (`goal.list.Load`), and another goal is a change.
   - What the call was given: its variables' values kept at the start in a context of their own.
   - A route added on the running server is in the server's own list, asked before the setup's.
3. **The numbers.** `type/metric`: counts in slots of time and of length, one for each route and one for the server. The
   clock is a `TimeProvider`.
4. **How many at once.** `type/turn`: the server's turns, and the one a request holds. What is sent is read ahead in the
   request's one body before the turn is waited for.
5. **The load test**, `web` in `Tools/Bench`, and `request.concurrent` from it.

Patterns: one question, one answer, on the element (a route counts itself); a birth fact (a request's setup); a type for
each concept (setup, turn, metric), no flags.
