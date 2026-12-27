# 225 holds

Run on 2016161fa:

- `not`^54, ^44, ^34 with a value 58 deep and a `sensitive` field: refused, nothing saved, the secret not shown.
- `as`, a plain write, a parted write (part applying and not), `list.add` with `not`^54 (58, 64, 70 deep), `not`^61 and
  `oneOf`^28 (60-61 deep): each refused and caught by `on error`, no value in the error.
- A whole run of each took 2-10 s with start-up on a loaded machine; no refusal stood out as slow.
- Catches read (`type/this.cs:395`, `item/this.cs:923`, `list/this.cs:536`, and the schema ones): each answers the error
  or is no part of a check. None goes on as if the value fit.

A nit: a parted write too deep now says "it isn't a dict", where a refusal by a rule names the schema.

My `if` shape in the last run was malformed (refused at build); the `if` in the parted schema did run.
