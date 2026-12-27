# security — permission-gate

**Version:** v1, at cfc2f2c5d. FAIL.

**What this is:** the branch stops an app's own events from turning the permission gate's no into a yes.

**Done:** read the gate, file verbs, disk, permission provider; probes with a maker and a sub app. See `v1/result.md`.

**Open:** High — a link moved after the gate judged it and before the verb opens it (copy, list, delete run). Fix with the
coder: the verb acts on the judged place. Next: re-run the swap on the mend, plus write and the program/database doors.

**The pattern:**
```
before permission.check starts, call Swap    / Swap moves the app's own link
copy file 'd/way.txt' to 'got.txt'           / judged: open/, copied: private/
```
