# webserver, builder

**Version:** v5, stage 4: files (`architect/plan/brief-stage-4.md`, "Builder"). Stage 2 is v2 to v4.

**What this is.** Plang answers on the web with the app's own files (`add static route`), and a goal can guard
them. The builder's part is the `.pr` files of the seven new plang tests and measuring the new words.

**What was done** (`v5/result.md`)

- Six of the seven tests built. Five pass; `NeverAGoal` is red.
- `write out file`, several addresses and `cache 30 days`: 3 of 3. `cache 1 year`: 0 of 3.
- One teaching sentence: a route's browser time is no `on.cache` (`decider.json`); pin moved.
- The plan's tests: 37 of 39 (one red, one stale).

**Open: a question for the architect** (`v5/verdict.json`)

- `cache 1 year` can't be built, so `Cache` has no `.pr`.
- `NeverAGoal` saves into `.data`, which nobody may write.
- `test/.data` and `os/.data` don't verify here; tests are built in a throwaway app and copied.

**Example**

```plang
- add static route "/logo/*", "/brand/**", cache 30 days, to %server%
→ route.static(Path=["/logo/*", "/brand/**"], Cache="30d", Webserver=%server%)
```

**Next:** the architect's answer, then codeanalyzer and security.
