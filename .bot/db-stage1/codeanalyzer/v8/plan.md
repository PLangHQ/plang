# codeanalyzer v8: the tests added after tester v7

Diff `75ab9b1e3..55f75d782`: tests and `record.md` only.

1. Read each changed test.
2. Run the Sql classes and `TableTypeTests`.
3. Break the code under each new test, see it go red (announced, reverted).
4. No bench: the diff touches no measured part.
