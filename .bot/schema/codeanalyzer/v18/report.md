# v18: e80ec117d (plain json holds no rows, 126/129), with d723a1f59 and 247fcba78 — PASS

Pattern: a birth fact. A row is read only where the read has a source, and every plain json read has none.

## Past it: nothing got in
A number's row, seven content types (json, ndjson, yaml, csv, html, text, octet-stream), each as it came and declared
`dict`, `list`, `item`, `snapshot`; the same from a text the program holds. No value became the row's type.
Schema reads and the typed list's element door (`Typed(…, reader.Source)`) were followed by reading: a held value is
read through `value.Reader`, which reads single values only; entries come from a format's own parse, which gets no source.

## The two you asked
1. **The `@schema` half of `IsRow`: nothing turns red.** Full gate with and without it; the only difference is
   `S217b_FiftyThatEachBuild…`, red in the clean run and green in the other (load). It can go.
2. **A json file never opened, saved `.plang`, read back: a `file` with every field empty, on runtime2 too** (run,
   a9fe0e380). Opened first, it is the dict.

## Deletion tests
| taken out | red |
|---|---|
| `source != null` in `Json.Row` | 12 of `PlainRowTests` |
| the source the snapshot's walk passes | 36 across Data, Modules, Wire |
| `IsDataMarked` in `IsRow` | none |

## Shape note, not blocking
`View.Snapshot.Row` makes a `source` (text and type `dict`) only so that the read has one. "These bytes are plang's
form" is told by a null. The coder says so; `PlainRowTests` and the snapshot tests guard both directions.

## Seen on the way, not this commit's (all run)
| what | runtime2 | schema |
|---|---|---|
| an http answer `application/plang-goal` is a goal, `call` runs it | refused | **runs**, unsigned too: opened by 73a5cd05b, which I passed in v16. Back on `schema` (133) |
| the same through a `url`, by content type or an address ending `.pr` | runs | by reading |
| a json file `{"path": …}` never opened, saved `.plang`, read back | **is the app's own file's text** | security v5 |

## Gate, a16fd91a0, clean
Modules 158 red, the rest green; `plang --test` 389: 378 pass, 2 known fails, 8 stale, 1 skipped. Red now and green
at v16, on tests that existed then: the two `anyOf` name rows the test-designer changed for my v16 finding. The rest
are rows written ahead of the coder's work.

## Verdict: CLEAN
