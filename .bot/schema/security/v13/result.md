# The depth round — one medium (a way round 221), one low (the name filter)

The process never ended in any case run here.

## Medium: a value too deep to check is taken by a write through a schema with parts (run)

- `node.schema.json`: `next` is `not`^54 of `$ref node`; `s` is `format: sensitive`.
- `parted.schema.json`: `k`, `f: node`, and `if k == "a" then { f: node }`.
- `set %x% = {} as parted.schema.json`, then `set %x.f% = %b.f%` (58 deep, wrong at the bottom).

Taken, with `k` set or not: saved, `write out %x%` shows the secret in clear, `on error` sees nothing. `not`^44 too;
`not`^34 is refused. `as`, a write through a schema without parts, and `list.add` refuse the same value.

**Why** (`type/schema/make/this.cs:273`): `Fit` out of stack answers with no problem and tells only the root; the parted
`Set` returns `Written` on that answer without looking at its own `Problem`, and `not` reads the empty answer as "fits".
Lines 241 and 259 (`AsSent`) have the same shape, not tried.

**Taken by the architect (225):** too deep is thrown as its error. Row 38. I told the test designer that row 38 lacks
the llm answer (`Schema=`, `OpenAi.cs:721`). Not reviewed: the mend is not in yet.

## Held

- `anyOf`^28 with a value 60 deep: refused on every path.
- Sent `application/plang` rows naming a file (outside the app, own, a `schema` member): refused unsigned, before any
  schema is looked at. Signed hostile content from another identity was not made or tried.
- `properties` 2,000 deep in a `.plang` file: refused at 64, caught.
- A sub app's schema files asked by the maker, swapped in after the build: not json / past 64 (`$ref` chain of 3,000) /
  a missing `#/$defs` / a wrong value — each caught, the value not in the error.
- **Not run:** a kept value that names a file. A type's kept address is read only from the store's and a snapshot's
  view, which I did not forge (my first probe's files held no schema, so it showed nothing). By reading,
  `schema/list/this.cs:At` reads only what the app may read without asking, or what it has read already.

## Low: the name filter (222) lets line breaks and invisible characters through (run)

Space, tab, LF, NEL, U+2028/9 and the no-break space are dropped. All 51 others tried are told: CR, VT, FF and
U+001C–1E (which break a line), other controls, ESC, zero-width and bidi marks, soft hyphen, filler letters, other
spaces (U+2000–200A, U+3000), and tag characters (U+E0000…, a sentence nobody sees). `Sentence_like:names` of 64 are
told too, which no filter of characters stops.

**Fix:** name what may pass, not what may not. In the template alone: tell a name only when `url_encode` leaves it as it
was (plain ASCII). If letters like `á` or `ð` should pass, the template has no filter for that: it needs one.
