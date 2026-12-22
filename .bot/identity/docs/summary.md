# identity — docs

**Version:** v16.

**What this is:** each app answers for itself in a tree of apps: its own key, only the System signs, and access to a path is a permission signed by the app the path is in.

**What was done:** user docs (`docs/modules/permission.md` new; `doc/` trust pages, settings; `docs/modules/` identity, signing, callback, llm), developer docs (`Documentation/v0.2/filesystem-permission.md` rewritten), `CLAUDE.md`. Details in `v16/result.md`.

**Next:** when the architect sends the last hash, merge it into `runtime2` with a merge commit, check `git diff` against `identity` is empty, push, report the merge commit. Stop if `runtime2` moved from 4fb4d5043 or anything conflicts. Leave the branch.

**Example:**

```plang
- check permission to write //var/data/report.csv
- sign %config%, expires in 30 days, write to %signed%
- save %signed% to 'config.plang'
```
