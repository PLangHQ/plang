Step text: `give permission to %identity% to read /data/*, write to %permission%`
Formal: `permission.give(Identity=%identity%, Path="/data/*", Verbs=["read"])`

Step text: `give %app.identity% read and write permission on /notes`
Formal: `permission.give(Identity=%app.identity%, Path="/notes", Verbs=["read", "write"])`

Step text: `give permission to %identity% to run /bin/tool for 1 day`
Formal: `permission.give(Identity=%identity%, Path="/bin/tool", Verbs=["execute"], Expires="1d")`

Step text: `give %identity% permission to read %path% for this run only`
Formal: `permission.give(Identity=%identity%, Path=%path%, Verbs=["read"], Run=true)`
