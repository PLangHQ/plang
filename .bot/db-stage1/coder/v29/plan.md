# v29: run 8 (row ids, how many are open, `db.remove`)

The brief is `../../architect/plan/brief-run-8.md`. No new member on the locked core: `IDatabase`, `db.setting` and the action are the
db module's own.

## 1. Row ids (174)
`sqlite/id`: ten bits by chance when the counter is made, a counter that starts by chance under 2,048 in each new millisecond.

## 2. How many are open (173)
- `db/setting/open/this.cs`: `max`, a whole number of 1 or more, else refused.
- `Sqlite.Trim`: the step that opened one more, as it leaves, works out under the lock how many go (the setting, else memory from 64
  on) and shuts them; it closes them outside the lock. What was in use is looked at again when a step or its rows are done.
- A database that is shut lets nobody in. Who comes waits for its end (a task, no loop) and then finds it anew.
- A name somebody only read by, with no file, takes no other's place: past 64 it goes when the step leaves.
- SQLite's soft limit is set where memory is asked.

Pattern: the owner answers (a database says whether it is idle, and who is in it); one door in (`Enter`).

## 3. `db.remove` (172)
`source.list.Remove` finds the name once, refuses, asks if it is there, asks the person (`Permission.Ask`), and hands the source to
`IDatabase.Remove`. `Sqlite` shuts the database, waits until nobody is on it, closes it, has the medium delete its files (what is beside
it first, `data.sqlite` last, then the folder when it is empty), and lets who waits find none.

## 4. Small
As the brief says.

## Tests
26c, 26d, 26e and the brief's others, each seen red; every guard broken once.
