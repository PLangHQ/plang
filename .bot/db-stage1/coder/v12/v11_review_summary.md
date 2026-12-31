# What the review of v11 said (codeanalyzer v10, fail)

- **A.** `Setup/Setup.goal` never ran on Linux and nothing said so: `goal.IsSetup` ignores case, and Setup's `Find` asked the disk for two spellings.
- **B.** `insert or ignore` on a row that is there answered a new id that no row has.
- **C.** Names: `isBuilt`, `asker`, `there`, `given`, `said`, the class `held`; `Begin` and `End` with two meanings each in `handle`; `ToString()` for a value's text.
- For the architect, not for me: the root app's bytes, two lists in one select, and `create`'s warning that may be lost.
