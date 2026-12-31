# v14 — the database's bench (brief-bench.md)

Only `Tools/Bench/` changes. Judged code: run 4's last (`44afba8dc`; HEAD differs from it in `.bot` only).

1. `mode/db` rewritten: a program in a folder of its own (Setup.goal, goals and their .pr), a real app on it
   (not test mode, so the database is a file), SQLite alone on a file with the same settings beside each row.
   Rows 1-7 of the brief. C# numbers kept: `connection.Run` insert and select on the file (splits a step's cost
   into action and connection), csv / where / sort of a table. The memory-database numbers go.
2. `run.sh`: the db row split into three tables. `record.md`: the tables, what each number is, noise bands
   from five runs or more.
3. Root app's +48 KB: run 3 (`ebf9e5497`) against run 4 (`44afba8dc`), by type and by who asks.
4. The list of where plang takes much longer than SQLite alone, each with the part it goes to.
