# Build Checks — how a build answer is judged

The builder's LLM writes each step's actions in formal, one line per step, and `build.match` judges the answer **before it is kept**. A step takes its code into the `.pr` only when nothing refuses it and nothing is left to ask. A refusal empties the step and goes back to the writer, which answers that step again from the refusal's words, so every message names the step and says what to do.

The list of steps reads the answer and gathers the verdicts (`goal.step.list.Read`, `app/goal/step/list/this.cs`). Each step reads and judges its own line (`step.Read` and `step.Judge`, `app/goal/step/this.Judge.cs`), in this order:

1. **Read** — the line parses as formal.
2. **Body** — a body the line writes over the steps indented under it is a copy of them (dropped) or invented (refused).
3. **Validate** — the code judges itself.
4. **Cover** — the code holds what the step's words say.
5. **Unwritten** — numbers the words give without digits become questions.
6. **Build** — the handlers build their own code (only if Validate passed).
7. **Agree** — the code agrees with the decider's picks: refusals, questions, warnings.

After the step is judged, the list checks its variables against the settings store (**Scope**). Every problem a step shows is answered at once. A step written in formal is its own line, so it has no picks to agree with.

## Validate — the code judges itself

`step.Validate` (`app/goal/step/this.Validate.cs`) asks the action chain whether its code is sound on its own terms: a condition chain out of order, an `else` with no `if` (keyed `ElseWithoutIf`), an ordinary action after a branching condition (`BodyBesideCondition`), a clause that does nothing (`OnErrorDoesNothing`). The verdict keeps its cause's key, so `on error key "…"` sees what went wrong. Code that fails Validate is not built.

An assert of a value written in the step (`isTrue`, `isFalse`, `isNull`, `isNotNull` with no variable in it) is refused by its handler's `Build`, keyed `AssertUnvarying`: it answers the same in every run (`module/assert/Unvarying.cs`).

## SQL — a step fits the tables its Setup makes

A db action judges its SQL against the app's tables (`app/module/db/source/this.Build.cs`). The tables are what the `create`, `alter` and `drop` steps of `Setup` make, run in order on an empty database in memory; an `insert` there is checked and never run, and the app's own file is never opened. The first db step that asks makes it, so a build with no db step makes none.

- **Which Setup:** the nearest one up from the goal's folder (`Setup.goal`, or `setup/Setup.goal`; `build.Setup.Of`), as this build has it or as its `.pr` was saved. Setups are built before the other goals. A step of `Setup` is checked on the steps before it. With none, or one that isn't built, the answer is `SetupNotBuilt`, never that the SQL is wrong.
- **Refused:** what the run would refuse; a column or table that isn't there, with the ones that are named (`SqlInvalid`); a key in `Value` or `Field` the SQL has no `@name` for (`ValueUnread`, `FieldUnread`), and an `@name` with no value (`SqlValueMissing`); a list read as one value, `in (@ids)` (`SqlListUnread`); an `upsert` that updates nothing (`SqlRefused`) or finds its row by nothing unique (`NothingUnique`).
- **A `create data source`** is refused for what the run refuses whatever machine it is on, in the same words: a path in an app's stores (`PermissionDenied`), one that is no file (`DataSourcePathRefused`), a name too long for a folder (`DataSourceValueRefused`), a setup goal named with `..` (`GoalNameClimbs`). A path outside the app, which hangs on a permission, and one that differs from a file that is there in capitals alone, are the run's to say. When its step is changed, the data source is as the step says from the next start, and the databases it had stay where they are; when the step is taken out or has another name, the data source it made stays.
- **Warned:** a list or form with no column named (`ColumnNotSaid`), a text the step doesn't say (`TextNotSaid`), a column the step says and the SQL doesn't name (`ColumnNotUsed`), a database that can't say the columns (`ColumnsUnknown`), and a step of `Setup` changed or taken out since it was built (`SetupChanged`).
- **What it touches** is written in the `.pr` with the action's `Sql`: `"properties": {"table": {"users": {"read": ["name"]}}}`. The words are `read`, `insert`, `update` and `delete`; `["*"]` is every column, `[]` none. The database says it, never the llm. `create`, `alter` and `drop` say nothing there. A view that can't be read any more (its table was dropped) is no table of the build's, and stops only the step that reads it.
- **A saved step is judged when its goal's turn comes** (the first `%goal.IsCached%`), against the tables as they are by then. One that no longer fits, or that touches something else than its `.pr` says (`TouchChanged`), is built again.
- **The writer is shown the tables** when a db action is listed for a step of the goal (`build.table`, `properties.template`).

## Cover — the code holds the step's words

`step.Cover` checks the answer **as the LLM wrote it** (before any handler's `Build` rewrites it) against the step's text, both directions, so nothing the words say is dropped and nothing the answer adds is invented. It reads plang's own markers, never human language: a `%variable%`, a quoted literal (`"…"`, or `'…'` when it isn't inside a word), a bare number, a bare path. Each is checked through the **value's own door**, never by matching the formal's syntax.

| What the step holds | How Cover checks it |
|---|---|
| a `%variable%` | the answer names the same variable (ignoring case); one the answer names that the words don't is invented, a system `%!…%` excepted. A variable written inside another's path counts as named: `%!db.source["users/%user.id%"].table["items"].on.insert%` says the step's `%user.id%`, and `%!db.table[%name%].on.insert%` is refused when the step has no `%name%`. Not inside a path the step writes itself: `set %seen[%i%]% = %i%` answered with `Name=%seen[%i%]%, Value=true` dropped the `%i%`. How many times a step writes a variable isn't counted: one the answer has in an event's path and leaves out of the call isn't caught |
| a `%!…%` root | it names something plang has: a binding, a shortcut (`%!goal%`, `%!step%`, `%!error%`), an `%!app…%` member, or a module's (`%!llm.setting.cache%`); one that names nothing reads nothing at run |
| — | `%!data%` read by the first action of a block (a condition's body, a recovery, what a loop runs, a step indented under another) is refused unless the step names it: nothing in the block has answered yet (`action.list.Unanswered`) |
| a quoted literal | one of the answer's values **holds** it (`value.Holds(text)`): each value answers for itself, so a `separator` named `comma` holds `","`, and a `dict` holds a name and its value in one text: `{Authorization: "Bearer %key%"}` holds `"Authorization: Bearer %key%"`, `{TOKEN: %key%}` holds `"TOKEN=%key%"` (the entry's exact name, `:` or `=`, then what its value holds) |
| a bare path (`/photos`, `./x`) | the same: held by one of the answer's values |
| a number written as digits | it stands in the answer on its own, or a value holds it (`value.Holds(number)`): a `duration` written `1s` holds the step's `1000` from `1000 ms` |
| — | a `text` the answer writes that the step's words don't contain is invented; one with variables in it is judged by its pieces, each text before, between and after them (`"%note% world"` for `add " world" to %note%` is the step's own); a choice option, a number and a dict's keys are not texts; one in an `[Implied]` property (`on.error`'s `Key`, `Sql` in every `db` action) isn't refused as invented, though the step doesn't write the word: a step may give it in other words (`ignore if not found` → `Key="NotFound"`, `insert into users, name=%name%` → `Sql="insert into users(id, name) values (@id, @name)"`). The writer's word is taken, and nothing is asked of the decider |
| — | a data source's name the answer writes that the step's words don't contain is invented too: `Source` in any `db` action, `Name` in `create`, `set` and `delete data source`. A step on another database than it says would run with no word. It is judged whole and in any case (`users/%user.id%`), as it is no text with values in it, and as words of its own: a letter, a digit or `_` beside it, in any language, makes it a piece of another word (`in the database` doesn't say `data`), and so do `/` and `%` (`shop/main` doesn't say `shop`, `%data%` doesn't say `data`). One that is in the step as a word that means something else isn't caught (`orders`, the table and the data source; `data` in `data source shop`) |

A literal whose backslashes the answer **doubled** (`\\n` for the step's `\n`) is told so by name, so the retry writes the escape as the step does. Cover runs after the code dropped the defaults it didn't need to write, so a default left out never counts as missing.

## A calculation nothing uses

An action that changes nothing and only answers is a **calculation**: its handler is marked `[Calculation]`, and a `[Question]` is one already (`action.IsCalculation`): the math actions, the list actions that only read, `crypto.hash`, `file.exists`. One whose answer nothing uses does nothing, so the step is refused, keyed `AnswerUnused` (`app/goal/step/list/this.cs`, `Unused`). `divide %price% by 2` built as `math.divide` alone is one.

The answer is used when the next action that runs, in the step or first in the next one, reads `%!data%` or calls a goal (which may read it); when it is the goal's last, since the caller gets it; and when the action has an `on error` with a recovery, since its failure is what the step is after. When the next step has no code yet, both are asked again together.

The refusal tells the writer to keep the answer with a `variable.set` if the step changes a variable or says where the answer goes. That set writes a variable, and only the step's sentence tells whether the step changes it: `add %tax% to %total%` and `add %price% and %tax%` build the same code. So where the decider didn't list `variable.set` for the step, the set is asked about (`variable`, below); where it did, the set is trusted, as every listed action is.

## Agree — the code agrees with the decider

`step.Pick.Agree` (`app/goal/step/pick/list/this.cs`) is where the code meets what the decider said the step may do. An action scored on its own is **certain** at 0.9. One the decider picks through its module is certain when its own score is at least 0.9 **and** the module's share of the work the settled modules leave (`Part`) is too; a module is settled when a common action of it that is no clause scores 0.9 or more, in practice `variable.set`, so `set %x% = %x% + 1` is built `math.add(…)` then `variable.set(… Value=%!data%)`.

What it **refuses** outright:

- an action the decider is certain of on its own score that the code leaves out (a certain action may sit anywhere in the step, inside a recovery or a callback);
- an **option** the decider says the step gives that the chosen action leaves out, unless the value is the option's default;
- an option of a closed choice the decider says the step does **not** give, that the code writes anyway;
- an action the decider didn't list that **another action holds**: a callback's or an event's, or one in a body there;
- a step whose words write a variable (`%x% = …`) when no `variable.set` in the code writes it.

What it **asks** before refusing (below):

- an action the decider didn't list that the step's main work, a condition's body or a recovery runs (a body inside a recovery is the recovery's). A `goal.call` held by another action needn't be listed;
- an action left out that is certain only through its module, because the module's share is under 0.9: its score answers which of the module's actions, not whether the step asks for one.

The known code the writer is handed follows the same picks. On a step the decider sees an `if` in, a question's answer (`file.exists`) is what the `if` tests, so no set is handed it as its value.

What it **warns** of (built with, not refused): an action the decider was only possibly sure of, and one taken from its popular-action choice.

## Questions — what only the decider can say

Some answers can't be judged by code, because only the step's sentence tells, in whatever language it is written. Those are **questions** (`app/goal/step/question/`): each knows its step, its `module.action`, the step's text, the writer's line, the id it is asked under, what a no says, and whether the decider's share of a yes lets the code stand.

| Question | Asked when | The code stands when the yes is |
|---|---|---|
| `number` | the code writes a number the words don't write as digits (`retry once` → `RetryCount=1`) | 0.5 or more |
| `action`, in the main work, a condition's body or a recovery | the code runs an action the decider didn't list | 0.9 or more |
| `action`, left out | the code leaves out an action certain only through its module | under 0.5 (the question asks whether the step asks for it) |
| `variable` | a refusal asked for a set that keeps a calculation, the decider didn't list `variable.set`, and the answer writes one of the program's variables the step names | 0.5 or more: the person expects the variable to be different after the step |

An action's question asks about the action **where the code puts it**, not whether the step uses it: `on error in permission.check, request permission` names `permission.check` without asking for it to run there. The words of each question, and the state the decider is shown, are in `os/system/builder/llm/templates/confirm.template` and `confirm.state.template`.

**A question is an answer, not an error.** `build.match` answers the questions still open, an empty list when there are none, and their steps stay open. Questions come first: nothing is refused while one is open. `BuildGoal/Start.goal` puts them to the decider in one call (`Confirm`) and matches the same answer again with `Confirmed`. Then a yes lets the code stand as written, and a no, or no answer, refuses the step with the question's own words. A build with nothing to ask makes no decider call.

## A refusal reaches the writer

An error from `build.match` means one thing: refused. It holds every refused step's problems, the steps under `detail["steps"]`, and the key `StepsRefused`, or `ElseWithoutIf` when the programmer's own `else` is the fault. `Compile` sends `StepsRefused` to `FixSteps`, where the writer answers only the refused steps in the same conversation and the answer is matched again, questions included. Any other error, such as a decider that doesn't answer, ends the goal's build.

**After the retry, a step still refused is written broken.** Each read of the answer sets every step's `Error` (`Step.Error`): a refused step holds `StepBroken` whose `list` is what refuses it, a step left open by its questions holds `StepUnconfirmed` until the read with the answers clears or replaces it, and a step that took its code holds none. So a step with no code always says why, also when the decider is down during the retry. When the retry is refused too, `BuildGoal/Start.goal` catches the `StepsRefused` (`LeaveBroken`) and the goal is saved: the steps that built keep their code, the refused ones have no code and their `error`. So **the `.pr` is always the latest build** and it says which step is broken and why. The step writes `error` beside `warning` through the error's own `Write`, and the `.pr` reader reads it back through the error's own reader.

- **A goal with a broken step does not start.** `goal.Start` answers `GoalBroken` (400) before its call frame and before anything bound to its start. Its message names the goal's path and the broken steps' indexes, its `FixSuggestion` says "fix the words and build again", and each broken step's error rides whole as a cause. `plang --test` fails a test goal the same way. The error pages (`os/system/error/400.txt`, `500.txt`) print causes two levels deep, so the screen reads goal → step → reason.
- **Saving is not refused for it.** A step's `Error` is its verdict, so `build.goalsSave` writes the goal. A step with no code **and** no error is still refused: that is an unbuilt step, not a broken one.
- **The next build retries it.** A step with no code is not cached, so a broken step is read again even when its words did not change.
- **The build ends failed, naming each goal.** `LeaveBroken` collects each goal's `StepsRefused` error whole and `Build.goal` ends by throwing one `StepsBroken` error holding them as causes. The exit code is 1. Any other build failure ends the goal and keeps its old `.pr`.
- **A broken step with steps indented under it is not a second mistake.** `build.fold` leaves it as it is and keeps the steps under it, with their code.

A builder goal is matched to its earlier build **by step position** (`goal.Merge`, `PriorText`), and a cached step whose saved code no longer validates against today's catalog is reopened and rebuilt (`goal.IsCached`). So when you edit a builder goal that the builder rebuilds from itself (`Build.goal`, `BuildGoal/Start.goal`), never insert a step among the others (every one after it builds again), and write a changed step in formal so its rebuild does not depend on the model.

## A query with no destination writes back

A query answers a new value and changes nothing, so a step that names no destination gets a `variable.set` added right after the query, once the step is judged (`action.list.Route`, `app/goal/step/action/list/this.Route.cs`). `sort %people% by age` is `%people%` sorted.

- It is added wherever in the step the query runs: the step's own actions, a condition's body, a recovery.
- It is added only when the input is one variable, whole, that can be written: `%people%`, `%!app.basket%`. A literal (`sort [3, 1, 2]`), a text with several variables, `%!data%` or `%people.first()%` is left alone: the answer is in `%!data%`, where the next step can read it.
- It is not added when the next action that runs reads `%!data%` (clauses skipped), since that action takes the answer. A later action can't: each action that succeeds replaces `%!data%`.
- In a `foreach` step, the write-back onto the query's own input runs with each item. A `write to %r%` on the loop keeps the loop's answer.
- The write-back is an action of its own and does not see a failure. A query that fails under `on error ignore` is followed by the set all the same, so the variable loses what it held.

## A call to a goal that isn't there

After a build, `build.unreached` warns about each call, in the app's own goals, to a goal that isn't found (`GoalNotFound`, or `GoalNameClimbs` for a name with `..`), naming the goal, its file, the step and the name. It is never a refusal, since a goal may be made while the app runs. A goal that is there but not built yet is no miss, and what a variable will hold isn't looked for. A call by a variable is checked by its `allow` list: each listed name is looked for as a written one is, and a call that has no list it can be held to is warned about under the key it will stop with at run (`AllowMissing`, `AllowNotWritten`, `ParentGoalNotWritten`; `action.Unlisted`, `goal/step/action/this.Callee.cs`). It is a warning and no refusal: `Allow=%answer.names%` is the honest code for what such a step says, and a writer asked again would drop the list or make one up. While a file holds such a call, `GoalUnreached` is silent about it, since what the call may run isn't known.

## The decider's stage 2 is told the variables' types

The decider works in two stages; stage 2 resolves what stage 1 left open: which action of a module, whether the step uses it at all, a branch's yes/no, a popular action's share, and which option a choice takes. It asks the action of at most two modules, the first two by stage 1's share that no common action has settled: the step's main module whatever its share, another only with 0.1 or more of its own and 0.2 or more of what the settled ones leave. A certain clause (`on.cache`, `on.timeout`, `on.error`) settles no module, so `on.event` is still asked about in a step that binds one. Stage 2 is given the step's variables **with the types the build knows** (`app/goal/step/this.Scope.cs`, `Scope.Typed`), so it chooses knowing `%count%` is a `number` and `%name%` a `text`. Scope also checks those variables against the settings store and refuses one whose stored type is wrong, one message per mistyped property.

## The teaching-edit rule

The decider and the learner pages are both pinned to the catalog, so **editing teaching changes what they pin, for types as well as modules.** The decider's prompt C lists every type with its description, so a type's `type.description.md` moves the decider pin exactly as an action's notes do. A commit that touches `os/system/modules/**/*.md` **or `os/system/type/**/*.md`** re-runs every decider fixture (`PickListTests`, `ConfirmTemplateTests`, `LineTwinTests`, `PickOptionTests`) and the page goldens (`ModulePageTests` for a module, `TypePageTests` for a type), and re-pins each one it moved through that fixture's own `AcceptTheFixture` / `AcceptTheGolden`, diffing word by word. The pinned fixtures are not rebuilt by `dev.sh test`'s class filter; run the Explicit `AcceptTheFixture` directly against the test binary, e.g. `PLang.Tests/Wire/bin/Debug/net10.0/PLang.Tests.Wire --treenode-filter "/*/*/PickListTests/AcceptTheFixture"`.

Treat a re-pin as a review, not a rubber stamp: a re-pin made while the model is under load can capture a worse answer than the one it replaces. Read the diff before committing a moved pin.
