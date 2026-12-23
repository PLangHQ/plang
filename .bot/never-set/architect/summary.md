# never-set: the architect's log

Cut from runtime2 aec406663 (the merge of `build-checks`), 2026-12-23. No plan written or sent yet: the shape below is being checked, and one question is with Ingi.

## What this is

`run git push %branch%`, with `%branch%` never set, runs plain `git` today: an option that can't be read acts as one the step left out. After this branch the step stops and names the variable.

## Decisions

| # | Decision | Whose |
|---|---|---|
| 1 | A `%!…%` name that is real and holds nothing now (`%!error%` with no error) prints nothing in a text, and an option may name it. Today a text prints the name itself. | Ingi, 2026-12-23: "yes agree, it's basically empty/null, so as you suggest" |

From before the branch (in the backlog, with his words): an option naming a variable that was never set stops the step; empty and null are allowed; `if` and `assert` keep null for one never set; `call Foo cc=%cc%` passes it on unset; a `%!app…%` name that doesn't exist is an error (2026-10-12), in this branch (2026-12-23).

## The shape, by reading, not yet run

**An option is settled before its action runs.** `data.Settle()` (`PLang/app/data/this.cs:150`, typed at `:811`) already does what the check needs, and a `set`, a call's parameters, a loop's item and an action's exit already go through it:

- a whole variable answers what it names, its content still unread; one that names nothing answers no value, failed with VariableNotFound;
- a text or a list holding variables renders, and a name it can't read is the failure;
- a typed slot's value is made into the slot's type, and one the type declines answers why.

So one call covers a variable never set, a path that isn't there (`%order.branch%`), a `%!app.nosuch%`, and a value of the wrong type. It replaces the backlog's shape (collect each option's names once per program, look each up with `Contains`, then ask the build's `Check` at run too).

What it must keep:

- **Only at a run.** `Resolve` is shared: the dispatch calls it, and so does `Bind`, which the build asks (`this.Scope.cs:16`, `this.Build.cs:37`, `this.Validate.cs:78`), where nothing is set.
- **A clause settles when it fires.** `event/clause/this.cs:54` binds `on error`, `on cache` and `on timeout` at the fire, so `retry %n% times` may have `%n%` set after the step that holds it.
- **Not settled:** a plain `Data` slot and an open `item` slot (values handed on, and questions), a slot that names a variable, the parameters of `goal.call` and `window.call`, an action or a list of actions. `ui.render`'s parameters are settled.

**A real name with nothing in it answers null, not unset** (decision 1). By reading these answer unset today: `current` on a node (`type/node/current/this.cs:17`) and a member read past it (`:38`), the event in play (`event/list/this.cs:41`), a shortcut whose goal answers unset (`shortcut/this.cs:62`). A null already prints nothing in a text (`type/item/text/writer.cs:60`), so the text's own rule for `!` names (`type/item/text/this.cs:163`) goes, and an unset one fails there as any variable does. `%!error.message%` with no error has to answer null too; `%!data%` before anything ran stays unset.

## Open

- **With Ingi:** `if %!app.home% is null` when nothing named `home` was added. A program can add its own names to the app (`AddedPropertyTests.TheApp_KeepsAProperty_ForEveryAsker`), so a typo and a name not added yet are the same thing. The backlog said a `set` of an unknown name is refused; that was wrong.
- **With the codeanalyzer:** whether `Settle` holds for every slot, and what it costs.
