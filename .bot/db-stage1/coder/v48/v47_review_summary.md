# What codeanalyzer said of v47 (its v43, FAIL)

The guard holds, and no way round it was found. Two small things in the module `db`:

1. Whether a row is replaced was worked out for every row that goes, also where no event guards an update: 56 bytes a row.
2. A statement hands out the dictionary of its tables, and the caller keeps the rule that each is asked for once (older, c9a4a33c1).
