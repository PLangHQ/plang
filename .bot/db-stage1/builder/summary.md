# db-stage1, builder

**Version:** v14 (run 10, the last of stage 1). Full numbers: `v14/result.md`.

## What this is
The words the llm is taught for data sources and `where`, the last plang tests built, and the measure of both.

## What was done
- `os/system/modules/db/module.notes.md`: what holds for every db action. Notes and examples for `source`, `set`,
  `remove`. `on/cache` says a goal's own data source isn't in the key.
- Module notes now reach the writer (`properties.template`), and no longer the decider's state.
- Measured: every group right at the first answer in both languages; group 12 30/30 after one added sentence.
- All stale tests built, the five old `.pr` rebuilt. `plang --test`: 585 pass, 1 fail, 0 stale, 1 skipped.

## Open, for the coder
1. `setup/AStepAddedBetween` is red: an added setup step doesn't run for a second app in one process (`IsReady`).
2. Nothing in code holds `Source` to the step's words; `DataSourceUnfit` goes to the writer. Only teaching stops it.
3. `like '\%apple\%'` warns `TextNotSaid` though the step says it.

## Code example
```plang
- select * from notes                     / in a goal set to shop: the build stops, "say it in the step"
- select * from notes in data source users/%user.id%   / db.select(…, Source="users/%user.id%")
- select * from fruit where name does not contain apple / (instr(lower(name), lower(@part)) > 0) is not true
```
