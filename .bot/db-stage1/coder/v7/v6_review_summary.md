# The codeanalyzer on v6 (db0804d65): fail

- **Blocks:** 1. text from a UTF-16 database comes back garbled. 2. a kept statement holds the last row it gave.
- **Doesn't:** 3. rows kept twice after a change. 4. a long text allocates three times its length. 5. the summary's claim
  that a waiting writer gives up after 5 s. 6. `--debug` reads a whole table. 7. four names. 8. `list`'s old summary.
