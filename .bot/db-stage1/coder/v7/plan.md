# Fixing v6's review

1. `column.Text`: SQLite is asked for the text first, so it is UTF-8. Both readers use it. Test over UTF-8, 16le, 16be.
2. `column.list.Row` clears the row's maker however the row ends. Test: a weak reference to a value a kept statement gave.
3. `Open.Items` lets the array go once the list a change takes is made. `Reverse` stays: `Items.Count` counts rows and
   `Count` elements, and with a chunk they differ.
4. `GetByteCount` for a long text. Test on the bytes.
5. The summary is corrected.
6. To the backlog: `call/Diff.cs` would need a new member on the locked `list` to ask a count that is known.
7. `_authorizer`, `_progress`, `fault.Message`, `medium.file.Open`, `column.Create`.
8. `list`'s summary says what its rows are.
