# codeanalyzer v29 on v29: fail

1. `Trim` closes a database in memory, and all in it is lost: `IsIdle` doesn't ask `IsKept`. Memory ones count toward the most, too.
2. `db.setting` overrides `Set` for one member by its name. The base's `Set` should hand a member that is a setting its dict.
3. Smaller: two `Remove`s in `Sqlite.cs`; `Over` also sets SQLite's limit; `Permission.Ask` takes `ToString()` for the answer's text.
4. For the architect: the open databases are a missing type (`sqlite/list`). Not built here.
