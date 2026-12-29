# codeanalyzer v1: option-read part 1 (d26355f4e..3bc7b6274)

The one review of part 1. Every touched file read whole.

1. First pass: whose decision is each if / is / flag (patterns 2, 12).
2. OBP rules and shape smells; locked-core additions with Ingi's yes.
3. Simplification, readability, behaviour: every read of an option, every caller of Given/Value/Held/Fail.
4. The architect's two questions, each answered by a run.
5. Deletion test: the new tests seen red without the change they stand for.
6. Bench: birth and request parts, branch and d26355f4e (BENCH_SKIP="build sweep ptest").
