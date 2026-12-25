# schema v2: part A's fix, part B (a) and (b)

**Verdict: FAIL.** Reviewed code: fab9cf265, c98db475d, 8046203f1 (branch tip c9e0029d7). Probes were throwaway C# tests
with no key, deleted after; mutations reverted.

Findings are numbered by pattern.

## Part B (b), 8046203f1

### B1. A birth fact, not a search: a changed value is still "of the schema" (major, open)
`set %f% = {age: "3"} as u.schema.json` (`additionalProperties: false`), then `set %f.age% = "abc"`,
`set %f.role% = "admin"`, `set %g% = %f% as u.schema.json` answers **ok**. `%g.age%` is the text `abc`, `%g.role%` is
`admin`. The same dict never made is refused (`age must be a whole number; role is no field of it`). By probe the same
holds for a required field set to null and a wrong row added to a typed list.

- Cause: the changed dict or list keeps the type, and the type keeps `Schema`. `type/schema/make/this.cs:20`
  (`item.Type.Is(type)`: it fits), `type.Create`'s "already this type" answer (`type/this.cs`, `Same`) and
  `module/variable/set.cs:233` all take the type's word for it. `%f!type%` says it too.
- This is decision 39's `validate %data%`: after any change it checks nothing.
- Taken (decision 43): `as` a schema always checks, whether or not the value has the type; and for stage 3 a changed
  dict or list drops the schema by itself.
- No test goes red today: no row writes into a made value and asks again.

### B2. The value answers: a null entry is dropped (closed, decision 43: by the plan a null is as not sent)
`{a: 1, b: null}` as `dict<number>` is ok with a count of 1: `make/this.cs:49` skips the entry and says nothing. A null
row in a list is refused (`:85`, `:93`), since leaving a row out would move the others. Both stay.

### B3. A program's error answers: `make.Leaf` swallows (minor, open)
`make/this.cs:94` turns `AppException`, `FormatException`, `InvalidCastException`, `OverflowException` and
`ArgumentException` into "doesn't fit". The `AppException`'s own error is thrown away, and a cast or argument bug in a
type's maker reads as bad input. `Made` may also `Fail` the throwaway `data` with a reason that nobody reads.

### B4. A type per kind (note)
The walk switches on `type.Name` for `dict` and `list` (`make/this.cs:28-40`) and parses json itself (`:98`). Decision 40
already moves `Must`. Making a dict and making a list are the types' own work; a member for it is a locked addition, so
this is for the architect, not the coder.

### Asked: `made` in `variable.set`
Taken out, three tests go red: `ADictHoldingOne_SetAsAText_StopsWhenHashed`,
`S45h_ADictWithASecret_AsText_Hashed_Stops`, `S45h_ADictWithASecret_AsText_IsShownWithTheMask`. It is tested and stays.
The reference comparison is gone (decision 38).

### Asked: the walk's cost
Debug build, `DOTNET_TieredPGO=0`, load about 20: the bytes hold, the times are rough.

| Value | `as` | time | bytes |
|---|---|---|---|
| dict, 20 fields | `dict` | 0.40 ms | 16.8 KB |
| dict, 20 fields | its schema | 1.32 ms | 68.6 KB |
| list, 10,000 rows x 5 | `list` | 0.40 ms | 16.7 KB |
| list, 10,000 rows x 5 | its schema | 279 ms | 76,695 KB (about 7.7 KB a row) |

### `StatInfo.Same`
Right: what exists and tells neither size nor time is never the same, absent and still absent is, and `goal/list` asks
the same member. S57a and S57b are green.

## Part B (a), c98db475d

### A1. One door: data picks which schema file is read (major; taken, decision 41)
`as {name: "dict", schema: {v: "%request.kind%"}}` reads the file `%request.kind%` names (read from a `.json` in the
probe). Also as a field's `{name: "list", kind: "%…%"}`, a whole `schema: %request.fields%`, and nested in a list kind;
a path outside the file's folder is looked up too. `type/schema/list/this.cs` `HasFile` judged the raw `%…%` with
`Peek`; `type/schema/field/this.cs` rendered it with `Value()` and loaded. Still there at c9e0029d7. To be re-run on the
fix: every way in, `../`, and a file outside the app.

### A2. A choice belongs on the element: words dropped silently (taken, decision 41)
`strict` and `template` beside a schema or a file answer ok, `template: "nonsense"` too. By reading,
`{name: "x.schema.json", kind: "number"}` answers `dict<number>` and loses the schema.

### A3. No test (minor)
No test goes red when `type.Create` takes an unknown word again, or when `Data.IsSelected` answers `T.IsSelected`.

### Asked: are request apps released, and what does `IsSelected` cost
- Released. At most one app is held at any time (the last to parse a new file), over 100 and more requests, with a
  dict or list `default` or without. Clearing the schema cache does not free it; later requests do while the schema
  stays cached. A kept schema holds nothing of its first reader.
- Nothing per run. Only the generated `Parse` (once per loaded action) and `Check` (build) ask it.

## Part A's fix, fab9cf265
Holds. An image `as text` or `as string` stops, read or unread, naming `as base64`; `as base64` gives its bytes.

## Sweep
c9e0029d7: Modules 207 red of 3505 (schema rows not built yet, and the known `ATeachingFileThatCantBeRead`); the other
five suites green. Newly red against b34784556: `S45o_AVariableSetToItselfAsASchema_IsTheType_ItsFieldsMade`, which
wants the schema's name (c).

## Boy scout
The diffs of the touched files were read, and `make` and `error/validation` whole. `type/this.cs` was not re-read whole.

## Bench
Birth and request parts (the diff adds no package or build change; `ptest` and `sweep` times were left out at this
load). A = fab9cf265, B = the branch at 49392dce4 (code of 8046203f1), run A B A B, load 16 to 29, so bytes only. Rows
are in `Tools/Bench/record.md`.

| Bytes | A | B | Lowest on record |
|---|---|---|---|
| Root birth, KB | 2,225 / 2,202 | 2,264 / 2,263 | 2,163 |
| Root request app, KB | 4,039 / 4,037 | 4,080 / 4,081 | 3,597 |
| Sub birth, KB | 53 / 53 | 53 / 53 | 51 |
| Sub request app, KB | 241 / 243 | 246 / 244 | 235 |

Held memory is flat.

### M1. Root birth +about 50 KB, root request +42 KB
Both repeat. Birth is outside its band (±25); the request is outside the band set from the tiered-PGO-off pairs (±3).
Decision 41 already asks the coder to tell the birth's growth by its parts; the request's 42 KB belongs in the same
telling. The next review measures again.

The byte bands in `record.md` are now set from pairs of one commit with tiered PGO off, with the lowest row beside them.
