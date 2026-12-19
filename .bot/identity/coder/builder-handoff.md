# Builder handoff — identity, stage 9 (decisions 126, 129)

The `access` module is now `permission`. The step texts moved with it, and each goal needs a rebuild; read the `.pr` after building.

## Goals to rebuild
- `test/plan/identity/module/permission/CheckPermission.test.goal` (moved from `module/access/CheckAccess.test.goal`)
  - `check permission to '//etc/hostname' for write, on error call Refused` → `permission.check(Path="//etc/hostname", Verb="write")`
  - Its old `.build/checkaccess.test.pr` moved into the new folder with it; the rebuild writes `checkpermission.test.pr`. Remove the old one only if the builder leaves it orphaned.
- `test/plan/identity/start.goal`: the step `call /plan/identity/module/permission/CheckPermission` (comments reworded).

## Actions (renamed module)
- `permission.give(Identity, Path, Verbs?, Expires?)`: "give permission to %identity% to read /data/*". `Session` is gone.
- `permission.check(Path, Verb)`: "check permission to write /data/report.csv".

Teaching: `os/system/modules/permission/*.md`. The decider fixture `pick_golden.json` is re-pinned.

(The stage 3 handoff, for the `app` module, is in git history.)
