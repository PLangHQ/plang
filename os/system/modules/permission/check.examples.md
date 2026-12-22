Step text: `check permission to write /data/report.csv`
Formal: `permission.check(Path="/data/report.csv", Verb="write")`

Step text: `check if we have permission to read %file%, on error call NoPermission`
Formal: `permission.check(Path=%file%, Verb="read")` — the `on error call …` is a separate on.error clause, not a property here.
