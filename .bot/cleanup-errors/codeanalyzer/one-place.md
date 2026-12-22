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

---

# A or B (after Ingi's ruling: a never-set variable named by an option stops the step; set-but-null is allowed; `if` / `assert` keep null)

**Correction first.** Agreed: `EmitCheck` is build time only (`IClass.Check`'s one caller is `goal/step/action/this.Scope.cs:18`); the run is `Resolve` → `Stale` (`Parse`, its `Stale` verdict only) → `Start` (`goal/step/action/this.cs:349-361`).
`options.md` is fixed: a set variable of the wrong type reads as null at run too. Every row on a number, duration, bool, choice, path, list, dict or action slot gets that third trigger (about 60 of 73); text slots don't.
It also weakens what I wrote above (§1, "EmitCheck … collects `__declined`"): that is build-time collection, not a run-time reader of slots.

## B — names looked up between `Resolve` and `Start`

Mechanics found in the code: a row's variables are written on the row (`"variable":[{"text":"%goal%","code":[{"variable":"goal"}]}]`, `buildgoal.pr`); for a **list or dict value the names are on the inner rows, not on the outer one**
(the `Parameter` row there carries none), so B walks the value's rows. The names are fixed at build, so the list of root names per action is computed **once** (`_names ??=`, as `_stale` is) and a run only looks them up.
The lookup is `context.Variable.Contains(name)` (`variable/list/this.cs:313`: current frame, this memory, its outer memory, system names): sync, opens nothing, reads no file, takes the root only (`%file.x%` looks up `file`). No new member.

**What it breaks, and the exemption each needs:**

| case | breaks? | what B does |
|---|---|---|
| `call Foo cc=%cc%`, `%cc%` unset (`ReturnTests.AParameterNamingAnUnsetVariable_DoesNotFailTheCall`, `…IsUnsetInTheCallee_…`) | **yes, if B walks it** | exempt a `[Records]` slot: three have it — `goal.call` Parameter, `window.call` Parameter, `ui.render` Parameter. The first two are "handed to a callee, a reference to nothing leaves it unset" by decision; **`ui.render` is not a callee** (row 48: a blank page) — it is yours to rule whether it keeps the exemption |
| name slots (`write to %x%`, `foreach … item=%i%`, `Data<variable>`) | yes | skip a slot whose type is `variable`: it names a variable to write or read, never its value |
| plain `Data` / open `item` slots (variable.set Value, return, write, assert, `if` operands) | yes | skip plain `Data` and `item`: these are values handed on and questions; the generator already splits them (`IsLiteralSlot`, `Emission/Property/Data/this.cs:195`) |
| a body or recovery whose variables are set later (`on error call X e=%!error%`) | no | an action / action-list slot's own `Variable` is empty (only `source`, `text`, `variable` override it): nothing to look up. Only walk `list` / `dict` **values**, never a program type |
| `%!error%`, `%!app.x%`, `%!data%` | yes | skip a root that starts with `!`: computed, read by `Variable.Start`, not stored |
| `%file.x%` where the lookup reads the file | no | the lookup takes `file` only; `Contains` opens nothing |
| **a clause action: `on.error`, `on.cache`, `on.timeout`** | **yes** | their slots are read when the event *fires* (`Catch`, `Begin`/`End`), not at the step that binds them; `retry %n% times` with `%n%` set between the binding and the failure works today and B at the binding would refuse it. B must run **at the fire** for these three (one call each to the action's name check), and not at their `Start`. The same holds for any later clause |
| a variable set by an earlier action of the same step | no | B runs per action at its own dispatch, after the earlier ones |
| a retry | no | each attempt dispatches again; same answer |
| `%a.b%`, `a` set, `b` missing | not covered | a hop failure is a failed read, not an unset name; B takes the root |
| a variable set to null | allowed | `Contains` is true for a row holding null |

**Cost on a warm run:** in the 346 actions of the builder's goals and the module tests, 365 rows carry a variable list (nested rows included): about **one name per action**, most actions none.
Per dispatch that is one `Contains` per name: a current-frame dictionary lookup, this memory's dictionary, then the outer memory's (a task's caller's), and the system-name set last. No allocation, no `await`.
The names list is built once per action and kept. I have **not benched it**; it is for the A B A B on the request bench once built, and I'd expect it inside the sub request's ±0.15 ms band.

## Is A needed once B is there?

**No.** B covers what A did for the rows that matter most, and more: unset → stops, in every row on a typed slot, including the `ToBooleanAsync` and `Peek` rows (15) that A needed 20 handler edits for, and the template-names-an-unset-variable rows.
It needs no new type, no quiet read, no handler edit. What B leaves is exactly:

1. a variable that is **set but wrong for its slot** (`timeout %t%`, `%t%` = "abc"; about 60 rows could meet it),
2. a value that is **there but can't be read** (a file that fails to open, a bad scheme, a `%a.b%` hop),

and the plain-`Data` rows (assert, operators) that you gave to the coder.

**The small thing for (1):** run the generated `Check()` at the dispatch too, for the typed slots whose row is a whole `%variable%` the store holds, between `Resolve` and `Stale` (the same method, called at the other moment: one line in `DispatchAsync`, no new member).
It refuses with `PropertyType`, which is the error the build already gives. Its cost is the one real question: it opens the value (a typed conversion) once more than the handler will, so for a variable holding a file reference it would read the file twice if `Value()` doesn't keep it.
Gate it to what is cheap: **only when the held item is a plain parsed value** (text, number, a literal), never a reference (`file`, `url`) or a template. I'd measure the conversion first; if it is more than noise, gate by the slot's type (number, duration, bool, choice — the types where "abc" fails).
(2) stays a worse message in a small set of rows; if it ever matters, `option<T>` is still the way, and B makes it a later, separate decision rather than a prerequisite.

**Order:** B (with the three clause exemptions and the `[Records]` ruling), then `Check()` at run behind a measure; A only if (2) turns out to matter.

## What I could not settle by reading

- That a list/dict value's inner rows always carry their own `variable` list (the one `.pr` I read does; a dict nested in a list I did not see). One C# test: a `list` of `dict` naming an unset variable, expecting the refusal.
- Whether `Contains` sees a variable a *caller's* frame supplies to a task or an isolated tool-call frame (`frame.TryGet` is the current frame; `Find` is what `Get` uses and `Contains` is `Find` plus the system names). A test with `call … in parallel` and an llm tool call naming a parameter.
