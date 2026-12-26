# v20: f91328532 — PASS

No finding of its own. v19's two are still open (ruled, with the coder, 145).

## 1. What told two schemas apart by object

Nothing beyond the known case (two schemas at one place in one reading, with the coder) takes two for one.

- `whole`'s maps keyed by a type compare by object (`_from`, `_number`); those keyed by a schema do too, since `schema` doesn't override `Equals`.
- A list's or dict's element kind is cached only for the very type in the list, so no file's type is coined for another's.
- A value made before its file changed, put into a row or field of the file as it is now, is refused on every write path tried (`set` a field, `set` a row, `set` a dict's key, `list.add`, a whole list `as`), at both commits. Equality by place lets nothing in unchecked.
- A field put together from two files against the first of them: `Equals` False, `is` as before.

## 2. `IsSame` on short forms: yes, per row

A row's type object differing from the element's is asked through `Is`.

| two short forms, equal | 81e1c2b64 | f91328532 |
|---|---|---|
| 20 fields | False, 0.3 µs, 64 B | True, 21 µs, 256 B |
| 100 fields | False, 0.4 µs, 64 B | True, 167 µs, 256 B |

It grows faster than the fields do. At the parent the False sent the row to be made again, which by reading costs more; not measured.

## 3. What it costs

- First `as` of a file of 500 object fields: 7,533 to 8,029 KB (+6.6%, about 500 B a schema).
- `Is` over a file that builds on many, one reading: 0 B, unchanged.
- The same against the file read again (it changed during the run), per call: 5 parts 4 µs and 952 B; 100 parts 290 to 440 µs and 130 KB. Every part's root has the pointer `""`, so each pair compares two paths, and that allocates. Only after a change, and real files have few parts: left as a note.

## Not done

- Tools/Bench: not run. The machine's load was 27 and `run.sh` waits for under 3; the figures above are bytes and per-call times from my own probes, with tiered PGO off. The times were taken under that load.
- No mutations.
- Gate at this commit: in v19 (nothing newly red but a stage 8 row).
