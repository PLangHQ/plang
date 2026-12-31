# v41: coder v45 and builder v22 reviewed: FAIL, for the coder

Code `e5a29fb2b`. v40's finding is fixed. The fix also made `Cover` accept wrong answers that it refused before, in any
step, with or without events.

Pattern: one question, one answer. "Does the answer hold this variable of the step?" A variable written only inside a path
that the step writes itself is not the one the step writes on its own.

## PLang/app/goal/step/this.Validate.cs

### 1. A variable the answer drops passes when the step also writes it inside a path (major, new in v45)

`this.Validate.cs:59-67`. `answered` holds every variable inside every path of the answer, and `Named` takes any of them as
the step's own.

| Step | Answer | v44 | v45 |
|---|---|---|---|
| `set %seen[%i%]% = %i%` | `variable.set(Name=%seen[%i%]%, Value=true)` | refused | **accepted** |
| `write out %i% and %names[%i%]%` | `output.write(Data=%names[%i%]%)` | refused | **accepted** |

Both run with a throwaway test on v45 and on the file from `ab11341aa`. The first saves `true` where the step says `%i%`,
with no word.

**Root fix (tried):** the insides of an answer's variable count only when that path is not one the step writes itself.

```csharp
var answered = code.Variable.Concat(code.Variable.Where(a => !step.Variable.Contains(a)).SelectMany(Written)).Distinct().ToList();
```

With that line: both rows are refused, `%i%` given as the value and `write out %names[%i%]%` are accepted, and `EventTests`
is 160 of 160 (the per-user path and `[%name%]` still build). Test: the two rows of the table, seen red first.

What it does not close, and needs nothing: an event path plus a dropped argument that names the same variable
(`... in data source users/%user.id%, call Check id=%user.id%`). The path holds the variable, and `Cover` never counted how
many times a step writes one.

### 2. OBP, shape smell "stray helper" (minor, fold into the same fix)

`this.Validate.cs:142-147`. `Written(variable)` walks `variable.Code` hops from outside the variable; it should be
`variable.Written`. The same walk over `hop.Inside` is already on the variable twice (`type/item/variable/this.cs:133-135`,
`:187`). `internal` on `variable` is no addition to a locked surface.

- Call sites that collapse: `:59`, `:60`.
- The parse of `hop.Text` for a text key (`["users/%user.id%"]`) is the part only `Written` does; it moves with it.

### Older, in a touched file (nit, from before this branch)

`:23-26`: a list made to hold one error, then joined and indexed. `invalid.Message`, `invalid.Key`, `invalid.Status` say it;
`list = [invalid]` stays.

### Other shape smells on the diff

glued name, creative name, naked collection, middleman, fork, second answer, eager placement, verb+noun: none new.

## PLang.Tests/Modules/App/Modules/db/EventTests.cs

Clean. Words that hold the variable, and the refusals are there. It has no case where a variable stands both on its own and
inside a path, which is how finding 1 passed.

## Documentation/v0.2/build-checks.md

The `%variable%` row says an inside variable "counts as named, on both sides". It needs the limit of finding 1 when fixed.

## Builder v22

No teaching and no production code changed. Nothing for the builder. Its backlog note (a misspelled table under
`before delete` is saved under the nearest name) is worth security's eye: a guard can end up on another table than the one
written.

## Gate and bench

- Not run again: the coder's `./dev.sh full` on 395e050aef (one known red).
- Bench not run: the diff is build-time only and no part of the bench runs `Cover`. v40's db rows stand (planghost).

## Verdict: NEEDS WORK → coder
