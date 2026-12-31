# db-stage1, codeanalyzer v16: re-review of run 5 after v15

1. Read the diff e5c9b41e2..cee4f4780 (coder a1e3c65b8) with the touched files whole, five passes.
2. Check each of v15's five findings is closed; the builder's v10 claim (nothing to build).
3. Bench the db parts (the new row's id now goes through View.Send, unmeasured by the coder).
