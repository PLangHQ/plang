# security — schema

**Version:** v5. **FAIL**, at 247fcba78.

**What this is:** the `schema` branch gives types made from json schema files. Security answers the architect's narrow
questions; the full pass comes when stage 2 is built.

**What was done**
- v1: `sensitive` values used as their mask. Taken up on the `sensitive` branch.
- v2: which types may be a field. Decision 31.
- v3: values chosen to share a hash in `uniqueItems`. Decisions 65, 66.
- v4: a sender naming a plang type in json; a sent goal ran. Decision 126.
- v5: the fix (e80ec117d) holds: plain json names no type.

**Open**
- High: a json file nobody opened, saved or sent as plang, comes back a `file` whose path the sender chose (`v5/result.md`).
- A plang answer signed by another app names any type. Left as decided; Ingi's, in the backlog.

**The pattern**
```
{"path": "private-notes.txt"}      / a .json file, never looked into
- save %upload% to "kept.plang"    / kept as a `file` row around the sender's object
```

**Next:** coder fixes v5's hole, security re-runs it. After stage 2, the full pass against the plan's last two "What must
hold" points.
