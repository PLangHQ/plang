# never-set, coder

**Version:** v1, stages 1 to 3 written. Review of stage 1 is still to come.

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
- `error.IsFault`: a C# fault, an exception plang didn't raise. When an action ends in one and an option the step gave was
  refused by its type, the dispatch answers the refusal, the fault in its list.
- `on.timeout` and `on.cache` open their duration before the action (`Duration.Use`).

## Example
```
- write out "Hi %nme%"        → VariableNotFound: Variable %nme% is not set …
- write out "Last: %!error%"  → prints "Last: "
- wait %t%   (%t% = "abc")    → DurationParseFailed
```

## Left
Three tests pin something else than the plan and wait for the architect:
- `ADictAnsweredForTheBirth_EndsAWriteTwoLevelsDown`: a set event for the empty dict itself.
- `Get_NonexistentVariable_ReturnsNull`: `variable.get` succeeding with nothing.
- `K5_…`: writes `Duration=60000`; a number is no duration. With `"60s"` it passes.

Two plang tests wait for a rebuild: `TextForEachDoesNotIterateChars`, `ForeachDictionary` (no loop item in the .pr).
