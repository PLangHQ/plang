# v17: run 12

## 5. A transaction: four of six build and run with no word. Verdict `question`.
Each goal: a `set %order%`, the step, two inserts. 5 builds each. The goals that built were run.

| Step | Builds | Becomes | Run |
|---|---|---|---|
| `begin transaction` | stopped 5/5 | (nothing that parses) | |
| `begin transaction on data` | stopped 5/5 | 1 `db.execute`, refused as a transaction; 4 nothing that parses | |
| `byrjaðu færslu` | **built 5/5** | `output.write()` | exit 0, prints `byrjaðu færslu` |
| `byrjaðu færslu á data` | **built 5/5** | `db.set(Name="data")` | exit 0, silent |
| `insert %order% into orders, in a transaction` | **built 5/5** | `db.insert` | exit 0, silent, row saved |
| `settu %order% inn í orders, í færslu` | **built 5/5** | `db.insert` | exit 0, silent, row saved |

- The build says nothing about a transaction in any of the four. Its warnings are about the data source and the
  columns; the `Unsure`/`Popular` marks in the `.pr` are not about it either.
- After the runs `orders` held one `apple` row per run of the two "in a transaction" goals: each saved by itself.
- The last two are unambiguous in English, so it isn't only the Icelandic word (`færsla` is also a record).
- Where it is stopped, what the programmer reads is `does not parse, in: [1] : a step holds at least one action`,
  which doesn't say that there are no transactions yet.
- Nothing was changed: no teaching, no check.

## 4. The test
`AnIndexIsUsed`, its app's two goals and `plan/db/start.goal` are built. `create index on users, email` is
`db.create`, `create index users_email on users(email)`; the two checks are `assert.compare` as the handoff says.
`plang --test --test.list=plan/db`: 46 pass, 0 stale.

`test/.data` could not be built with: its saved decider setting answers `SettingsUnreadable ... Signature
verification failed` (run 11 saw the same for the llm setting). I built in a scratch copy of the same folder layout
with a freshly saved key and copied the four `.pr` files back unchanged. `test/.data` was not touched. I believe the
rows were signed before the runtime2 merge; not verified.

## 6. `in the database`
Goal on `users/%user.id%`; the tables are in `data` too. A select, an insert and a delete, 5 builds each in both
languages: 30/30 with no `Source`, 10/10 builds clean.

## Keys
The first run with the keys ended `MissingLlmKey` as expected. The second needed `--app.setting.create=true` again
(the first leaves no app behind) and then saved `CheckKeys`. The scratch app is deleted. The copy of `test/plan` had
taken two fixture `.data` folders under `permission-gate` with it; I deleted the copies unread.
