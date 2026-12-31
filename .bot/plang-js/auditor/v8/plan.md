# auditor v8: plang.js stage 2a

1. Upstream check: codeanalyzer v7, security v2, tester v8 (done, all on the same code).
2. Diff `ea88a144d..HEAD` (stage 2a), read `js/plang` whole.
3. Seams: what plang.js expects against what plang's C# writes and reads (element, call, error, html, signature).
4. Re-check security finding 3 and the tester's two major holes.
5. Build and run the plang.js tests; verdict.
