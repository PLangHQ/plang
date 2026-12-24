# never-set, coder

**Version:** v1, stages 1 to 3 written, both reviews answered.

## What this is
A step that reads a variable that was never set stops with `VariableNotFound`, naming it, whatever the step does. Before,
many steps went on with nothing (`assert %x% is null` passed on a misspelled name).

## What was done
**Stage 1, the check**
- `type/item/variable/this.cs`: `Missing` (why a step can't read it) and `Unreached` (why it read to nothing). One of the
  program's names is asked by its name in the memory; one of plang's own by its whole path.
- `goal/step/action/this.cs`: `Missing`, asked in the dispatch before the handler starts. `type/property/this.cs` finds
  the variables an option names, a call's rows included; a slot that holds a name (`IsName`) is left out.
- An action that takes a variable by its name and reads it asks too: `variable.Use`, `variable.Change`, `variable.get`.
- `event/clause/this.cs`: a clause asks before its moment. With a failure in play, the missing variable joins that
  failure's list. What a clause answers is recorded on the frame, so the step's `on error` takes it.
- plang's own names with nothing in them are null: `%!error%`, `%!event%`, `%!test%`, and a member of one.
- A null given to a call binds null; an argument the model left out is there with no value.

**Stage 2, a failed write changes nothing**
- The empty dict a member write needs is made in the write's own Data (`code/Variable.cs`, `Write`) and stored whole by
  the memory's `Replace`, only if the name still holds nothing. A set event runs once, with the finished value.
- `variable/list/this.cs`: `Refused` refuses a write into a name plang answers itself; `Landed` is what a write starts on.

**Stage 3, an option of the wrong type**
- The action's `Dispatch` is the one place its exceptions are caught (the generated `Start` catches none). When it ends in
  a C# fault and an option couldn't be read, that read's error is the answer, unchanged; the fault is on the frame first.
- `on.timeout` and `on.cache` open their duration before the action (`Duration.Use`).

## Example
```
- write out "Hi %nme%"        → VariableNotFound: Variable %nme% is not set …
- write out "Last: %!error%"  → prints "Last: "
- wait %t%   (%t% = "abc")    → DurationParseFailed
```

**Stage 1's review**
- `code.Runs` answers whether reading a variable runs something (a method, a goal of plang's, also inside an index). Such
  a path is read once, by the action.
- `error/VariableNotFound.cs` is the error a variable answers; a text throws it in an `AppException`.
- A text stops with the error of a variable whose read failed, or that holds a failure (`text.Rendered`); `data.Rendered`
  answers any error a render throws.

**The review of stages 2 and 3**
- `code/Variable.cs`: `Stands` says whether a write into a `!` name lands where its value stands (held by the memory, or
  answered by plang); `Land` does it, and refuses with `VariableNotWritable` what nothing would keep (`%!error.x%`). Any
  other `!` name (`%!foo%`) is written as the program's own, so a failed write leaves nothing.
- `Index.Resolve` asks the key's `Missing`: a never-set `%i%` is `VariableNotFound`, one holding nothing `IndexNotSet`.

## Left
Two tests wait for the architect: J9's `%!goal.x%` row (the goal keeps the property, and it reads back) and
`GeneratedExecuteAsync_WrapsRunInTryCatch` (pins the generated catch, which is gone). The old static helpers in `OpenAi.cs` wait for a decision on whether they ride this branch.
