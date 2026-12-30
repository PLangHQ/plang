# Review of v2

- **auditor: FAIL**, one finding: the `long` kind refuses text with white space around the number (`"42\n"`), which it read before this branch. A text branch meant for json also serves values held as text (`format/value/reader`).
- **tester, codeanalyzer, security:** pass; their test gaps are not blocking.
