# permission-gate — docs

**Version:** v1.

**What this is:** an app could open the permission gate for itself through events. The branch closes that, makes the disk take only the place the gate judged, and tidies what the sweep found (listing, `give`, overwrite).

**What was done:** the docs for it; files and the CHANGELOG are in `v1/result.md`. CLAUDE.md proposal v2 applied. The merge waits for the architect (the auditor first).

**Example:**

```plang
- list files in //data recursive, write to %files%
- write out "not looked in: %files!skipped%"
```

**Open:** a `save` writes into the file rather than replacing it, unlike the brief's wording; the pages follow the code. One module page test can't pass as root.
