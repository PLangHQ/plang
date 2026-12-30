# webserver stage 2, run 1: codeanalyzer plan

Judged commit: `cb3df2a4b`. Diff from `daa6c732f`.

1. Read the brief, the plan, coder and builder reports.
2. Read the touched production files; OBP passes, simplification, readability, behaviour, root cause, deletion test.
3. Probe edges with a throwaway C# test (deleted after).
4. Read the built `.pr` of the 14 plang tests against their steps.
5. Bench: build, birth, request, with the 300 s rests (the diff touches what a request app holds). Sweep and
   `plang --test` are left to the coder's and builder's gate.
