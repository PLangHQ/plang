# codeanalyzer: last-answer

**Version:** v1

**What this is:** `%!data%` becomes the last data given to the goal you're in. Plan: `.bot/last-answer/architect/plan/start.md`.

**Verdict: FAIL** (coder).
- `v1/record.md`, ac465ae7c: a timeout's throw leaves an attempt with nothing recorded (one-line fix).
- `v1/record.md`, 4848e80b6 (decision 30): clean; a goal sent off from inside a waited event still reads late, which stays (the
  architect: an unwaited call reads through to its caller's stack, confirmed by Ingi; 30 covers what plang hands over).

`v1/options.md` (the state template is with the builder, and the architect may drop the question instead):
- 830daee19: `os/system/builder/llm/templates/confirm.state.template` has no `Text` section, so for a key question alone
  the decider is sent an empty state (rendered: 0 characters). No test renders a `Text` question.
- Minor, 5fd89412a: `set %e% = %!event%` keeps the options live.
- For the architect: a before event that isn't waited for reads the program's later values.

Stage 1 finding 1 (the options built for events that read nothing) is closed by decision 25: a before event costs 176
bytes over an after event, and a run with no event is unchanged.

**Code example** (the gap): the question template has the kind, the state template hasn't.

    confirm.template:        {%- when "Number", "Text" -%}
    confirm.state.template:  {%- when "Number" -%}   {%- assign hasNumber = true -%}

**Done:** `v1/suite-cost.md`, `v1/report.md` (stages 1, 2), `v1/stage3.md`, `v1/slow-tests.md`, `v1/allow.md`,
`v1/goal-frame.md`, `v1/options.md`.

**Still to do**
- Read the fix for `v1/options.md` finding 1; 9191e669b, 22db4f36d and rows 62-73 are not reviewed by me.
- `v1/allow.md`'s `IsKept` follow-ups are done; `Documentation/v0.2/io-channels.md:242` (`%message%`) is on docs' list.
- At the branch's end: `Tools/Bench`, with a note in `Tools/Bench/record.md` that the C# sweep now runs with server GC.
