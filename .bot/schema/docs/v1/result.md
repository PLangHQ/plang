# Result

17 of the 18 points are written. Point 16 waits for the coder's commit, which gives the words (`data-internals.md` "Truthiness", `module/condition/code/Default.cs`, `data/this.code.md`).

Beyond the list: `doc/variables.md`, `doc/conditions.md`, `docs/modules/assert.md` and `doc/verify.md` said a missing field reads as empty; `docs/modules/llm.md` said `Limit.retry` defaults to 0 (it is 1) and used `string`/`int` as types.

Run: `SchemaMissingTests`, 85 pass, and a throwaway probe (deleted) that showed `assert` stops on a missing field. The page's other behaviour is taken from the plan and its plang tests, which were not run here. XML comments on the branch's new public members were not checked.

## CHANGELOG
- A schema: `set %x% = %y% as file.schema.json`, the short form, `validate … as …`, a schema on an llm step.
- A field, key or row that isn't there stops the step that reads it.
- `%!error.details%` is `%!error.detail%`, a dict.
