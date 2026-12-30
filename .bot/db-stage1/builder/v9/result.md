# Run 5: the builds, and the one step built wrong

## First build

44 goals (the thirteen tests and `ContainsInWords`), 192 steps, 86 of them `db`. Uncached, no refusal and no retry.

- **Wrong action of the ten: none.** `insert or update` is `db.upsert`, `drop column` is `db.alter`, the copy in words is
  `db.execute` with `snowflake()`.
- **191 of 192 right.** `insert %products% into products, name=title, price, store=%store.id%` was built as the columns
  `id, title, price, store`, with `Field={"title": "title"}`. The column is `name`, the field `title`. The build said
  nothing, and the test failed at run (`The database can't run this SQL`).

## What the prompt held

I read the prompt of that goal. That `name=title` fills the column `name` from the field `title` stood in the `say:`
part of `Field`'s note, and only `builder:` is sent to the writer. The writer had it from one example's comment.
`update` and `upsert` had the same. Nothing else in the prompt was wrong or against this.

## The fix, and what it measured

`Field`'s `builder:` part in `insert`, `update` and `upsert` now says the direction.

Eight uncached builds each of `ListAndForm`'s goal and a throwaway goal with names no example has (`title=heading`,
`mail=address`, `code=sku`, `nick=alias`, one step in Icelandic; removed):

| | list and form steps right |
|---|---|
| before | 63 of 64 (the miss is the same one; with the two earlier builds that step was wrong 2 of 10) |
| after | 64 of 64 |

A first wording (`A name the step writes alone is both`) built `mail=address` as `mail: "mail"` 1 of 3 times, and was
replaced. The miss was rare before, so these samples agree with the fix and don't prove it.

## With the final teaching

- The 44 goals again, uncached: all 192 steps right, no retry.
- Run 4's other eight tests again, uncached, since `db` went from three actions to ten: the same actions. Only one
  `Unsure` warning is gone; the committed `.pr` is kept.
- `plang --test`: 572 pass, 0 fail, 9 stale (later runs), 1 skipped.
- The five decider fixtures pass with no pin moved. `ModulePageTests` has its one red from before the run.

## Worth knowing

- The insert example in the teaching is `ListAndForm`'s own step, and the step was still built wrong at times.
