# codeanalyzer v21: db-stage1 run 7, the answer to v20

1. Diff `9c685925a..10df24512`; `source/list`, `code/Sqlite.cs`, `goal/setup/`, `source/` read whole.
2. Each of v20's findings: is it fixed, and what does the fix break? Probes in a throwaway C# test.
3. Bench `db` and `request` on HEAD; `data` steps A B A B against run 6 (`34c4702d1`).
4. Report, verdict, summary.
