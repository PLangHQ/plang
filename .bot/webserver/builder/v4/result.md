# webserver, builder v4: stage 2 run 2, the rest

- `response/redirect/FromAGuard` built, right on the first pass; its `.pr` is the builder's, built in a
  throwaway app at the same path and copied unedited.
- The plan's tests (`plang --test --test.list=plan/webserver`): **32 of 32**, 0 stale. `OnlyANumber` and
  `AsWhatItIs` pass as they stood (`.pr` unchanged).
- The redirect's teaching is one description line and one example; neither says the goal goes on. Unchanged.
- `start.goal`'s index has no `.pr`, so there was nothing of it to build.
- Keys: saved anew (the last throwaway app was deleted). The first run ended in `MissingLlmKey` as expected;
  the second also needed `--app.setting.create=true`, since the first had left no app.
- Not run: `./dev.sh full` and the whole `plang --test`. This adds one `.pr`, and the coder's gate on
  `b295ffe5f` stands for the rest.
