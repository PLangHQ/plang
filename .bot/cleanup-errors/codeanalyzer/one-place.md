# One place for "an option that couldn't be read"

Reading and counting only, at the tip of `cleanup-errors`. Beside `options.md` (73 rows).

**Verdict: the candidate holds, but not on `Data<T>`.** A typed read that throws stops the action before it acts, and the
generated dispatcher already answers the exception whole (`Emission/Action/this.cs:450`). It falls on three things, below.
It covers 41 of the 73 rows; the other 32 never go through a typed `Value()`.

## 1. What it breaks — every reader that wants the failure as a value

A throwing `Value()` makes each of these either wrong or dead:

| reader | sites | what happens |
|---|---|---|
| `Given()` (`data/this.cs:431,842`) | 3 callers (`channel/set.cs:36`, `variable/set.cs:148`, `actor/list/this.cs:40`) | `Given` is "the carrier, its `Success` says"; a throw ends it |
| `Use(then)` (`:470,853`) | 81 call sites (every `X.Use(...)`; one definition each, typed and untyped) | `Use` is "the carrier itself, its error the answer"; it calls `Value()` and would need the quiet read |
| `EmitCheck` / `EmitParse` (`Emission/Property/Data/this.cs:209,237`) | every action with a typed literal slot | they `await X.Value()` and then ask `X.Success` to collect `__declined`; a throw ends the collection |
| `Validate()` / `Build()` | 17 files; the ones that read a slot directly: `on/error.cs:38,40`, `variable/set.cs`, `llm/query.cs` | **build time.** An unset `%n%` is normal there (it is set at run); today it reads null and the check skips it. A throw fails the build of a correct program |
| handlers that read `X.Success` after `X.Value()` | 16 (`archive/code/Default.cs` ×6, `http/code/Default.cs:165,175`, `llm/code/OpenAi.cs:101,102`, `variable/set.cs:133`, `setting/save.cs:20`, `setting/remove.cs:17`, `snapshot/resume.cs:40`, …) | not broken: they become dead and go (good) |

So two reads must exist: a throwing one for the handler and a quiet one (today's) for `Given`, `Use`, the generated Check/Parse and build-time reads.
That is two paths to one operation (the **fork** smell), unless the quiet read is the one under the name `Value()` and the throwing one is new — which is the same question asked the other way.

## 2. Is a slot told apart from any other `Data<T>`?

**No.** A slot is born in generated code (`action[name].Data(context).As<T>()`, `Emission/Property/Data/this.cs:167`; the ctor's `Uninitialized`) as the same `Data<T>` every typed ask makes.
Nothing on it says "an option the step gave". If the throw sits on `Data<T>.Value()` it reaches **every** typed Data: 55 files outside `module/` use `Data<T>` and ~23 read it
tolerantly on purpose (`goal/list/this.cs:301,359,372` skip a goal that can't be read and go on; `this.cs:434`; `directory/this.cs:55`), plus 1,684 `.Value()` in the tests. That is not an option.
So it needs a marker made **only by the generator**: a subtype (`data.option<T>`, what a given option is) or a flag. A flag is the smell "a flag means an owner is missing"; the owner is the option.
**It is a new type on `data`, which is locked core.** Cost of the subtype: every place that makes a slot (the generator's three emissions) and none outside.

## 3. The rows that never go through a typed `Value()`

- **`ToBooleanAsync` (15 rows):** Header, DefaultHeaders, Schema, Format, Tool, Parameter (terminal), Clean, Environment, Keep, IsFile, FixSuggestion, Parallel ×2, Type, `Ignore`. A failed read is falsy *by design* (`Held`, `data/this.cs:677`; it is the question's door). These are presence-then-value
  pairs (`!await X.ToBooleanAsync() ? null : await X.Value()`): the fix is `X.HasValue ? await X.Value() : null`, and for a bool slot `await X.Value()`. A handler edit per site (~20), **no guard line**; the throw then does the rest.
- **`Peek` (2 rows):** timer.end Name, and goal channel `Create` (unconfirmed). Read by `Value()` instead.
- **Plain `Data` (16 rows):** assert 4–13, the operators 14–17, on.cancel Value, throw Data. These are questions or whole values; an unset var is null by design and a failure is `Success`. They stay per site, the coder's current work.

So: 41 typed-`Value()` rows are covered at the door (no handler edit); 16 become covered after an edit that is a simplification, not a guard; 16 stay where they are.

## 4. Reads after the action has answered

Slot reads outside `Start()`: `on.error` `Catch` / `MatchesError` / `Retry` (`:61–183`), `on.cache` `Begin` / `End`, `on.timeout` `Begin`, and `llm.query.IsStreamed`. They run from the event machinery, and
`goal/step/action/this.cs:364` catches `AppException` there and answers it as the step's error: they land as the event's answer, which is where the coder's `MatchesError` fix puts them anyway.
No handler reads a slot on a thread of its own after `Start()` returned: the callbacks (`OnOutput`, `OnProgress`, `OnStream`) are read once at the start and carried as values. The background loops in `screen` / `window` catch `AppException` and report (`Window.cs:166,174`).
No case falls here.

## What it comes to

It falls on **(1) the quiet readers** and **(2) the birth marker**; (3) and (4) do not stop it. The shape that holds all of it:

1. `data.option<T> : Data<T>`, made only by the generator for a **given** slot (a row of the step); `Value()` on it throws `AppException(Error)` when the read failed.
   An absent slot stays the plain `Uninitialized` (answers null, as today).
2. `Given`, `Use`, the generated Check/Parse and build-time reads take the quiet read — one internal member, not a second public door.
3. The 20 `ToBooleanAsync` / `Peek` sites move to `HasValue` / `Value()`.

**What it removes:** the guard at 41 rows, the `X == null ? null : …` test at ~70 (dead today), the 16 `X.Success` checks, and the analyzer I proposed.
**What it adds:** one type and one internal member on `data` (locked core), and the line between a *question* (the quiet read; `ToBooleanAsync`, `Held`, `Compare`) and a *use* (the throw) — which is the line the table's case 1 needs anyway.
**What I could not settle by reading:** whether the build-time `Validate()`/`Build()` reads of an *option subtype* are all through `Use`/`HasVariable`/`Peek` (I found direct `Value()` in three files) — a build must not fail on an unset `%n%`; that one wants a test before any of it.

If Ingi says an unset `%var%` in an option does *not* stop the step, none of this is built: the rule would then be "a failed read, not an unset one", and `option<T>` throws only for `Success` false with an error other than `VariableNotFound`.
