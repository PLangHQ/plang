# security — schema

**Version:** v7. **FAIL**, at e1eff7661 (stages 1 to 5).

**What this is:** the `schema` branch gives types made from json schema files. A value can be checked against one, keeps
it, and comes back of it from plang's store and a snapshot.

**What was done**
- v1: `sensitive` values used as their mask. Taken up on the `sensitive` branch.
- v2: which types may be a field (31). v3: shared hashes in `uniqueItems` (65, 66).
- v4, v5: a sender naming a plang type in json. Fixed here (126, e80ec117d); the rest moved to `from-outside` (132).
- v6: a sensitive field and the llm's `schema`, by reading (168, 178).
- v7: the full pass, run (179). Kept values, schemas claimed by another app, check errors and large data held.

**Open**
- High: a schema that asks about itself with `if` stack-overflows on data two levels deep (`v7/result.md`, F1; 180).

**The pattern**
```
"if": {"properties": {"n": {"$ref": "#/$defs/a"}}}, "then": {}     inside the schema named a
{"f": {"n": {"n": {}}}}                                             the process exits -6
```

**Next:** coder fixes F1 (180); re-run `v7/result.md`'s repros (both files, and the list asked inside its items).
Then stages 6, 7 and the event on a type once the codeanalyzer has passed them.
