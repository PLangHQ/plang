# db-stage1, builder

**Version:** v15 (run 10, the last of stage 1, after codeanalyzer v34). The measure is in `v14/result.md`.

## What this is
The words the llm is taught for data sources and `where`, the last plang tests built, and the measure of both.

## What was done
- `os/system/modules/db/module.notes.md`: what holds for every db action. Notes and examples for `source`, `set`,
  `remove`. `on/cache` says a goal's own data source isn't in the key.
- Module notes now reach the writer (`properties.template`), and no longer the decider's state.
- Measured: every group right at the first answer in both languages; group 12 30/30 after one added sentence.
- All stale tests built, the five old `.pr` rebuilt.
- Review: codeanalyzer v34 confirmed the two faults the builder reported; the coder fixed them in b95ff7bc4. v15 took
  out of `AStepAddedBetween` the step that served only the C# walk. It is green.
- Counts: the coder's gate on b95ff7bc4 has `plang --test` at 586 pass, 0 fail, 0 stale, 1 skipped.

## Open, for the architect or security
Nothing in code holds `Source` to the step's words; `DataSourceUnfit` goes to the writer. Only the teaching stops it,
and a miss writes to the program's own database without a word.

## Code example
```plang
- select * from notes                     / in a goal set to shop: the build stops, "say it in the step"
- select * from notes in data source users/%user.id%   / db.select(…, Source="users/%user.id%")
- select * from fruit where name does not contain apple / (instr(lower(name), lower(@part)) > 0) is not true
```
