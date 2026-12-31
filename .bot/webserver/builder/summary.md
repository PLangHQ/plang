# webserver, builder

**Version:** v4, stage 2 run 2, the rest (`architect/plan/brief-stage-2-run-2b.md`). The whole run is v3 and v4.

**What this is.** Plang answers on the web: what a visitor sends, the answer's status, headers, cookies and
redirect, what a visitor is told of an error, and goals before and after a request. The builder's part is the
`.pr` files of run 2's plang tests, the teaching, and measuring the new words.

**What was done**

- v3: 17 tests built; the cookie, status, header, redirect and event steps 3 of 3; two wrong builds taught
  (`write out file "terms.pdf"`, `… request.timeout% = 1 second`); two test goals reworded.
- v3's question (`%error.id%`, `contains` on a received page) is answered and fixed by the coder.
- v4: `FromAGuard` built, right on the first pass. No teaching changed.
- The plan's tests: 32 of 32.

**Open**

- `test/.data` and `os/.data` don't verify here; tests are built in a throwaway app and copied.

**Example**

```plang
- before request to /admin/**, call Guard
→ on.event(Event=%!webserver.request["/admin/**"].on.start%, When="before", Action=goal.call(Name="Guard"))
```

**After codeanalyzer v6** (FAIL on `bcad7ca0c`, fixed by the coder in `3966e7fe2`): nothing for the builder. The
review calls the builder's part fine, and the fixes changed no action, option, teaching, plang test or `.pr`.
Nothing built or run here; the coder's gate on `3966e7fe2` has plang 598 pass, 1 skipped, none stale.

**After codeanalyzer v7** (FAIL on `e43450d3e`, fixed by the coder in `e5ff727ea`): again nothing for the builder;
two C# fixes, no teaching, plang test or `.pr` changed. The coder's gate on `e5ff727ea` has plang 598 pass,
1 skipped, none stale.

**After codeanalyzer v8** (FAIL on `165d23d67`, fixed by the coder in `9f97602dd`): again nothing for the builder;
one C# fix and its tests. The coder's gate on `9f97602dd` has plang 598 pass, 1 skipped, none stale.

**Next:** codeanalyzer again, then security.
