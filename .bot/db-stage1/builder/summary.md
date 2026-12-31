# db-stage1, builder

**Version:** v16 (run 11, after the runtime2 merge and 058e502de). Detail in `v16/result.md`.

## What this is
The builder's last check of stage 1 before runtime2: stale builds, the refusal of a table only another data source
has, and the llm tests live.

## What was done
- Nothing stale; no teaching, template or `.pr` changed.
- The five steps: English 30/30 refused. Icelandic steps 1–4 refused. Step 5 with run 10's word `línurnar` ("lines")
  passed as a lone `variable.set(%!data%)` in 4 of 6 failing builds; refused 6/6 once steps 1–4 name their data
  source, and 30/30 with `raðirnar` ("rows").
- Since run 10's "Open": the coder now holds `Source` to the step's words.
- The 13 llm tests pass live, run as ordinary goals. `--test.setting.llm=live` needs the key in the environment, which
  my container must not have.

## Open
- For the backlog (C#): `write to %x%` alone passes the build checks when no reading action was offered.
- A lone Icelandic `teldu línurnar í notes` builds as `file.read`/`file.list`, with an `Unsure` warning.
- `test/.data`'s saved llm setting answers `SettingsUnreadable` (likely saved before the merge; not verified).

## Code example
```plang
- veldu gagnalindina shop
- teldu raðirnar í notes, skrifaðu í %count%    / refused: say it in the step, in data source users/%user.id%
- teldu línurnar í notes í gagnalindinni users/%user.id%, skrifaðu í %count%   / db.select(…, Source="users/%user.id%")
```
