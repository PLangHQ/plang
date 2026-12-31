# v9: review of run 3 (`row`)

Judged commit: `ebf9e5497`. Five passes over `git diff 9ddb7a7e3..HEAD`; `table/`, `row/`, `column/list`, `list/this.cs`
and `dict/this.cs` read whole. Then: follow a row from SQLite to `%row.name%`, probe the doubtful paths in a throwaway C#
test, and bench `db birth request` against 75ab9b1e3.
