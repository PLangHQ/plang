# webserver, builder

**Version:** v7, stage 6: on the internet (`architect/plan/brief-stage-6.md`, "Builder"). Stage 4 is v5 and v6,
stage 2 is v2 to v4.

**What this is.** Plang answers on the web, and can now stand on the internet: https, one address, proxies, other
websites' pages, safety headers. The builder's part is the `.pr` files of the stage's four plang tests and
measuring the new sentences.

**What was done** (`v7/result.md`)

- The four tests built, right on the first pass.
- The `start webserver` with host, certificate and key, and the `proxy`, `origin` and `http.port` settings:
  3 of 3, live.
- The plan's tests: 43 of 43. No teaching changed.

**Open**

- `test/.data` and `os/.data` don't verify here; tests are built in a throwaway app and copied.
- In the backlog from stage 4: `cache 1 year` can't build (a duration knows no year).

**Example**

```plang
- set %!webserver.setting.proxy% = ["10.0.0.1", "10.0.0.0/8"]
→ variable.set(Name=%!webserver.setting.proxy%, Value=["10.0.0.1", "10.0.0.0/8"])
```

**After codeanalyzer v14** (FAIL on `54298e8e9`, fixed by the coder in `5c23a0868`): nothing for the builder; C# only.
The coder's gate on `5c23a0868` has plang 689 pass, 1 skipped, none stale.

**Next:** codeanalyzer again, then security.
