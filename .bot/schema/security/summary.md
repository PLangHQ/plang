# security — schema

**Version:** v14 (225 re-run). v13: depth round, name filter 222. v12 was efa1d2ff0. v11 was at 476ebbd22. Stages 1 to 8 are reviewed. `verdict.json` says fail only for the permission gate (12), older
than the branch, which gets its own branch after `schema`.

**What this is:** types made from `*.schema.json` files, an llm step that answers in one, and a build that knows a
schema's fields.

**Done in v11:** 197 holds (`%!data%` no longer the model's reply); no secret in a build's message; a schema file outside
the app is asked for.

**Open**
- HIGH (12): the permission gate (`v10/result.md`).
- Medium (13): 1000 chained `$ref`s overflow the stack (`schema/serializer/Reader`).
- Medium (16): a too-deep value is taken by a parted write (`v13/result.md`); mended by 225, re-run in v14.
- Low (14): a schema file's name goes raw into the builder's prompt (`v12/result.md`).
- Low (15): a listing follows links out; names reach the model.
- Low (9): a contrived schema costs 55 KB an object.

**The pattern**
```
{"$defs": {"a0": {"$ref": "#/$defs/a1"}, …}, "$ref": "#/$defs/a0"}     ends the process at about 1000
```

**Next:** 13 with the coder; look at 213, 216 and the builder's line with the app's schema names when in.
