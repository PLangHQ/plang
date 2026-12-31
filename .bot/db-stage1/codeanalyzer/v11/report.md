# codeanalyzer v11: db-stage1 run 4, after the v10 fixes

**Judged:** 18bffa671. **Verdict: NEEDS WORK (FAIL). Next: coder.** Two names, no behaviour. Nothing for the builder.

## v10's findings

- **A, `Setup/Setup.goal` never ran:** fixed. `Find` in `goal/setup/this.cs` looks among what is there, ignoring case, as
  `goal.IsSetup` does.
- **B, an insert that adds no row answered an id:** fixed. Other ways of writing one, probed (temporary test, removed):

  | Insert | Answer |
  |---|---|
  | plain | the new id, and the row has it |
  | `on conflict(email) do update` | refused: `insert may not do that` |
  | `insert or replace` | the new id, and the row has it |
  | into a view with no trigger | stops with an error |

- **C, names:** those listed are renamed, but the rename brought one new wrong name (below).

## Fix

Pattern: a name says what the thing holds (CLAUDE.md "creative name").

1. **`module/db/code/sqlite/this.cs:82`:** `value?.Get("id", context) is { } row`. `row` holds the id's Data, not a row,
   in the method that adds rows. It was `given`. `id`, `value` and `item` are taken in that method, so name it for what
   is read (`entry`, a dict's entry).
2. **`goal/setup/this.cs:56`:** `var name = At("/setup/Setup.goal")` is a path, not a name. It is read as `name.Name`
   (line 67) and `name.Parent.Name` (line 60). `setup` or `path` says it.

Both are one-line renames.

## Passes

- **OBP:** no new member on a locked surface; `Changed` on `connection` and `handle` is the module's own. Shape smells
  (glued name, naked collection, middleman, cross-file lock, stored twice, split lifecycle, flat copy, raw hand-off,
  stray helper, broken seal, clr leak, late stamp, envelope, fork, eager placement, second answer, verb+noun): none new.
- **Simplification, readability:** nothing beyond the two names.
- **Behaviour:** `Changed` is read right after the run, on a connection its step still holds, and before Setup's mark is
  saved. A request app returns early (`IsShared`), so it lists no folder.
- **By reading only:** `Find` now lists the root's folders and .goal files once at each start of an app with its own
  stores. The bench's birth and request don't go through it.
- **Root cause:** both fixes are at the producer.
- **Deletion:** new tests cover the find in any case, two setups differing in case, and the inserts that add no row.
- Not run by me: `./dev.sh full` (the coder's gate on e3a846805), `plang --test`.

## Bench (planghost, against v10's rows)

| | v10 | v11 |
|---|---|---|
| Insert, a step | 73.1 us, 41.0 KB | 75.1 us, 41.0 KB |
| One by id, a step | 35.6 us, 15.9 KB | 36.4 us, 15.9 KB |
| 10,000 inserts, a step | 786 ms, 422.1 MB | 801 ms, 421.5 MB |
| 10,000 inserts from C# | 13.2 MB | 13.2 MB |
| Sub birth / sub request | 39 / 210 KB | 39 / 212 KB |
| Root birth / root request | 2,195 / 3,665 KB | 2,195 / 3,666 KB |

Nothing moved outside its band. Held memory is flat (2.1 MB).

## Still the architect's (from v10, unchanged)

- Root app bytes outside the band since run 3, with no decision that explains it; by CLAUDE.md it blocks a merge until
  one does.
- A second list in a select that isn't read with `json_each` finds nothing and says nothing.
- `create`'s warning is lost when it can't be written.
