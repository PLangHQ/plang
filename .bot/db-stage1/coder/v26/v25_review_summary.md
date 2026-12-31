# What was said of v25

**codeanalyzer v25: FAIL, small.** v24's findings are fixed.
- **1, blocking:** a step on a database that was closed allocates 213 KB, 180 before: the four places are looked at twice, once
  for each of the two connections. My summary gave the time of a reopen and not its bytes.
- **2, small:** that the program's own database was there is kept twice (`_closed` and `IsAgain`), and `|| IsAgain` is dead.
  `_witness` is named for its role.
