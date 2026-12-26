# security — schema

**Version:** v10. **FAIL** on a finding older than the branch (the permission gate). Stages 1 to 7 passed at 316063c7a.

**What this is:** types made from `*.schema.json` files and an llm step that answers in one; then, asked by the architect,
a map of what can open the permission gate.

**Open**
- HIGH (12): the gate takes an ok from events around `permission.check` and `permission.request`. `v10/result.md`.
- Medium (10): `%!data%` held the model's raw reply; mended by 197, not yet run again.
- Low (9): a contrived schema costs 55 KB an object.

**The pattern**
```
on.event(permission.check, before) -> goal that runs on.cancel     read, write, delete, execute: all open, nobody asked
```

**Next:** run 197 again with stage 8; run v10's cases again when the gate is mended.
