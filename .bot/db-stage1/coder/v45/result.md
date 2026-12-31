# v45: what was changed

`Cover` in `PLang/app/goal/step/this.Validate.cs` has a local function, `Written`: a variable, and those written inside its path. No member was added
anywhere. All four of its checks on variables read it.

| The step's words | The answer | Is |
|---|---|---|
| `... in data source users/%user.id%` | `%!db.source["users/%user.id%"].table["items"].on.insert%` | built |
| `after that of %name%` | `%!db.table[%name%].on.insert%`, and six more paths | built, with the warning `EventUnreached` |
| `... in data source users/%user.id%` | `source["shop"]`, `source["users/5"]`, `source["users/%name%"]`, `table["items"]` with no source | refused |
| the same | the right source, and a table that isn't there (`itmes`) | refused |
| `after insert into items` | `[%name%]`, `[name]` or `users/%user.id%` in the path | refused: it isn't in the step |

- **It holds for every path**, not only an event's: `%rows[%i%]%` now says `%i%`, and is refused when the step has no `%i%`.
- **When it runs** nothing is changed, and `on/event.cs` isn't touched.

Tests in `EventTests`: 12 cases were red before the fix, and none is after it (160). The rest of the table was right already, and is held.
`APathWithAVariableInIt_Builds_WithAWarning` had words that didn't name `%name%`; now they do.

Smells checked on the diff: glued name, creative name, second answer, stray helper, fork. No hit. New name: `Written` (local).
