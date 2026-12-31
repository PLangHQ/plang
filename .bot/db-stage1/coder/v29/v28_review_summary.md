# v28's review

- **Tester (fail):** `ManyWhoComeFirst_SetItUpOnce(2)` is red 16 to 30 times in 100: two root apps in one process each count
  row ids from 0, with the same number for the process, so rows made in one millisecond get one id. Real programs have it too, when
  their numbers are the same modulo 1,024.
- **Tester, small:** no `[Timeout]` on `DatabaseMovedTests` that can hang; `if (_isMoved) throw` in `Take` has no test.
- **Codeanalyzer (pass):** the moved-link tests are for Linux and don't say so.
- **Security (pass):** low 14, two programs on one folder or a `cp`: nothing is built, the docs will say it.
