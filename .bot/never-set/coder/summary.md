# never-set, coder

**Version:** v1, stage 1 of 3.

## What this is
A step that reads a variable that was never set stops with `VariableNotFound`, naming it, whatever the step does. Before,
many steps went on with nothing (`assert %x% is null` passed on a misspelled name).

## What was done
- `type/item/variable/this.cs`: `Missing` (why a step can't read it) and `Unreached` (why it read to nothing). One of the
  program's names is asked by its name in the memory; one of plang's own by its whole path.
- `goal/step/action/this.cs`: `Missing`, asked in the dispatch before the handler starts. `type/property/this.cs` finds
  the variables an option names, a call's rows included; a slot that holds a name (`IsName`) is left out.
- `event/clause/this.cs`: a clause asks before its moment. With a failure in play, the missing variable joins that
  failure's list. What a clause answers is recorded on the frame, so the step's `on error` takes it.
- plang's own names with nothing in them are null: `%!error%`, `%!event%`, `%!test%`, and a member of one.
- A null given to a call binds null; an argument the model left out is there with no value.

## Example
```
- write out "Hi %nme%"        → VariableNotFound: Variable %nme% is not set …
- write out "Last: %!error%"  → prints "Last: "
```

## Left
- F3c is red: `app.Version` isn't a member plang lists, so `%!version%` names nothing, set or not. Listing it adds to the
  locked core: the architect's to decide.
- `SecurityFixTests.Template_UnsetBangVar_StaysAsWritten` pins the text rule the plan removes.
- Two plang tests wait for a rebuild: `TextForEachDoesNotIterateChars`, `ForeachDictionary` (no loop item in the .pr).
- Stage 2 (J, 6 red) and stage 3 (K, 9 red).
