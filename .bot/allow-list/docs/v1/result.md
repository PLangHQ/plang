# docs v1: allow-list

CHANGELOG:
- **Breaking:** a step that calls a goal by a name in a variable lists the goals it may call (`call %name%, allow ShowPrice, /shop/*`). Without the list it stops with `AllowMissing`. Add the list and build again.
- A list is always held to. No variable may stand in it (`AllowNotWritten`); a parent's goal is written by name (`ParentGoalNotWritten`); a name off the list is `GoalNotAllowed`.
- The build warns about a call with no list or a variable in it.

`doc/verify.md` row 91 is a record of a run with `call %which%` and no list; left as recorded.

Read from the code at 244aea885; not built or run.
