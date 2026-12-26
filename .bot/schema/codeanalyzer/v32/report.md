# v32 — stage 8

Run at 4daa5ff09 (rows and `Hop.Of` again at 05918a385). Probes and mutations in throwaway copies, a dummy key, all removed.

## Verdict: FAIL

A right goal is stopped in one shape (finding 1, ruled 212, being mended). The rest is small.

## Findings, by pattern

**One question, one answer on the element**

1. **A field that `properties` declares and an `anyOf` option adds to** — `%form.pay.card%` is read by the run and refused by
   the build ("`%form.pay%` (a dict: kind) has no 'card'"), a write too. `schema.@this.Of(name)` (`type/schema/this.cs:160`)
   joins `then` and `else` but no option of an `anyOf`, and the field's own type is closed. Nine shapes: the second option
   fits; told apart by a `const`; `anyOf` under `then`; `then` under `anyOf`; on rows; in a row; a `$ref`'d field; two levels
   down; `additionalProperties` refined. `then`, `else`, `allOf` are right. One line tried first in `Property.Of`'s field
   answer, `if (type.Schema?.Naming(Name, isField: true).Count > 0) return Types["item"];`: no false stop, the 954 refusals
   the run agrees with stay, `SchemaBuildTests` as before. Its cost: a misspelling under such a field builds.

**A choice belongs on the element**

2. `goal/step/pick/list/this.cs:359-396` `Code` picks the action by its name (`"loop.foreach"`, `"variable.set"`) and carries
   the set's own state in three locals (`kept`, `option`, `answers`). The better owner is there already: its neighbour asks
   `action.Prefill(line, call)` of a `pick.line`, and `Know(List<string>, …)` is virtual too. `Know` on the line, `keep`
   overriding it, and the line writing what is kept last (with `Value=%!data%` when something answered before it).
3. `type/item/variable/code/Property.cs` `Of`: `type.Name == "list"` tells a type by its name.

**Readability**

4. `goal/step/action/this.cs:459` `Missing`: a `??`, a `CompareExchange` and a second `??` in a `foreach` header. The helper
   that was there, a property or a local, reads.
5. `module/variable/set.cs` `Scope`: seven arms of `if`/`else if` over `type`, `isTyped` and `Value`. `Reader.cs:139`: a
   `throw` inside two `??` and a ternary.

**Tests**

6. **A condition's `IsGate` has no test.** `IsGate => false` leaves Runtime (1,555), Wire (698) and `SchemaBuildTests` green.
   Inline bodies have braces (`action.Scope` makes its own `body`), so it is only the flat form: a step's certain picks,
   before the LLM. A row in `ScopeTests` would hold it.
7. Four built test goals now stop, rightly, but each tests the run's refusal, so none can be rebuilt:
   `AFieldTheSchemaDoesntHave`, `AnAddressNotSent`, `TheShortFormMakesTheFields`, `ATypeMisspeltIsNotFreeWords`. To the test
   designer (212).

## What was asked

- **Is a right goal stopped?** A real build walks a goal only when a step of it is open, so each built goal was walked as if
  one were: 592 `.pr`, 810 goals, 2,884 steps, before stage 8 and after. Before: no stop. After: the four of finding 7,
  nothing under `os/`. No `.pr` failed to read. To be run again when 211 and 212 are in.
- **Rows 16 and 17's field cases, the rule off:** with `body.Leave` doing nothing, all six "may not have run" rows of `S816`
  are red, the four field cases too. (`IsGate` alone turns none: finding 6.)
- **`Hop.Of`:** every public member name a value class has, on eleven places of a schema'd value (3,548 asks): the build and
  the run agree. `then`, `else`, `allOf`, `$ref` with more beside it, `additionalProperties`, a field named `count`/`type`,
  indexes: agree. `anyOf` under a declared field: finding 1. `is empty` of a field neither has stops the run too (`S27`).
- **The action frame:** nothing the walk binds is lost: the frame has no variables of its own (its store is for the diff).
  A loop's item is only for an inline body (indented steps under `foreach` aren't plang), and `S804` has it.
- **`Leave` (197):** every action started from C# is composed. One thing by reading, not run: a composed `goal.Call` (the
  permission ask, an event's goal) still runs a goal whose own actions leave their answers. After success the outer answer
  overwrites them; after a failure an `on error` sees them. Events are 199; the permission ask is not in its words.
- **`Code`:** finding 2.
