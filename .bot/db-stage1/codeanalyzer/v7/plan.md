# codeanalyzer v7: the coder's fixes to v6 (run 2 of stage 1)

Diff `54075658a..75ab9b1e3` (code `42b6bb0f9`).

1. Read each touched method whole; check the two blocking fixes and the six others.
2. Bench: `db`, `birth`, `request`, against the rows of v6 and run 1.
3. Take each fix back and see its test go red (announced, reverted).
4. Report, verdict, commit, push.
