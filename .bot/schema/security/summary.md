# security — schema

**Version:** v4. **FAIL** (one critical open), at 4755e88b4.

**What this is:** the `schema` branch gives types made from json schema files. Security answers the architect's narrow
questions; the full pass comes when stage 2 is built.

**What was done**
- v1: `sensitive` values used as their mask. Taken up on the `sensitive` branch.
- v2: which types may be a field. Taken as decision 31 (the schema's own closed list).
- v3: values chosen to share a hash in `uniqueItems`. Taken as decisions 65 and 66.
- v4: a sender naming a plang type inside json. **Open, critical:** a sent goal runs on `call %form.a%`; a sent
  `variable` or `file` row sends the program's variables and files. Plain json is decision 123; a plang answer signed by
  another needs a closed list of types too (`v4/result.md`, with rows for tests).

**The pattern**
```
{"a": {"type": {"name": "goal"}, "value": {"name": "x", "step": [ … ]}}}
- call %form.a%        / runs the sender's steps
```

**Next:** after 123 is built, run the rows of `v4/result.md` again. After stage 2, the full pass against the plan's last
two "What must hold" points.
