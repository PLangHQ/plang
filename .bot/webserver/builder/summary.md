# webserver, builder

**Version:** v9, stage 8: how far up a step ends (`architect/plan/brief-stage-8.md`, "Builder"). Stage 7 is v8, stage 6
v7, stage 4 v5 and v6, stage 2 v2 to v4.

**Status: question** (`v9/verdict.json`).

**What this is.** `return`, `end goal` and `cancel it` end one goal or several. The builder's part is that the sentences
build, and the `.pr` files of the stage's five plang tests.

**What was done** (`v9/result.md`)

- `end goal` and `end goal and previous` did not build. Teaching added (`decider.json`, `goal/return.*.md`), pins
  re-run, `pick_golden.json` re-pinned.
- The five tests are built. 4 pass; `BeforeAStep` is red.
- `plan/webserver`: 50 pass, 1 fail, 10 stale (stage 5's).

**Open, all C#** (details in `v9/result.md`)

1. `end goal and 1 level up` is refused: the check wants the step's `1` in the code, and `Depth=2` has none.
2. `before request …, cancel it` (no goal) is refused: only a held `goal.call` is let through.
3. `BeforeAStep`: a `read 'x', write to %y%` sets `%y%` as a `file`, so `cancel it`'s text can't go in.

**Example**

```plang
- end goal and previous
→ goal.return(Depth=2)
```

**Next:** architect answers, then coder; the builder rebuilds what a change moves.
