# webserver, builder

**Version:** v3, stage 2 run 2 (`architect/plan/brief-stage-2-run-2.md`, "Builder").

**What this is.** Plang answers on the web: what a visitor sends, the answer's status, headers, cookies and
redirect, what a visitor is told of an error, and goals before and after a request. The builder's part is the
`.pr` files of run 2's plang tests, the teaching, and measuring the new words.

**What was done** (`v3/result.md`)

- 17 tests built (the 16 with no `.pr`, and `ANumberInThePath`).
- The cookie, status, header, redirect and three event steps: 3 of 3.
- Two steps built wrong and are taught: `write out file "terms.pdf"` (built as a save that emptied the file)
  and `… request.timeout% = 1 second`.
- `AfterRequest` and `QueryAndBody` reworded: they built right and failed when run.
- The plan's tests: 29 of 31.

**Open: a question for the architect** (`v3/verdict.json`)

- `%error.id%` isn't readable in plang, though the plan says the visitor's number is it (`OnlyANumber` red).
- `contains` on a received html page answers false (`AsWhatItIs` red).
- `test/.data` and `os/.data` still don't verify here; built in a throwaway app and copied.

**Example**

```plang
- write out file "terms.pdf"
→ file.read(Path="terms.pdf"); output.write(Data=%!data%)
```

**Changes:** teaching wording only (`decider.json`, four `os/system/modules` files); no C#.
**Next:** the coder for the two reds, then codeanalyzer.
