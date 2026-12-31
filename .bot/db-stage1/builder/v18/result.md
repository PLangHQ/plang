# v18: a step that asks for a transaction stops the build

## The teaching
- `db/execute.examples.md`: two steps. `begin transaction`, and `update stock, set count=0 where id=%id%, in a
  transaction`. The second is beyond the brief's words: a transaction beside other work.
- `db/module.notes.md`: one line under `## Every db action`. A transaction step holds `db.execute(Sql="begin
  transaction")` first; the words are never left out; the refusal is the programmer's, also when it adds that
  `db.execute` isn't one of the step's actions.

## Measured, five builds each, with the committed teaching
| Step | Stopped, saying there are no transactions yet |
|---|---|
| `begin transaction` | 5/5 |
| `begin transaction on data` | 5/5 |
| `byrjaðu færslu` | 5/5 |
| `byrjaðu færslu á data` | 5/5 |
| `insert %order% into orders, in a transaction` | 5/5 |
| `settu %order% inn í orders, í færslu` | **3/5** |

Ten ordinary inserts, updates and deletes, five a language, five builds each (`transactions` and `færslur` among the
tables): 50/50 with no refusal and no `db.execute`.

## The miss: `í færslu` (point 6)
- Ten more builds before the description edit was taken out again stopped 7/10, so 10/15 in all. Before the last
  sentence of the note it was 0/5 each time.
- Why: the decider doesn't list `db.execute` for this step (`db.insert` alone, 0.95). `færsla` is also a record.
- The writer usually adds `begin transaction` anyway, is refused, and drops it on the retry. Then the build prints
  "no transactions yet ... retrying" and saves. Sometimes it never writes it, and nothing is said.
- I tried naming transactions in `execute.description.md`: the decider picked the same, so I took it out.
- `doc/databases.md` says there are none, and the architect's backlog has the dropped-words entry.

## Fixtures and goldens
`TheStageOneRequest_IsThePinnedOne` moved: the two example steps are in the decider's first prompt, and nothing else in
the pin changed. Re-pinned with `AcceptTheFixture`; `PickListTests` 9/9. `ConfirmTemplateTests`, `LineTwinTests`,
`PickOptionTests` and `TypePageTests` are green; `ModulePageTests` has the one known red. I did not run the full suite.

## Keys
The first run with the keys ended `MissingLlmKey` as expected, the second saved `CheckKeys`. The scratch app is
deleted. `test/.data` was not touched.
