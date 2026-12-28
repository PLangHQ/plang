# The builder's two keys: first run with the real keys

2026-12-28, branch `planghost-builder`, app root `test/`, after `./dev.sh build`.

## Results

| Command | Ended with |
|---|---|
| 1. `typesafe_api_key` | `MissingLlmKey` (401), as described |
| 2. `openai_api_key` | success (`Saved CheckKeys`) |
| 3. check without a key | **failed**: `HttpError` (400), "Unknown model: gpt-6-luna", at `system/builder/BuildGoal/Decide.goal:22` (`llm.decider`) |

The third was run twice with the same result. `.data` was ignored by git.

## The failure

Both keys were fetched and accepted, but a build in this app root now stops at the decider.

Likely cause, from reading the code (not proven by an experiment, and `data.sqlite` was not read):

- An action option the step does not set falls back to the module's saved row (`PLang/app/actor/setting/this.cs:116-136`).
- Saving the OpenAI key saves `llm.setting`, which also stores `Model` = `gpt-6-luna` (`PLang/app/module/llm/setting/this.cs:41`).
- `llm.decider` has a `Model` option too (default `jev-latest`, `decider.cs:31`), so it would take the llm's model and send it to TypeSafe.
- It fits the order of events: in command 2 the decider ran before the OpenAI key was asked for and saved.

If so, any app root whose llm key is saved by these steps cannot build. It is production C#, so it goes to the architect. `test/.data` still holds the saved rows.

## Where the instructions differed

1. **A hook blocks the key commands as written.** It rejects a Bash command holding `sed` that names a `.goal` file ("sed/perl/python/awk/tee against production source"). I used `2>&1 | grep -v 'sk-'` in place of the `sed`, which drops any line holding a key or part of one. Nothing else in the commands changed.
2. **The check without a key does not succeed**, as above.
3. `test/` is already an app, so `--app.setting.create=true` was not needed.
4. The builds that got through print about 250 `build.unreached` warnings for other goals under `test/`, so the output is large.

`test/CheckKeys.goal` and `test/.build/checkkeys.pr` are removed. No tracked file in `.build` changed.
