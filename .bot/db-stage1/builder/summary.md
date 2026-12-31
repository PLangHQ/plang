# db-stage1, builder

**Version:** v21. **Verdict: fail → coder.** `after insert into orders in data source users/%user.id%` is refused at
build, 15/15, though the writer's answer is right: `Cover` doesn't see a variable inside a path's quoted key
(`v21/result.md`). v19 (below) missed it: it measured `shop` only.

## What this is
A step like `after phone in users is updated, call X` binds an event on a table or a column of the program's database.
The C# was in (v41, v42); the builder's part is the words the llm is taught, the tests built, and the measure.

## What was done
- `os/system/modules/on/{module.description,event.description,event.notes,event.examples}.md`: table, column and data
  source paths.
- The 14 tests in `test/plan/db/module/on/event/` built in their words, and `plan/db/start.goal`. `plan/db` 60/60.
- `pick_golden.json` re-pinned (stage one: the `on` line and five example steps).
- Measured: five phrasings 5/5 in English and Icelandic; ten ordinary db steps unchanged.

## Open
- Seen once: `create table orders` written as `order`, with another test's `order` schema in the prompt. Nothing in
  code holds a new table's name to the step.
- From v18: `settu %order% inn í orders, í færslu` stops only 3/5.
- `test/.data`'s saved settings answered `SettingsUnreadable` in run 12; built in a scratch app since.

## Code example
```plang
- after phone in users is updated, call PhoneChanged user=%!data%
    / on.event(Event=%!db.table["users"].column["phone"].on.update%, When=after, …)
- eftir að sett er inn í orders í gagnalindinni shop, kallaðu á Handle
    / on.event(Event=%!db.source["shop"].table["orders"].on.insert%, When=after, …)
```
