# own-names — the architect's log

The plan is `plan/start.md`.

| # | Decision | Who |
|---|---|---|
| 1 | A small branch before `option-read`: a sender's properties never answer for plang, and a property written on a text or a number is kept | Ingi, 2026-12-28: "Ok" |
| 2 | What plang says comes first, and the properties answer only where it has no answer. No list of names, and no key refused when it arrives: `size` is a fact on a file and an ordinary property elsewhere | the architect, 2026-12-28 |
| 3 | A `set` on a name plang answers is refused | the architect, 2026-12-28 |
| 4 | A `!` property counts as a change, so it drops the signature | the architect, 2026-12-28, on the codeanalyzer's question |
| 5 | A write opens the variable's own value first, as any use does | shown to Ingi 2026-12-28, in the branch he said "Ok" to |
| 6 | The class's own properties are read first, then the dict. So a member of Data that holds nothing leaves the name to `properties`, and `%result!error%` goes on being what a program wrote as an error; it isn't renamed. `!signature` alone is never read from `properties` | Ingi, 2026-12-28: "I think it should read the class properties first then the dict", on the architect's question whether a class name should never be read from the dict |
