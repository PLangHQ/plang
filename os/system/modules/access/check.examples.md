Step text: `check access to write /data/report.csv`
Formal: `access.check(Path="/data/report.csv", Verb="write")`

Step text: `check if we can read %file%, on error call NoAccess`
Formal: `access.check(Path=%file%, Verb="read")` — the `on error call …` is a separate on.error clause, not a property here.
