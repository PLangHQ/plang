# codeanalyzer: last-answer

**Version:** v1

**What this is:** `%!data%` becomes the last data given to the goal you're in. Plan: `.bot/last-answer/architect/plan/start.md`.

**Verdict: PASS** on what has been read. `Tools/Bench` is still owed.

- Stage 1 finding 1 (options built for events that read nothing): closed by decision 25. A before event costs 176 bytes
  over an after event; a run with no event is unchanged.
- 830daee19 finding (the decider asked about a key with no state): closed by 0079408e8, which removes the question
  (decision 31). Templates and confirm pin are as before; `IsImplied` stays and only stops the "invented text" refusal.
- ac465ae7c (a timeout left an attempt unrecorded): closed by bd48e5c9b, whose two tests go red without the line.
- 4848e80b6 (decision 30): clean. A goal sent off from inside a waited event still reads late, which stays (an unwaited
  call reads through to its caller's stack, confirmed by Ingi; 30 covers what plang hands over). `set %e% = %!event%`
  stays live, accepted.

**Code example** (what `[Implied]` does now):

    if (p.Type?.Name != "text" || p.Value is null || a.Module[a.Name]?.Property[p.Name] is { IsImplied: true }) continue;

**Done:** `v1/suite-cost.md`, `v1/report.md` (stages 1, 2), `v1/stage3.md`, `v1/slow-tests.md`, `v1/allow.md`,
`v1/goal-frame.md`, `v1/options.md`, `v1/record.md`.

**Still to do**
- `Tools/Bench`, on the architect's word that the builder's runs are over and the machine is quiet, with a note in
  `Tools/Bench/record.md` that the C# sweep now runs with server GC.
- Not reviewed by me: 9191e669b (rebuilt `.pr`s), the docs commit 8da21f1d1, the test designer's later tests.
- `Documentation/v0.2/io-channels.md:242` (`%message%`) is on docs' list.
