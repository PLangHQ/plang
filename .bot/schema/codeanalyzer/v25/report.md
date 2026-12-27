# v25: 4bc4823d7 (B) and d7a2e2640 (whole numbers). FAIL: lists of a duration or size kind are broken

## 1. d7a2e2640 breaks every list of `duration<iso>`, `duration<short>`, `size<iec>`, `size<si>`, fresh ones too

`set %x% = ["PT5S"] as list of duration/iso`, then reading `%x%`:

| | 2f800c843 | now |
|---|---|---|
| fresh, snapshot | `["PT5S"]` | the row is an error: "'PT5S' is not a duration in iso (iso is written PT30S)" |
| store | `["PT5S"]` | **the read fails: "Data hash does not match signed hash"** |

The same for `"5s"` short, `"5KiB"` iec, `"5kB"` si, and a number into a size. The dicts of them are fine.

**Where:** the type list's `Entry` (`type/list/this.cs:206`) answers a type as itself when `IsNested`, and `IsNested` now says yes
to any list whose rows have a kind. A `list<duration<iso>>` needs the list's entry, which gives it what its kind is.

**Confirmed by mutation (both reverted):** with the old rule for `IsNested`, or with it only in `Entry`
(`type.IsShaped || type.Element?.Element != null ? type : Full(…)`), all of them work. With the `Entry` change alone,
`SchemaAddressTests` 211/211 and `SchemaStoredTests` 343/343, S540 included. That is a one-line fix; a test with a list of one of
these kinds is missing.

What else moved with `IsNested`, and is right: `list<number<int>>` refuses 1.5, `list<number<long>>` says "whole number".
`list<image<png>>`, lists of `path<file>`, `file<json>`, `text<md>`, lists of lists and of dicts: as before.

## 2. B: nothing found

- **Same goals loaded, no more and no fewer:** 27 rewritten type records on a goal and on a list of goals, 17 on a row round a
  goal nested in a dict and in a list (unknown name, kind as an object, a schema file kind, the eager types, no type, `@schema`
  with and without a type). Loaded or not is identical to before in every one. One broken record (a `dict` kinded by a schema
  file's name with no schema) throws with another message; it threw before too.
- **A type name the app doesn't have** is walked inside and loads a goal nested there, as before.
- **Cost, restore bytes per row:** 10,000 dict rows 6,046 → 2,857. 100 rows 32 dicts deep 14,672 → 4,544, and it no longer grows
  with depth: one document, each element met once.

## Seen on the way, older (the same on 2f800c843)

- `set %s% = 5 as size/iec` (or si), kept in the store or a snapshot, comes back empty, with no error.
- `[..] as list of choice/loglevel` fails with a raw .NET message ("containing type is not fully instantiated").
- `"2026-01-02T03:04:05Z"` in a `list of datetime` is refused.
- A hand-broken snapshot can throw a plain `JsonException` out of `Restore`.

## Verdict: FAIL (1), to the coder
