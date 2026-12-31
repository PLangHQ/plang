# webserver, builder

**Version:** v8, stage 7: long running (`architect/plan/brief-stage-7.md`, "Builder"). Stage 6 is v7, stage 4 is v5
and v6, stage 2 is v2 to v4.

**What this is.** A server that stays up: it counts what it answered and how long it took, and limits how many
requests run at once. The builder's part is the `.pr` files of the stage's three plang tests and measuring the four
new sentences.

**What was done** (`v8/result.md`)

- The three tests built on the first pass and copied into `test/plan/webserver/module/webserver/{metric,setting}/`.
- The four sentences: 3 of 3 each, live. `%!webserver.route["/product/%id%"]…` builds and runs: the `%id%` is the
  route's name, not the step's variable.
- The plan's tests: 46 of 46, three runs. No teaching changed.

**Open**

- `test/.data` and `os/.data` don't verify here; tests are built in a throwaway app and copied.
- In the backlog from stage 4: `cache 1 year` can't build (a duration knows no year).

**Example**

```plang
- set %count% = %!webserver.route["/product/%id%"].metric.day.count%
→ variable.set(Name=%count%, Value=%!webserver.route["/product/%id%"].metric.day.count%)
```

**After codeanalyzer v16** (FAIL on `5878df1170`, fixed by the coder in `c6c2738bfc`): nothing for the builder; C#
only, and nothing under `os/` or `test/` changed. The coder's gate on `c6c2738bfc` has plang 692 pass, 1 skipped, none
stale.

**Next:** codeanalyzer again.
