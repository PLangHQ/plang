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

**Next:** codeanalyzer (with the bench) and security, on the whole of run 2.
