# equal-and-empty 2B — building the rest of the goals that assert

Waits for Ingi's yes. Nothing below is started.

## Scope
493 goals under `test/` hold an `assert` step (module 179, app 92, channel 2, plan 220), less the 21 already built.
About $0.55 (writer only) and 1.5 hours of building, one goal at a time.

## Before the first build
- Run the whole suite once: what fails or is stale today is written down, so it isn't taken for the rebuild's.
- A goal with no `.pr`, or one kept old on purpose, is listed and left as it is.

## Order
`test/module`, then `test/app`, `test/channel`, `test/plan`; folder by folder, about 25 goals a batch.

## One batch
1. Build each goal with `--build.setting.cache=skip`.
2. Hold the old `.pr` (from git) and the new one together, step by step, by a script that isn't kept:
   - an assert step: the old action, put through the plan's table, must be the new `assert.compare`
     (same Left, Operator, Right, Message);
   - any other step: the same actions with the same values (order of properties and how a type is spelled aside).
   Every step that differs is read by eye.
3. Run the batch's folders.
4. A row per goal in `Tools/Build/record.md`; commit and push the batch.

## Stop, commit nothing of that batch, and write to the architect
- a goal that doesn't build (`StepBroken`, or no `.pr`);
- a wrong claim that passes (an assert that says something other than its step);
- another step that now does something else;
- a test that asks the LLM something new (its step changed).

A first answer the build refuses and gets right on the retry is no stop; it is counted.

## After
The two lines in `decider.state.template` / `decider2.template` that leave out assert's old actions go when the ten do.
