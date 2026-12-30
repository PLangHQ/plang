# db-stage1, run 6: for the builder

**After the first review (b4a392e26), one thing to build:** `test/plan/db/module/db/setup/columnschange`, its `Setup`, with
`--build.setting.cache=skip`. Its `drop table old_users` has a `table` in the `.pr`, and `create`, `alter` and `drop` have none now
(your finding). No other `.pr` in `test/` is touched by the round. The rest below is as it was.

The build now checks every db step on the tables `Setup` makes, shows them to the writer, and writes in the `.pr` what a step
touches. How it judges: `Documentation/v0.2/build-checks.md`, "SQL".

## New

- **`build.table(Goal)`**, the builder's own. No step in words is ever built as it. `BuildGoal/Properties.goal` calls it first
  and the message then has, only when a db action is listed for a step:

```
This app's tables:
  orders(id INTEGER, product TEXT, user INTEGER)
  users(id INTEGER, name TEXT, email TEXT, phone TEXT, status TEXT)
```

- **The `.pr`**: `Sql` has `"properties": {"table": {"users": {"read": ["name", "phone"]}}}`. `create`, `alter` and `drop` have
  none. Never written by hand, and nothing in the answer can say it.
- **Teaching**: `select`, `insert or update`, `update` and `delete` take each name from those tables; a column nothing fits is
  written as the step says it.

## What stops a step now, and goes back to the writer

`SqlInvalid` (names the columns, or the tables), `SqlRefused`, `ValueUnread`, `FieldUnread`, `SqlValueMissing`, `SqlListUnread`,
`NothingUnique`, `SetupNotBuilt`, `SetupTwice`, `OutsideSetup`. Warnings: `ColumnNotSaid`, `TextNotSaid`, `ColumnNotUsed`,
`ColumnsUnknown`, `SetupChanged`.

## Before you build in `test/`

- **The keys can't be saved in `test/.data` as it stands.** A setting written there answers `SettingSignatureInvalid`: "setting
  'app.module.identity.setting' … stored row doesn't verify". The store is from Dec 29, before this run; one made new
  verifies from run to run. I haven't moved or deleted it. What to do with it is plang-me's or Ingi's to say.
- **Build the goals with a db step with `--build.setting.cache=skip`.** A saved step that has no `table` in its `.pr` and whose
  SQL still fits is kept as it is, so an ordinary build doesn't add it.
- Each small app's `Setup` is built first by itself; naming only `Start.goal` uses the saved `.pr` of its `Setup`.

## Seen with the real model (a throwaway app, English, one of each)

| Step | Answer |
|---|---|
| `select everything from user where the age is larger than 10` | `select * from users where age > @age` |
| `insert or update users, email=%email%, name=%name%` | right, with `on conflict do update` |
| `select birthday from users` | stopped, after the retry, with the columns named |
| `insert or update products, name=%name%` | stopped: each run would add a new row |

Not measured, and yours: 20 and 20 steps, and how often the warnings come on steps that are right. The brief's list for you
stands whole.
