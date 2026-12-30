# What was said of v27

- **codeanalyzer v27, security v12: PASS.** Security has one low, 14, for the architect: two programs on one folder, and the file replaced
  alone. What the other program wrote in the new file is lost when plang empties the old journal.
- **tester v27: FAIL, tests alone.** The code does what the plan says; two parts of it could go and no test would notice:
  - point 15: a goal called in parallel on another actor is on `data`. The test there calls it without `in parallel`, and is green without
    the guard.
  - point 24: a step under a setup that names the database being set up.
