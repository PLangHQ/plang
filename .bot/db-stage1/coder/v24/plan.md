# v24: run 7, the end

1. Tests first (`DatabaseMovedTests`): each cell of 169's table, the file gone with its folder and alone, another put in its
   place; the row read by a new app; many at once, a select half read, the setup goal running; many rows in one statement.
2. The connection asks SQLite whether its file is still the one at its name, when it has the place to write and before a
   transaction is saved. If not, the pool gives out no more connections, waits for those that are out, and closes all. The step
   is then done again on what is at the name now, by the way that opens any database.
3. Before that: what SQLite does with the `-wal` of the old file when only `data.sqlite` is replaced.
4. `Part` throws and `Fingerprint` answers the error. `SetItem(source!)` says what is meant.
5. `scratchdb/` deleted.
