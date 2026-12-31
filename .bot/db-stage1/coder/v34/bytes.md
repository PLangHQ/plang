# What a root app allocates more, and why (point 4)

planghost, `DOTNET_TieredPGO=0`, `Bench request` alone, 3,000 requests each. One run a commit. The codeanalyzer's runs gave 3,733 and 3,775 KB
for 95f9c3f1a and 329460e34, so two runs of one commit differ by some 6 KB.

| Commit | An app in a server (request) | A root app (request) | A root app's birth alone |
|---|---|---|---|
| 95f9c3f1a | 210 KB | 3,738 KB | 2,244 KB |
| a270da138 | 208 | 3,754 | |
| e3472c457 | 208 | 3,762 | |
| 4636c62b4 | 209 | 3,800 | |
| 329460e34 | 209 | 3,781 | |
| 9eab2335b | 210 | 3,823 | 2,311 KB |

- **The brief's `sub` is another column.** In `record.md` the 2,244 to 2,253 KB is a root app's birth. An app born in a server for one request
  takes 208 to 210 KB, and that hasn't grown.
- **No one commit did it.** It creeps: +16, +8, +38, -19, +42 KB. Measured apart, the birth is 67 of the 85 KB.
- **Not found: the other 18 KB.** They are in the load and the run of the goal, or in what a birth costs beside them. The bench's phases
  can't tell a load from a run, since they count one thread and the work moves between threads. My hour was up.
- **By its parts** (the runtime's allocation ticks by type, 1,500 births, loads and runs): the largest are .NET's own facts about each class
  (`RuntimeTypeCache` +17 KB, `RuntimeType[]` +12), each type's table of kinds (+10, +5 for its empty kind, +3), what each kind asks
  (+5 and +5), and the types by name (+3).
- **What is new there:** the type list has 150 types where it had 146: `db.source`, `db.name`, `db.set` and `app.module.db.setting.open`. The
  modules have three actions more: `db.source`, `db.set` and `db.remove`. A type is some 15 KB of a root's birth on average (2,244 KB for 146),
  so four are about 60. That is an average, not measured one by one.
- **Nothing of a database is made at birth.** The list of data sources is made by the first who asks (`goal/setup/this.cs`, `source`), and the
  app's rows of them are read later still. So there is nothing here to load later.

**What stays, and why.** plang finds a type by its name when it reads one: `db.source` from the app's store, `db.name` from a `.pr`,
`db.set` from a call that was saved, and the setting's class from `%!db.setting.open%`. So the four must be in the list. That a root app
makes its whole type list at birth, 150 types with their kinds, is older than this branch. Loading a type's kinds when the type is first
asked would take far more off than these 67 KB, for every root app. But that is the type system, which is locked: for the backlog, if the
architect wants it.
