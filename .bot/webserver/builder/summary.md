# webserver, builder

**Version:** v6, stage 4: files (`architect/plan/brief-stage-4.md`, "Builder"). Stage 2 is v2 to v4.

**What this is.** Plang answers on the web with the app's own files (`add static route`), and a goal can guard
them. The builder's part is the `.pr` files of the seven new plang tests and measuring the new words.

**What was done**

- v5: six of the seven tests built; `write out file`, several addresses and `cache 30 days` 3 of 3;
  `cache 1 year` 0 of 3 (a duration knows no year; in the backlog). One teaching sentence: a route's browser
  time is no `on.cache`.
- v6: the question is answered. `Cache` says `cache 365 days`, `NeverAGoal` no longer writes into `.data`.
  Both built; all seven are in.
- The plan's tests: 39 of 39.

**Open**

- `test/.data` and `os/.data` don't verify here; tests are built in a throwaway app and copied.

**Example**

```plang
- add static route "/logo/*", "/brand/**", cache 30 days, to %server%
→ route.static(Path=["/logo/*", "/brand/**"], Cache="30d", Webserver=%server%)
```

**After codeanalyzer v10** (FAIL on `07f65271f`, fixed by the coder in `fa6d3453f`): nothing for the builder; C# only,
no action, option, teaching or `.goal` changed. The coder's gate on `fa6d3453f` has plang 639 pass, 1 skipped, none
stale.

**After security v4** (FAIL on `ee5d9e613`, F19, fixed by the coder in `e262f45ec`; codeanalyzer v11 passed): nothing
for the builder; C# only. The coder's gate on `e262f45ec` has plang 639 pass, 1 skipped, none stale.

**After codeanalyzer v12** (FAIL on `4daf2a6e1`, fixed by the coder in `0e0b9a8b1`): nothing for the builder; C# only.
The coder's gate on `0e0b9a8b1` has plang 639 pass, 1 skipped, none stale.

**Next:** codeanalyzer and security again.
