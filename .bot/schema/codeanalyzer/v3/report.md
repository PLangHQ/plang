# schema v3: 2c6e70478, the fixes for decisions 40 to 43

**Verdict: NEEDS WORK** (small). Every finding of v2 is fixed. Open: `list<number>` is not checked (row 45u, red), and
root birth is up 42 KB over the parent with about a quarter of it told.

## v2's findings
- **A1, a file named by data: fixed.** 20 ways through a variable are refused and none reads: whole, half and
  concatenated names, upper case, a trailing space, `name`, `kind`, nested kinds, fields, and `../` or an absolute path
  inside the variable. A step that itself names a file outside the app gets `PermissionDenied`, up-and-out or absolute.
  The name is judged in `field.Named`, where the file would be opened.
- **A2: fixed** (rows 45r and 45s).
- **B1, a changed value: fixed.** Field written, row added, onto another variable and onto itself are all checked, for
  a schema file, fields written in the step, `dict<number>` and `list<dict<number>>`. Mutations pin it: without the
  `IsShaped` in `type.Answer` and `set.cs:189`, 17 rows go red; without it at `set.cs:234` and `:246`, 70.
- **B3: fixed.** The walk catches nothing. Ten field types against twelve hostile values gave a `ValidationError` or a
  value, never anything else.

## Open
1. **`list<number>` is not checked at all** (row `S45u_ANullRowInAListOfNumber_IsAProblem`, red; the coder has asked the
   architect). `[1, "abc"] as {name: "list", kind: "number"}` answers ok, so does `[1, null]`, and so does a set again
   after `list.add` of `"abc"`; the result calls itself `list<number>`. The same at 8046203f1. `dict<number>` refuses.
   `type.IsShaped` (`type/this.cs:156`) takes a dict of anything but a list only of a shaped element.
2. **A `number` takes `NaN`, `Infinity` and `1e999999` from a text** (all held as doubles). Json has no such numbers.
   This is the number type's own maker, not the walk; whether a schema should refuse them is the architect's call.
3. **Minor.** `"%a%.schema.json"` is refused, not read, but says `%% holds a text`, not that the step names the file.
4. **Minor, a type per kind.** `type/serializer/Reader.cs` picks the element kind by `entry.Name == "dict"`; the kind
   family's `Coin` is where that choice is made elsewhere.

## Sweep
Modules 211 red of 3591 (schema rows of later pieces, the known `ATeachingFileThatCantBeRead`); the other five suites
green. New against c9e0029d7: `S45p` three rows (want the schema's name, part c) and `S45u`.

## Walk cost, Release, after the fix
Load about 20: the bytes hold, the times are rough.

| Value | `as` | time | bytes |
|---|---|---|---|
| dict, 20 fields | `dict` | 0.43 ms | 9.1 KB |
| dict, 20 fields | its schema | 1.50 ms | 39.0 KB |
| list, 10,000 rows x 5 | `list` | 0.25 ms | 6.8 KB |
| list, 10,000 rows x 5 | its schema | 273 ms | 27,394 KB (2.7 KB a row) |

v2's numbers were Debug and don't compare with these.

## Bench, A B A B (8046203f1 → 2c6e70478, tiered PGO off)

| Bytes, KB | 8046203f1 | 2c6e70478 | runtime2 parent | Lowest |
|---|---|---|---|---|
| Root birth | 2,264 / 2,275 | 2,242 / 2,244 | 2,201 | 2,163 |
| Root request | 4,081 / 4,080 | 4,076 / 4,074 | 4,080 | 3,597 |
| Sub birth | 53 / 53 | 55 / 55 | 53 | 51 |
| Sub request | 246 / 244 | 243 / 245 | 243 / 245 | 235 |

Held memory is flat.

**A correction to v2:** the root request is not up on this branch. It was +42 KB against fab9cf265, which itself read
below the runtime2 parent; against the parent it is -5.

### Root birth, +42 KB over the parent, by parts
Measured with twenty throwaway classes added to PLang in a scratch worktree:
- **An item type costs about 4.3 KB at each root birth** (+86 KB for twenty). The branch adds two, `error.validation`
  and its list: **about 9 KB**.
- **A plain class costs about 0.25 KB** (+5 KB for twenty). The branch adds about a dozen: **about 3 KB**.
- The frozen dictionary is a static now and the app's schema list is made on first ask: about 22 KB came back with the
  fix.
- **About 30 KB is not attributed.** `dict`'s kind and element kind are candidates I did not measure.
- Sub birth +2 KB: at the edge of its band, not traced.
