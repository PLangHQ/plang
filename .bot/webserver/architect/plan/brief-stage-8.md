# Stage 8 of webserver: how far up a step ends

For the coder, the builder, codeanalyzer and security. Stage 7 is through (31d5ef2a20). Small, and most of it is every event's, not the server's. Nothing is merged into runtime2 after it, and docs isn't in it.

**Read first:** `brief-tests-8.md` beside this file (the table of what each step ends, and rows 147 to 167), and decisions 153 to 156 and 163 in `../summary.md`. The tests are pushed (e9d469f92f). The test designer is writing stage 5's tests on this branch while you work: reds under `Pages` are stage 5's, not yours.

## Coder

1. **One mechanism** (153). `return`, `end goal`, `cancel it` and `redirect` differ only in how far up they end. By reading: `response.redirect` is already a return of all levels (`ReturnDepth = int.MaxValue`); `on.cancel` sets only `Handled`, which `ShouldExit` doesn't stop at, so a cancel is lost when a step follows it (security, F15); `event/on/before.cs` drops a return that goes past the event's goal, `after.cs` keeps it. `cancel it` is a return up to the frame that holds the event (`frame.Event` in `event/call/this.cs`). `goal/this.cs` skips `frame.Leave` when a before answers in the goal's place, so see that a level isn't lost there. No new member: if it needs one on the locked core, stop and ask.
2. **A guard's status** (154). A `before request` that ends with 400 or more ends the request. A second guard doesn't start after a first that said 403, and a redirect inside an inner event still ends the whole request.
3. **The five web file types** (155): one `[Format]` line each. `.vtt` has a `[Format]` without a mime today. This approves the golden.
4. **Slow uploads** (163): bodies still arriving under a turn hold at most half of `request.concurrent`, rounded down, at least 1.

**Settled for you:**

- `cancel it` with no event running is an error, 400, also in an `on error` clause: nothing in the app's own goals uses it to swallow an error.
- A guard that says `set response status 403` and then `cancel it` answers 403, and the page doesn't run.
- A goal started `in parallel` is inside no event, so `cancel it` there is the same error.
- Only `before request` ends on a status. A `before goal` or `before action` guard stops with `cancel it`.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

## Builder

- Build the five new plang tests.
- `end goal`, `end goal and 1 level up`, `end goal and previous`, `return %x%, 2 levels up`: each builds to `goal.return` with the right levels, three times each, live. A teaching edit re-runs the decider fixtures and page goldens. A step that comes out wrong: read the whole prompt before you add a sentence.

## Codeanalyzer

The files the stage touched, whole. In particular: is there now one place that counts levels down; does anything still ask `Handled` where the level says it.

## Security

- Is there a way past a guard: by where the `cancel it` or `return` stands, by a loop, an `if`, an `on error` goal, or two guards?
- F15, F20 and F25: closed, as ruled?

## How much

About two hours for the whole chain. Break code to see a test fail only where a silent failure would really hurt: rows 147, 156, 159 and 165. If a round starts to find only small things, say so and pass it with a list.

## Questions

`verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. The chain stops, and I answer. Anything smaller you settle, and say so in your summary.

## After the builder's question (16:21Z), settled

**Coder, first:**

1. **"N levels up" counts the goals above the one you're in** (165, Ingi: "0 is the goal we are in (default), 1 = end this goal and the above in the stack"). So `goal.return`'s `Depth` is the number the step writes: 0, the default, ends this goal; `end goal and previous` and `end goal and 1 level up` are 1; `return %total%, 2 levels up` ends three goals. This replaces "`end goal and previous` → 2" and row 155 to 157's counting. The tests, the teaching's words (`os/system/modules/goal/return.*.md`) and every `.goal` that writes a depth turn with it.
2. **An event may hold `cancel it` as its action** (166): `before request "/admin/**", cancel it` is refused by the build's agreement check today, which lets only `goal.call` be held (`goal/step/pick/list/this.cs`). `on.cancel` goes beside it.
3. **What a `cancel it` gives is stored as it is** (167): `read 'real.txt', write to %content%` with a `before` that says `cancel it, value = "instead"` leaves `%content%` the text, not turned into a `file`. No new member on the locked core; if it needs one, stop and ask.
4. `on.cancel`'s `Value` may be left out, as its comment says, so it is marked so.

**Builder, then:** the sentences again, `end goal and 1 level up` and `before request "/admin/**", cancel it` too, and `LevelsUp` rebuilt.

## After the coder's question (17:16Z), settled

**(a), with the name `Level`** (169). Coder: it is built that way, so only check the gate's reds are the ones the rebuild closes. Builder: rebuild the 61 `.pr` files, the llm asked only about the steps that return; read each rebuilt `goal.return` against its step (none may gain or lose a level), then the sentences of the section above, and `LevelsUp`. Codeanalyzer: after the rebuild, `./dev.sh full` and `plang --test` are green but for what was red before this stage.
