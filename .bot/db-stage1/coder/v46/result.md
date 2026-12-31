# v46: what was changed

| Step | Answer | v45 | v46 |
|---|---|---|---|
| `set %seen[%i%]% = %i%` | `variable.set(Name=%seen[%i%]%, Value=true)` | built | refused: `%i%` is in the step but not in your answer |
| `write out %i% and %names[%i%]%` | `output.write(Data=%names[%i%]%)` | built | refused, the same |
| `write out %i% and %names["n/%i%"]%` | `output.write(Data=%names["n/%i%"]%)` | built | refused, the same |
| `set %seen[%i%]% = %i%` | `variable.set(Name=%seen[%i%]%, Value=%i%)` | built | built |
| `write out %names[%i%]%` | `output.write(Data=%names[%i%]%)` | built | built |

- **`Cover`** (`PLang/app/goal/step/this.Validate.cs`): the insides of an answer's variable count only when the step doesn't write that path itself.
- **`variable.Inside`** (`PLang/app/type/item/variable/this.cs`, internal): the variables written inside its path, the walk that was `Written` in `Cover`.
  It is called what a hop calls its own; `Written` is taken on the variable, by what a write answers. The two walks that were there read a hop's
  `Inside` alone and stay so: they ask what a run reads, and a text key is taken as written there.
- **`Validate`** reads its one error, with no list to join.

**Not caught, as the review says:** `... in data source users/%user.id%, call Check id=%user.id%` answered with the path and no `id`. How many times a
step writes a variable was never counted.

Tests: `MatchTests.AVariableTheStepWritesAloneAndInsideAPath_IsInTheAnswerTwice`, five rows; the three refused ones were red before the fix.

Smells checked on the diff: stray helper (fixed), glued name, creative name, second answer, fork. No hit. New name: `Inside` on the variable.
