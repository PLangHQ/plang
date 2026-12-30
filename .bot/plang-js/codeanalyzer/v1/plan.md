# codeanalyzer v1: plang-js stage 1

Judged commit: 81280d25d. Parent: runtime2 bd90c71a3. One review, whole diff.

1. Read all of js/plang, plang.js.targets, the C# changes (cdp, number long/decimal), dev.sh, the csproj imports.
2. Compare each TS part with the C# it mirrors (reader, writer, signature, number, identity, store).
3. OBP rules and shape smells, simplification, readability, behaviour, root cause, deletion test.
4. Probe suspected behaviour in the browser with a throwaway test (reverted).
5. Locked surface: added non-private members.
