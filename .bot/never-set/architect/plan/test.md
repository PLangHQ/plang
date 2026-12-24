# never-set: the tests

One row per behaviour of `start.md`. The test designer writes them before the code exists (Ingi, 2026-12-24: "Ok. go"), and adds what this list misses, marked as their own.

## How

- **Real tests, with their bodies.** Not `Assert.Fail("Not implemented")`: that is red whatever the code does. Each goes in the way a program does, a step (words in plang, the formal in C#), and looks at what comes out: the error, the value, what ran. So it compiles today, and names no member the coder will add.
- **Today** says what a row does before the code:
  - **red**: run it, see it fail, and see that it fails for the reason the row gives. A red row that turns out green is a finding: tell the architect.
  - **green**: it guards what works now and must stay so. A green row that turns out red is a finding too.
  - Most of this column is by reading. The run decides, and what the test designer saw stands in `.bot/never-set/test-designer/tests.md`.
- **"Didn't run"** is always seen, never assumed: a counter, a file that isn't there, a server that got no request. No real git, network or llm.
- **The coder can't change a test to make it pass.** One that looks wrong comes to the architect.
- A test lives at the path of what it tests: the plang ones in `test/plan/never-set/`, the C# ones beside the class's others. A row that an existing test covers is named, not written again.
- The `.pr` of a plang test is the builder's. Rows marked *teaching* wait until the builder has taught the wording.

Every "stops" below is `VariableNotFound`, naming the variable as written, unless the row says otherwise.

## A. A variable never set stops the step that names it

| # | Step | Expected | Today |
|---|---|---|---|
| A1 | a program started with the argument `%branch%` | stops, the program didn't start | red: starts with no arguments |
| A2 | an http request with the header `%auth%` | stops, no request was sent | red: sent without it |
| A3 | an llm query with the model `%m%` | stops, nothing was asked | red: the setting's model |
| A4 | an option holding a list, a dict in a list, a list in a list, each naming one deep inside | stops | red |
| A5 | an option that is a text: `"user-%id%"` | stops | red where the option is optional |
| A6 | a page rendered with the parameter `name=%nme%` | stops, nothing rendered | red: a blank page |
| A7 | a sub app started with the setting `%s%` | stops, the app didn't start | red: starts with none of its settings |
| A8 | `set %x% = 1 as %t%` | stops, `%x%` isn't set | red: set without the type |
| A9 | `write out %nme%`, and `write out "Hi %nme%"` | stops, nothing on the channel | check |
| A10 | two in one step, `%a%` and `%b%` | names the first as the action's options are declared | red |
| A11 | after `remove %x%`, and after `clear all variables`, a step that reads `%x%` in an `if` | stops | red |
| A12 | after a loop, `if %item% is null` | stops | red |
| A13 | `%items[i]%`, `%items%` set and `%i%` never: in `if … isempty`, and as a program's argument | stops, naming `%i%`; the program didn't start | check: the argument should be red (dropped) |
| A14 | `%nme.trim()%`, `%nme%` never set: in the same two | stops, naming `%nme%` | red |
| A15 | `%text.replace("a", %b%)%`, `%text%` set and `%b%` never: in the same two | stops, naming `%b%`, and the method isn't called | check |

Added after stage 1 (2026-12-24), for the options that take a variable's name:

| # | Step | Expected | Today |
|---|---|---|---|
| A16 | every list action that takes the list by its name, but `add` (`any`, `contains`, `count`, `first`, `flatten`, `get`, `indexof`, `join`, `last`, `remove`, `reverse`, `set`), on one never set | stops | check: `NotA` by reading |
| A17 | `first` and `remove` on `%user.items%`, `%user%` set with no `items` | as today: a field | green, and must stay so |
| A18 | `variable.get` of one never set | stops | check: succeeds with nothing, by reading |

Added after the stage 1 review, for a text that can't read a name (decision 17):

| # | Step | Expected | Today |
|---|---|---|---|
| A19 | `write out "Hi %name.first%"`, `%name%` = "Jon" | stops with `CantNavigateText`, nothing written | check: writes the error as JSON, by reading |
| A20 | the same with `on error set %k% = %!error.key%` | the recovery ran, `%k%` is `CantNavigateText` | check |
| A21 | `write out "Last: %!error%"` inside a recovery | writes the error in play, as today | green, and must stay so |

## B. Questions stop too

| # | Step | Expected | Today |
|---|---|---|---|
| B1 | `if %nme%` with each operator: none, `== null`, `!= null`, `== "x"`, `isempty`, `isnotempty`, `contains`, `startswith`, `endswith`, `in`, `is number`, and the negated ones | stops; neither the body nor the `else` ran | red |
| B2 | the same with `%nme%` on the right | stops | red |
| B3 | `if %nme% > 18` | stops | green |
| B4 | `else if %nme% is null`, and `compare` | stops | red |
| B5 | `assert`: is null, is not null, is true, is false, equals, not equals, contains, does not contain | stops with `VariableNotFound`, not as a failed assertion | red |
| B6 | an assertion that passes, whose message names `%nme%` | stops | red |
| B7 | the error's fix | names `set default` and asking whether it exists | red |
| B8 | `if` true, then `else if %nme% …` | the first body ran, nothing stops: a branch not reached is not asked | green |
| B9 | `if` false with a body that reads `%nme%` | nothing stops | green |
| B10 | `on error call X a=%nme%` on a step that succeeds | nothing stops | green |

## C. What is there goes through

| # | Step | Expected | Today |
|---|---|---|---|
| C1 | an option, an `if` and an `assert` on a variable set to null, `""`, `[]`, `{}`, `0`, `false` | none stops; each answers as it does now | green |
| C2 | `clear %cart%`, then `if %cart% is null` | true | green |
| C3 | `%user%` set with no `phone`: `if %user.phone% is null`, `is empty` | true | green (`EqualsNull_AMissingProperty_IsTrue`, `IsEmpty_AMissingProperty_IsEmpty`) |
| C3b | `%user%` set to null: `if %user.phone% is null` | true: `%user%` is there | green |
| C4 | the same: `if %user.phone% > 5`, `write out %user.phone%` | as today | green (`Ordering_…`, `WriteOut_AMissingProperty_…`) |
| C5 | `%Now%`, `%GUID%`, `%MyIdentity%` in an option | read as they are | green |
| C6 | a name written in another case than it was set | found | green |
| C7 | a step whose second action reads what its first wrote | found | green |
| C8 | a task (`in parallel`) that reads its caller's variable | found | green |
| C9 | an llm tool's call, with a parameter the model supplied | found | green |
| C10 | a value that was written into the list of a `foreach`, read as `%item%` and `%key%` inside | found | green |

## D. Naming without reading

| # | Step | Expected | Today |
|---|---|---|---|
| D1 | `set`, `write to`, `add`, `set %x.a% = 1`, each on one never set | written | green |
| D2 | `set default %cc% = null` on one never set, then `if %cc% is null` | true | check |
| D3 | `set default %cc% = null` on one that holds a value | keeps it | green |
| D4 | asking whether one never set exists | false | green |
| D5 | asking whether one that holds null exists | true | green |
| D6 | an event bound on a variable never set, then the variable set | the event ran | green |
| D7 | `on.event` on an item that isn't there | `EventUnreached`, as today | green (`AtBind_AnItemThatIsNotThere_IsUnreached`) |
| D8 | `if variable %x% exists`, `if %x% is set`, `if %x% is not set`, from the words | asks, never stops | red, *teaching* |

## E. Calls

| # | Step | Expected | Today |
|---|---|---|---|
| E1 | `call Foo cc=%cc%`, never set | stops in the caller, Foo didn't run | red |
| E2 | the same `in parallel` | stops at the call, not later in the task | red |
| E3 | `call %goal%`, never set | stops | check |
| E4 | `call Foo phone=%user.phone%`, no `phone`: in Foo, `if %phone% is null` | true, nothing stops | green, and must stay so |
| E5 | the same: Foo asks whether `%phone%` exists | false: the data had none | green, and must stay so |
| E6 | the same, when the caller has a `%phone%` of its own | Foo sees null, never the caller's | green (run) |
| E7 | out: no list can hold a missing field, so no loop's item is one | | |
| E8 | `call Foo phone=null`: in Foo, `if %phone% is null` | true, nothing stops | green, and must stay so |
| E9 | the same, when the caller has a `%phone%` of its own | Foo sees null, never the caller's | red: it sees the caller's |
| E10 | a tool's goal, through an llm query, the model leaving out an argument the tool declares with no value | `if %city% is null` is true, `set default %city% = "Oslo"` gives "Oslo", and the caller's own `%city%` is never read | check |
| E11 | `call Save phone=%user.phone%`, no `phone`: in Save, `set default %phone% = "none"` | "none" | green, and must stay so |
| E12 | `call Save phone=null`, and with `%p%` holding null, `phone=%p%`: in Save, `set default %phone% = "none"` | stays null: it was given | red for the written null, green for `%p%` |
| E13 | E4, then in Foo `write out %phone%` | as `write out %user.phone%`: `VariableNotFound` | green, and must stay so |

## F. Names of plang's own

| # | Step | Expected | Today |
|---|---|---|---|
| F1 | with none in play, `is null` on: `%!error%`, `%!error.message%`, `%!event%`, `%!event.name%`, `%!app.error.message%`, `%!app.error.current.message%` | true for each | green, and must stay so |
| F2 | each of them in a text: `"Last error: %!error%"`, `"Failed: %!error.message%"` | `Last error: `, `Failed: ` | red: prints the name |
| F3 | `set %y% = %!error%`, and `= %!error.callback%`, with none in play | `%y%` is there and holds null | red: refused |
| F3b | an option that takes nothing for "left out" names `%!error.message%` | goes through, as a null does | check |
| F3c | `%!test%` with no test running: `is null` (it was `%!version%`, which plang can't read, set or not) | true | green, and must stay so |
| F4 | `%!error%` inside a recovery | the error in play | green |
| F5 | `%!app.nosuch%` in an `if`, an `assert`, a text, an option | stops | red in the first two |
| F6 | `set %!app.home% = "x"`, then `%!app.home%` | `x` | green (`AddedPropertyTests`) |
| F7 | asking whether `%!app.nosuch%` exists | false | green |
| F8 | `%!data%` before anything ran | stops | check |
| F9 | `%!data.phone%`, the last answer having no `phone`: `is null` | true: a field, as in C3 | green |
| F10 | `%!app.goal["Nosuch"]%` | the node's own error, as today | green |

## G. Asking does nothing

| # | Step | Expected | Today |
|---|---|---|---|
| G1 | an option that names `%!goal%` | its goal ran once for the read, not twice | green (`Set_OfAShortcut_RunsItsGoalOnce`, `SystemGoalsLeftAlone`) |
| G2 | an option that calls a method, `%x.next()%` | called once | green (`ARequiredVariableThatCallsAMethod_RunsItOnce`) |
| G3 | a passing assertion whose message names a file that has since gone | passes: the file isn't opened | green |
| G4 | a fenced program whose write folder is `%given%`, holding null | `PermissionInvalid`, nothing written outside | green, exists |
| G5 | a build of a goal whose steps name variables set only at run | builds, nothing stops | green |

## H. Clauses

| # | Step | Expected | Today |
|---|---|---|---|
| H1 | `on error key=%k%`, never set, and the action fails | the action's own error is the answer, the handler didn't run, the missing variable is in that error's list | red: not in the list |
| H2 | the same with `status`, `message`, and `retry %n% times` | the same | red: not in the list |
| H3 | H1 when the action succeeds | nothing stops | green |
| H4 | `retry %n% times`, `%n%` set after the step was bound and before it failed | retries | green |
| H5 | `timeout after %t%`, never set | stops, the action didn't run | red |
| H6 | `cache` with a key naming one never set | stops, the action didn't run, nothing is kept in the cache | red |
| H7 | H5 and H6 with `on error set %k% = %!error.key%` | the recovery ran, `%k%` is `VariableNotFound` | red |

## J. A failed write changes nothing (stage 2)

| # | Step | Expected | Today |
|---|---|---|---|
| J1 | `set %x.apple.count% = 2`, `%x%` never set | the refusal it has today, and `%x%` doesn't exist | red: `%x%` is `{}` |
| J2 | `set %x.apple% = 2`, an event bound on `%x%`'s set | ran once, with `{apple: 2}` | red: ran for the empty dict too |
| J3 | an event before that set refuses it | `%x%` doesn't exist | check |
| J4 | two writes at once on one never set, `%x.a%` and `%x.b%` | both are there | green |
| J5 | `add "x" to %Now%`, and `set %Now.zz% = 1` | `VariableNotWritable` | red |
| J6 | the same with `on error ignore`, then `%Now%` read twice, a moment apart | two moments | red: it stands still |
| J7 | `set %Now% = "x"` | as today | green (`BirthTests`) |
| J8 | a write in a task on a name its caller holds | the caller's stays as it was | green |
| J9 | `set %!error.x% = 1`, `%!test.x%`, `%!event.x%` and `%!error.message%`, with none in play | `VariableNotWritable`, nothing kept | red: answers OK and keeps nothing |
| J9b | `set %!goal.x% = 1`, then read in the same goal | 1: a goal takes a program's own property (snapshot 66, 67) | green, and must stay so |
| J10 | `set %!foo.a.b% = 1`, `%!foo%` never set; and `set %!foo.a% = 1` | the first fails and `%!foo%` doesn't exist; the second is kept, as today | red: `%!foo%` is `{}` |
| J11 | `set %items[i]% = 1` and `add 1 to %items[i]%`, `%items%` set, `%i%` never | `VariableNotFound`, naming `%i%`; `%items%` unchanged | red: `IndexNotSet` |
| J12 | `write out %prices[user.plan]%`, `%user%` = `{"name": "a", "password": "FAKE-SECRET-123"}`; the same through a write, and with `%user%` a json text not read yet | `IndexNotSet`, naming `%user.plan%`, `%user%` and its type; nothing of what `%user%` holds is in the error | red: the error prints the password (security, 2026-12-24) |
| J13 | `set %x!format% = 1`, `%x%` never set | `VariableNotFound` with status 404, naming `%x%`, as everywhere else | red: status 400 (by reading) |

## K. An option its type refuses (stage 3)

Measured by the codeanalyzer (`codeanalyzer/probe.md`), so Today is run here, not read.

| # | Step | Expected | Today |
|---|---|---|---|
| K1 | `wait %t%`, `%t%` = "abc" | `DurationParseFailed`; the exception's own error is recorded on the action's frame before it, not in its list (decision 19) | red: a NullReferenceException |
| K8 | an option whose variable holds a failed result, on a handler that then ends in a C# fault, run three times | the failure the variable holds, as `write out %r%` answers; its own list is unchanged after the three | red: its list grows by one each run |
| K2 | `add` and `subtract` with the overflow, and with the precision, `%o%` = "abc" | `ChoiceInvalid` | red: the same |
| K3 | an action that fails with an error of its own while another option was refused | its own error, as it is | green |
| K4 | `timeout after %t%`, "abc" | `DurationParseFailed`, the action didn't run | red: a NullReferenceException |
| K5 | `cache for %t%`, "abc" | `DurationParseFailed`, the action didn't run, nothing is kept in the cache | red: it runs, then fails |
| K6 | K4 and K5 with `on error set %k% = %!error.key%` | the recovery ran, `%k%` is `DurationParseFailed` | red: `on error` doesn't run |

Don't pin an option its type refused on a handler that goes on without it (`foreach` in parallel "abc", `on error ignore="abc"`): that is wrong today and changes later.

## Tests that pin the old rule

The test designer changes these first, in the same way: one that means "was never set" asks whether the variable exists; one that only needed something empty sets it to null.

**C#, the rule** (`codeanalyzer/probe.md`): `AVariableThatIsntSet_IsNull` (4 rows; it becomes B5), `IsEmpty_AnUnsetVariable_IsEmpty` (B1), `Run_FreshAppPerTest_IsolationBoundaryIsFileLevel`, `AParameterNamingAnUnsetVariable_DoesNotFailTheCall` and `…_IsUnsetInTheCallee_…` (E1), `ANamedKey_ThatHoldsNothing_IsTheStepsError(missing)` (H6: the key becomes `VariableNotFound`).

**C#, the text's `!` rule:** `SecurityFixTests.Template_UnsetBangVar_StaysAsWritten`. A `!` name that doesn't exist stops the text with `VariableNotFound` (F5).

**C#, plang's own names:** each asserts "unset" where the answer becomes null: `Error_WithNoneInPlay_HasNoCurrent`, `Dot_WithNothingInside_IsNotFound`, `OutsideOne_IsUnset`, `Current_WithNothingInside_IsUnset`, `WithNoneInPlay_AUseIsRefused_AndATextKeepsItsName` (F2, F3), and `GoalsTypeNamesNoSettings_ItsListDoes`: what it guards, that a goal has no settings, is asked with a goal running.

**plang, plang's own names:** `app/callstack/ErrorVarIsNullOutsideHandler` and `module/callback/errorcallbackoutsidehandler` want `set %x% = %!error…%` refused; it sets null (F3). What they guard, that nothing of an error leaks out of its handler, stays: the value is null.

**plang, the rule**, the words here and the `.pr` by the builder: `math/OverflowPromoteWidens`, `data/operator/IsType`, `foreach/LoopItemEndsWithTheLoop`, `goal/call/ParameterEndsWithTheCall`, `condition/if/MissingIsEmpty`, `test/run/TestRunIsolatesMemoryStackBetweenTests`, `channel/set/CallbackWriteReachesTheCaller`, `channel/set/explicitactor`, `file/exists/IfExists`, `variable/scoping`, `kind-is-type/…/JsonIsItemsKind`, `variable/op/VariableOps`, and `app/actor/OneDoorToAnActor`. `TextForEachDoesNotIterateChars` and `loop/foreach/dictionary` keep their words: the builder built them wrong.
