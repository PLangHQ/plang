Step text: `give access to %identity% to read /data/*, write to %access%`
Formal: `access.give(Identity=%identity%, Path="/data/*", Verbs=["read"])`

Step text: `give %app.identity% read and write access to //home/me/notes for this run`
Formal: `access.give(Identity=%app.identity%, Path="//home/me/notes", Verbs=["read", "write"], Session=true)`

Step text: `give access to %identity% to run /bin/tool for 1 day`
Formal: `access.give(Identity=%identity%, Path="/bin/tool", Verbs=["execute"], Expires="1d")`
