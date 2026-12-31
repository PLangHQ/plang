# webserver, builder

**Version:** v2, stage 2 run 1 (`architect/plan/brief-stage-2.md`, "Builder").

**What this is.** Plang now answers on the web: a server starts, answers a GET by running a goal, and stops. The builder's part is the `.pr` files of run 1's plang tests, and the words that couldn't be measured before.

**What was done** (`v2/result.md`)

- The 14 tests of run 1 are built (`test/plan/webserver/**/.build/`), right on the first pass, and all pass.
- The `%!user…%` steps, `set user as developer`, `port 0` and `%server.port%`: 3 of 3.
- One teaching line: `any free port` is `port 0` (it built with no port).
- `./dev.sh full` on `e149d8559`: the coder's 70 reds and no other; plang 580 pass, 16 stale (run 2's), 1 skipped.
- Stage 1's teaching is as it was (`v1/result.md`).

**Open**

- `test/.data` and `os/.data` don't verify here, so nothing can be built in them; built in a throwaway app at the same paths and copied.
- `select …` still has no database module.
- Run 2: 16 tests to build, after its brief.

**Example**

```plang
- start webserver, port 0, on start call ConfigureNumbered, write to %server%
→ webserver.start(Port=0, OnStart=goal.call(Name="ConfigureNumbered")); variable.set(Name=%server%, Value=%!data%)
```

**After the codeanalyzer's review of run 1** (FAIL, on `cb3df2a4b`): the builder had nothing to fix, and no teaching changed. The coder added one plang test, `OnStartIsGiven`, built with the builder; its `.pr` passes `address=%page%` as the step says. A missing space in `start.goal`'s next comment is put back. Nothing built or run again here: the coder's gate on `8fd7c8844` has the same 70 reds, plang 581 pass, 16 stale.

**After round 2 of that review** (FAIL, on `d984eb0b1`): two small C# findings, fixed by the coder in `c8c116565`; nothing for the builder. No teaching, plang test or `.pr` changed.

**Next:** codeanalyzer again, then security.
