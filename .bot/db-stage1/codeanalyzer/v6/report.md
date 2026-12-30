# db-stage1 run 2: codeanalyzer

Judged `db0804d65` (diff from `6e53fd5b3`). **FAIL, next: coder.** Two findings block, both in how a value leaves SQLite.
Both were shown with a throwaway test (deleted; no production file touched).

## Blocking

### 1. Pattern "the value answers": text from a UTF-16 database comes back garbled

`statement/column/this.cs:25` and `statement/column/written.cs:20-25` read a TEXT value with `sqlite3_column_blob`.
That gives the bytes in the file's own encoding, and both decode them as UTF-8. A database file made as UTF-16 (the
plan's "somebody else's database") gives this, with no error:

```
a: String [h\0e\0l\0l\0o\0]                              (stored: hello)
d: String [2\00\02\06\0-\01\02\0-\03\00\0 \01\00\0:...]   (a datetime column: not parsed, a text comes back)
```

Written back, the garbled text replaces the real one.

**Fix:** call `raw.sqlite3_column_text(statement, at)` before the blob, in both places. SQLite then converts to UTF-8.
Probed on UTF-8, UTF-16le and UTF-16be: `þ\0b` comes back whole (3 characters) and `''` stays empty. A test over a
UTF-16 file, with a text and a datetime, seen red first.

### 2. A kept statement holds the last row it gave

`table/row/this.cs:40-50` fills `_entry` and `Make()` copies it, but leaves the values in it. The maker lives as long as
the kept statement (`statement/column/list/this.cs:48-52`), so after the run is done, and the connection is back in the
pool, the probe reads:

```
held: a=made-up-value-of-the-run-before
```

That is up to 100 statements a connection, each with one row of values of up to 100 MB each. The brief's point 5 says a
kept statement holds no value, and `statement/this.cs` says the same of `Give()`. Only the parameters are cleared.

**Fix:** clear the maker once the row is made, in `column.list.Row` or in `Make()` itself (the entries are copied into
an `ImmutableList`, so clearing after is safe; `csv.cs:39` then needs no `Clear` of its own). A read that throws half-way
through a row leaves values too, so clear on that path as well. A test that looks at the maker after `Give`.

## Not blocking

3. **Rows kept twice.** `list/this.Open.cs:46-53`: asking `Items` builds an `ImmutableList` beside the row array, and both
   stay. `Reverse` (`list/this.cs:450`) asks `held.Items.Count` for a number `held.Count` has.
4. **A long text allocates three times its length to be bound.** `statement/this.cs`, `Text`: `GetMaxByteCount` sizes the
   array. `GetByteCount` for the long case.
5. **A claim in the coder's summary is wrong.** It says a writer that waits gives up after 5 s. `_turn.WaitAsync(stop)`
   (`connection/list/this.cs`, `Start`) has no limit; the 5 s begins once it has the turn. The behaviour fits the brief
   ("the others wait"); run 3 shouldn't build on the claim.
6. **`--debug` reads a whole table**, and can throw its later error from `call/Diff.cs:35` when the variable is set over.
   The coder names the reading.
7. **Naming.** `_asked` and `_looked` (`connection/handle`) hold the authorizer and the progress handler.
   `fault.Word` is SQLite's message. `medium.file.Looked` opens the database and is named for the look before it.
   `column.list.One` picks a column's kind, which is the column's own birth (stray helper).
8. **Older, in a touched file:** `list/this.cs:6` still says a list holds a `List<data>`.

## For the architect

- A `decimal` is saved as SQLite's 8-byte fraction, so past 15 digits it isn't exact. The coder settled it; it is what a
  developer sees, with money.
- A read is stopped by the token of the context that ran the select, as it is at that moment. A later step's `timeout`
  that fires while the rows are read ends the table for good with "Cancelled". SQLite can't resume an interrupted
  statement, so this may be the only answer; nothing says so yet.

## Rows and values, SQLite to variable

A select makes one statement, one answer, one table, and reads one row. A row is one `dict` over shared names and
positions, its values boxed once. `foreach`, `is empty`, `if`, `%t.column%` and `%t[n]%` read no further than they ask.
The extras are findings 2, 3 and 4. The csv reader no longer makes a list of all cells; its behaviour on quotes, `\r`
and the last line matches the old parser by reading.

## `list` and `Held`

No member of `list` reads its rows another way. Every read goes through `held[..]`, `Has`, `foreach held`, `Items`,
`Count` or `Locate`; `Locate` asks `Has`, so a position reads only that far. `Chunks<T>` and `Keyed` ask `Items`, which
reads all, and neither is reached on a table without a change. `BeginArray(-1)` for an unread count: no writer uses the
number.

## OBP

- **1a:** no violation beyond the names in 7. New names in the core's lists, all `private protected` or `internal`:
  `Open`, `Walk`, the virtuals on `Held`, `list.Known`, `HasNone`; `dict`'s constructor `internal` (102); a `table`
  constructor. The surface golden is unmoved.
- **1b:** naked collection, no (all private). Middleman, cross-file lock, split lifecycle, flat copy, raw hand-off,
  broken seal, clr leak (only at SQLite), late stamp, envelope, eager placement, second answer, verb+noun: no. Stored
  twice: finding 3. Stray helper: `column.list.One`. Opened box: no. Fork: `Bind` has a raw path beside the judged one,
  for speed; a raw C# value can't be a secret. Glued and creative names: finding 7.
- **Root cause:** nothing here is a fix over a symptom. **Return early:** nothing nested that matters.
- `dict/this.cs`: I read the changed constructor, not the whole file.

## Deletion test

Not run: the tester's part in this run.

## Bench

planghost, i5-11300H, `DOTNET_TieredPGO=0`, load 1.75 (db) and 2.85 (birth, request).

- **db:** matches the coder's row on every number (time within 3%, bytes the same). Against run 1's code (`9f70f37c4`)
  nothing is slower; one row by id is 1.3 → 1.7 KB, since it now gives the row.
- **birth and request** against the coder's row (`cc5429cad`): at or under it.
- Against the branch's run-1 row (`440ef7a83`): root birth 2138 → 2165 KB (band ±25) and root request 3590 → 3616 KB
  (band ±3). Sub request 209 → 211 KB, inside. The two root numbers grew by the same amount, so it is one cause, birth's:
  the coder's reason (.NET's reflection data for the new classes) covers it. It is in the backlog; the branch's decisions
  should say it too.
