# never-set docs — result (v1)

## CHANGELOG

- A step that reads a variable that was never set stops with `VariableNotFound`, in every kind of step. Writing it, listening to it (`on.event`) and asking whether it exists don't read it.
- A name of plang's own with nothing in play (`%!error%` with no error) is empty: it prints nothing and can be assigned. A name plang doesn't have (`%!app.nosuch%`) is an error.
- A null written in a call (`call Save phone=empty`) is null in the called goal.
- `add` and a field write on a name plang answers (`%Now%`, `%!error.x%`) are refused; a failed deep write stores nothing.
- `timeout after %t%` and `cache for %t%` with a value that isn't a duration stop before the action; a wrong-typed option answers the type's own error instead of a C# fault.

## Written

The auditor's six points: `doc/{variables,conditions,caching,timeouts,verify}.md`, `docs/modules/{variable,assert,error,cache}.md`, `Documentation/v0.2/{architecture,variables,data-internals,data-generic-design,module-reference-generation,builder-runtime,good_to_know}.md`, and `this.code.md` beside `text`, `source`, `shortcut` and `data`.

## Checked

Read against the code at b8ffbc311. `./dev.sh build` exit 0; `plang --test`: 342 total, 341 pass, 0 fail, 1 skipped. New doc examples were not built as programs of their own; their forms are the ones in `test/plan/never-set/`. No C# suite run by me.

## Seen, not changed

- `Documentation/v0.2/variables.md` and `data-internals.md` "the variable-name carrier" describe older C# shapes (`DynamicData` system variables, a `Variable` record). Older than this branch.
- The teaching under `os/system/modules` was not touched.
