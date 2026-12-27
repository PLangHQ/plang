# llm-writer

What an llm is given when a value is put into a message: whole when it is short, a readable sample when it is long, never a secret.

**Status:** a plan, nothing to build yet (Ingi, 2026-12-24). It is one of the big branches he picks from after the two cleanup branches. It replaces October's plan (`git show origin/llm-writer:test/plan/llm-writer/start.md`); that branch is about 3,900 commits behind and is kept only to read. This one is cut new from runtime2. The decisions are in `../summary.md`, the tests in `test.md`.

## Why

A value in a message is written whole. A csv with 40,000 rows, or a page of html, can fill the model's context, cost money for nothing, or fail the call. Ingi: "text can be anything, so when you do 'user: %text%' to the llm, it can blow up".

## What the developer gets

```plang
- read orders.csv, write to %orders%
- llm user: what is this data?, %orders%, write to %answer%
```

`%orders%` has 307 rows. The llm is given:

```
date, product, amount
1. 2026-01-01, apple, 200
2. 2026-01-01, pear, 120
3. 2026-01-02, bread, 450
---- 149 rows ----
153. 2026-06-13, milk, 310
154. 2026-06-14, bread, 450
155. 2026-06-14, apple, 180
---- 149 rows ----
305. 2026-12-23, pear, 90
306. 2026-12-24, milk, 310
307. 2026-12-24, apple, 240
```

- **Under its limit, a value goes as it is.** Ten lines of csv are never cut.
- **Over it, a csv or a list is a sample:** a few numbered lines from the first, the middle and the last, with the count between.
- **A long text in a cell is cut by the table's own limit,** also when the table is short.
- **A long text** goes up to its limit, then `--- 5,200 more characters ---`.
- **Html goes as it is under its limit.** Over it, it becomes md, and is cut only if that is still too long.
- **A secret is `****`,** named itself or inside something bigger.

A step says it for itself, and otherwise the app's setting counts:

```plang
- llm user: translate every line, %orders%, send all of it
- llm user: what is this data?, %orders%, trim the table at 500 rows
- set %!llm.setting.trim.table.max% = 500
```

What the step means decides, not its exact words: "all the rows", "don't cut it" and "send all of it" are one intent.

A calculation is plang's job, not the llm's. `send all of it` is for work that needs every row and that plang can't do itself, such as translating them.

## The limits

`%!llm.setting.trim%` is an object, with one object per type under it (Ingi). The names under each type and the numbers are my suggestions, except where the table says otherwise.

| Path | Default | What it says |
|---|---|---|
| `trim.table.max` | 100 | rows before it becomes a sample |
| `trim.table.sample` | 3 | rows from the first, the middle and the last, each |
| `trim.table.text` | 1,000 | characters in one cell (Ingi) |
| `trim.list.max`, `.sample`, `.text` | the same | the same, for a list |
| `trim.dict.max` | 100 | keys |
| `trim.dict.text` | 1,000 | characters in one value |
| `trim.text.max` | 100,000 | characters (Ingi, October) |
| `trim.html.max` | 100,000 | characters before it becomes md |
| `trim.html.as` | md | what it becomes |

A cell's limit counts in a short table too, so it is high enough to leave an ordinary comment whole.

## How it is built

Read on runtime2's code, 2026-12-24. The shape is the coder's; the owners below are the contract.

**The core is ready.** October's stages 3a and 3b were mostly about the core, and other branches have done that work since: a writer's kind is an object (`IWriter.Kind`), bytes say what they are (`Bytes(value, kind)`), `Owns` is gone, and every value reaches its writer through one member (`IWriter.Write(item)`).

```
app/module/llm/
  query.cs                      the step's option Trim, NEW
  writer.cs                     NEW: the llm's writer, View.Out
  type/trim/this.cs             NEW: %!llm.setting.trim%, one member per type
  type/trim/table/this.cs       NEW: a table's limits, and how it is trimmed
  type/trim/list/this.cs        NEW
  type/trim/dict/this.cs        NEW
  type/trim/text/this.cs        NEW
  type/trim/html/this.cs        NEW
```

1. **Each trim holds its limits and trims its own type.** The settings object and October's registry of pairs (input kind → llm) are one thing: `trim.table` is both where the limit is set and what cuts a table.
2. **The writer looks it up by what the value is:** its kind first (html), then its type (table, list, dict, text). No member for it: the value writes itself, as today. No `is`, no `switch`, and no list of types in the writer.
3. **A sample asks for the rows it shows, never all of them.** `list.At(index, context)` is O(log n) and the count is known (`type/item/list/this.cs`); a table's rows are by index. The columns are the shown rows' own.
4. **One place writes for an llm.** A message's content, a value inside its text, and a tool's answer (`OpenAi.Result`) all go through this writer.
5. **What the step wrote itself is never cut.** Only a value is.
6. **A message is trimmed once, when it is made.** The cache key, the debugger, the request and the kept conversation hold the same text, and a continued conversation is not trimmed again.
7. **Plang's own builder says `send all of it`.** A build must never lose a part of its prompt without a word.

**The step's limits go over the setting's, member by member.** `trim the table at 500 rows` keeps the app's own `trim.table.text`. The `limit` option doesn't do this today: a member the step leaves out takes the class's default (`llm/type/limit/this.cs`, `Create`), so `trim` can't copy it.

**Needs Ingi's yes before it is built:** a text that holds values renders through a text writer it makes itself (`type/item/text/this.cs`, `Rendered`), so the llm's writer never sees them. It needs one internal way to render into a writer it is handed. `sensitive` changes the same method (its 33), so this is read again after it.

## Stages

| # | What | Needs |
|---|---|---|
| 0 | **A trace, run, no code.** What an llm is given today for a text, a list, a dict, a csv, html and an image: as the whole content, inside a text, and as a tool's answer. "As it is" means what this shows. By report a dict as the whole content fails today, and a csv is written as json rows | `sensitive` merged |
| 1 | **A message's content is a value until it is made**, and the llm's writer writes it. Nothing is cut; every recorded llm test stays as it is | 0 |
| 2 | **Trim:** the setting, and table, list, dict and text | 1 |
| 3 | **The step says it:** `Trim` on `llm.query`, its teaching, and the builder's own steps | 2 |
| 4 | **Html becomes md over its limit.** A package is a choice for the architect, its build targets read first | 2 |
| 5 | **From October, to talk through again** (below) | `llm-provider` |

Stages 0 to 4 don't need `llm-provider`. October's stage 3 waited for it because an image needs a place in the provider.

## From October, not talked through again

Ingi agreed to these in October. Today's talk didn't touch them, so they are neither dropped nor confirmed.

- **An image goes by name:** the text keeps `%image%`, and the image goes once beside it.
- **A long value goes by name too,** over about 200 characters. It moves values that are under today's limits, so the two are read together first.
- **`%orders.trim%`** gives the view the llm gets. A text's `trim` takes away spaces today, so one word would do two things.
- **A list or a dict gives its columns and their types first.** The sample above shows the names, without the types.

## Demolition

- [ ] `OpenAi.Result`'s own text encode of a tool's answer.
- [ ] `message.Content` as a C# `string` (`llm/type/message/this.cs`).
- [ ] The plan and code of `origin/llm-writer`: `Writer`, `Table`, `%!llm.setting.length%`, `%!llm.setting.rows%`, `BeginText`/`EndText`. None of it is on runtime2.

## OBP

| New | Pattern | Check |
|---|---|---|
| a trim per type | a type per kind; the value's owner answers | the limit and the cutting are in one class |
| the lookup | a choice belongs on the element | a lookup by kind, then type; nothing asks what a value is |
| the sample | no needless walks | a test counts the rows read |
| the step over the setting | one question, one answer | one member answers a limit, whoever asks |
| the writer | the view says what may be seen, the writer how it looks | `View.Out`, no new view |

## Open

1. The names in the table above, and the numbers not marked Ingi's.
2. Several values in one message, each under its own limit, can still be too much together. MY SUGGESTION: no limit for the whole message; when the model refuses it as too long, the error names the largest value and the ways out.
3. A long list inside a dict: cut where it stands. How that looks inside json is settled at stage 2.
4. Whether turning html into md is the llm module's, or html's own (`%page% as md`), which is an addition to the core.
