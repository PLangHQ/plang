# Options that act as left out when they can't be read

Read at `e720f3533` (cleanup-errors). Reading only — nothing run, nothing changed. Every row is a static read of the
handler; "a step that hits it" is the step I would write, not one I ran.

## What the shape is, exactly

- A handler's slot is never C# null: the generator gives each an absent one `Uninitialized(...)`
  (`PLang.Generators/Emission/Property/Data/this.cs:135,178`, `[NotNull]` at :31). So `X == null ? null : await X.Value()` has a
  **dead null test** and always calls `Value()`.
- What `Value()` answers for a slot that was given but can't be read: the typed `Data<T>.Value()` answers **C# null**
  (`data/this.cs:591`, `if (!Success) return null`); the plain `Data.Value()` answers the **null item** (`:373`, `Empty`).
  Both are what an absent slot answers. The failure stays on `X.Success` / `X.Error` and nobody looks.
- What reaches the handler as a failure: only a plain-`Data` slot that failed to copy, returned at Resolve (:155,183), and a typed
  slot whose *build-time* check refused it. **Correction:** an earlier version of this text said a *set* variable of the wrong type is refused before the run by
  `EmitCheck`. It is not: `IClass.Check` has one caller, `goal/step/action/this.Scope.cs:18`, the build; the run goes `Resolve` → `Stale` (`Parse`, the
  `Stale` verdict only) → `Start` (`goal/step/action/this.cs:349-361`). So at run **a set variable of the wrong type** (`timeout after %t%`, `%t%` = "abc"; a
  number, duration, path, list or choice slot given text it can't make) reads as null, like the **unset `%var%`** and any **unreadable value** (a
  template that names an unset variable, a file that can't be read, a bad scheme). The rows are worse for it: every row on a number, duration, bool, choice,
  path, list, dict or action slot (about 60 of the 73) has this third trigger; only the text slots (Model, Message, Key, Name, Template, FixSuggestion, Format) don't.
- Other spellings found: `X?.Value()`, `X is { IsInitialized: true } ? await X.Value() : null`, `!await X.ToBooleanAsync() ? null : …`
  (a failed read is falsy, `data/this.cs:677`), `X.Peek()` of a slot not yet read, and `(await X.Value())!` (a failed read is
  then a NullReferenceException — loud, but the wrong message).

## The table

How bad: **W** a wrong answer with no error · **S** a less safe run (a limit, check, timeout or sandbox option falls away) ·
**M** only a worse message (the step still fails, or a callback is lost, or the answer is the one the step asked for with a poorer path).

| # | file:line | module.action, option | a step that hits it | what happens today | bad | what it should do |
|---|---|---|---|---|---|---|
| 1 | on/error.cs:167 | on.error, RetryCount | `on error retry %n% times, ignore` with `%n%` unset | `retries` null → `Retry` returns null: no retry; the error is ignored (or stands) | M | the clause fails with the read's error |
| 2 | on/error.cs:172 | on.error, RetryOver | `retry 5 times over %span%`, `%span%` unset | `over` null → pause zero: the five tries go back to back (the back-off falls away) | S | fail with the read's error |
| 3 | on/error.cs:70 | on.error, Order | `order %o%` unset | `RetryFirst`, whatever the step said | M | fail |
| 4 | assert/code/Default.cs:15,20 | assert.equals, Expected / Actual | `assert %file% equals "x"` where the file can't be read | `Value()` answers the null item for it; `Compare` of null to null is Equal when both fail (the same unreadable variable twice), and the failure line shows the nulls | W | an unreadable operand fails the assertion with its own error |
| 5 | assert/code/Default.cs:26,30 | assert.notEquals, Expected / Actual | `assert %file% not equals "x"`, file unreadable | null ≠ "x": **passes** | W | fail with the read's error |
| 6 | assert/code/Default.cs:55,58 | assert.isFalse, Value | `assert %config.flag% is false`, the template for it can't render | `ToBooleanAsync` of a failed read is false: **passes** | W | fail |
| 7 | assert/code/Default.cs:46,49 | assert.isTrue, Value | the same, `is true` | fails, reporting "Expected truthy value" instead of the read's error | M | report the read's error |
| 8 | assert/code/Default.cs:67,91 | assert.isNull, Value | `assert %page% is null`, `%page%` is a file that can't be read | `ResolveOrNull` keeps only `VariableNotFound` (by design: unset = null); any other read failure is the null item: **passes** | W | an unset var is null; a read that failed is the assertion's failure |
| 9 | assert/code/Default.cs:77 | assert.isNotNull, Value | the same, `is not null` | fails "Expected non-null value", not the read's error | M | the read's error |
| 10 | assert/code/Default.cs:120,127 | assert.notContains, Value / Container | `assert %list% does not contain "x"`, list unreadable | `vItem == null \|\| cItem == null` → "passes vacuously" (the comment is about a null, not a failure) | W | fail |
| 11 | assert/code/Default.cs:99,109 | assert.contains, Value / Container | the same, `contains` | fails with "Container does not contain value" | M | the read's error |
| 12 | assert/code/Default.cs:50,59,72,82,115,134,145,156 | assert.*, Message | `message %m%` unset | the default message | M | fail with the read's error (a message is the one option a failing assertion could still show without) |
| 13 | assert/code/Default.cs:139,150,161 | assert.greaterThan / lessThan, A / B | one side unreadable | `Compare` answers NotEqual → fails, naming the nulls | M | the read's error |
| 14 | data/Operator.cs:130 (`Contains`) | condition `contains` (and `does not contain`), Left / Right | `if %file% contains "x"` file unreadable | `Val` answers the null item: false; the negated form (`Not` of an answer) is **true** | W | `Failed(operand)` as `Ordered`/`Equal`/`IsType` already do (:72,:208) |
| 15 | data/Operator.cs:139 (`In`) | condition `in` | `if "x" in %list%` list unreadable | as 14 | W | same |
| 16 | data/Operator.cs:133 (`StartsWith`) | condition `starts with` | `if %path% starts with "/a"` unreadable | false; `does not start with` is true | W | same |
| 17 | data/Operator.cs:136 (`EndsWith`) | condition `ends with` | as 16 | as 16 | W | same |
| 18 | llm/code/OpenAi.cs:60 | llm.query, Model | `model %m%`, `%m%` unset | the setting's model: a different model (and price) than the step said | W | fail |
| 19 | llm/code/OpenAi.cs:143 | llm.query, Temperature | `temperature %t%` unset | none sent; the model's own (a more random answer than asked) | W | fail |
| 20 | llm/code/OpenAi.cs:145 | llm.query, TopP | as 19 | as 19 | W | fail |
| 21 | llm/code/OpenAi.cs:204,212; llm/query.cs:83 | llm.query, OnStream | `on stream %goal%` can't be read | no stream: the whole answer waits, the callback never fires | M | fail |
| 22 | llm/code/OpenAi.cs:389 | llm.query, OnValidateResponse | `validate with %goal%` can't be read | **no validation**: the answer it should have refused is returned as good | S | fail |
| 23 | llm/code/OpenAi.cs:503,540 | llm.query, OnToolCall | as 21 | tool calls not reported | M | fail |
| 24 | llm/code/OpenAi.cs:85 | llm.query, Schema | `schema %s%` unset | no schema: free text where the step asked for json; a later `%answer.field%` is unset | W | fail |
| 25 | llm/code/OpenAi.cs:98 | llm.query, Format | `format %f%` unset | none | W | fail |
| 26 | llm/code/OpenAi.cs:947 | llm.query, Tool | `tool %t%` unset | the model gets no tools and answers without calling them | W | fail |
| 27 | llm/code/OpenAi.cs:149 | llm.query, Cache | `cache %c%` unset | not cached (a paid call each time) | M | fail |
| 28 | http/code/Default.cs:59 (and :142, :225) | http.*, Header | `header %auth%` unset | the request goes out **without** its headers (an Authorization / key): a 401, or an anonymous answer that differs | W | fail |
| 29 | http/code/Default.cs:57 (and :140, :223) | http.*, DefaultHeaders | as 28 | as 28 | W | fail |
| 30 | http/code/Default.cs:102,111 | http.request, OnStream | as 21 | the response is read whole; the callback is lost | M | fail |
| 31 | http/code/Default.cs:115 | http.request, StreamAs | as 21 | the default stream form | M | fail |
| 32 | http/code/Default.cs:159,235 | http.download / upload, OnProgress | as 21 | no progress reports | M | fail |
| 33 | http/code/Default.cs:765 | http.request, As | `as %kind%` unset | no content form: a file path is sent as text, or the body in the wrong shape | W | fail |
| 34 | http/code/Default.cs:50,98,113,119,158 | http.*, Redirect / Method / MaxSSEBufferSize / MaxResponseSize / MaxDownloadSize | `max response size %n%` unset | `(await X.Value())!` on a failed read: a NullReferenceException, `ServiceError` naming a C# type, not the option | M | fail with the read's error |
| 35 | terminal/type/program/this.cs:112 | terminal.start / open, Parameter | `run git push %branch%`, `%branch%` unset | the program starts **with no arguments** (`git push`); the step is a success | W | fail before the program starts |
| 36 | terminal/type/program/this.cs:69 | terminal.start / open, Clean | `clean %c%` unset | `cleanStart` false: the program gets **plang's whole environment** (the keys it holds) and the actor's environment setting | S | fail |
| 37 | terminal/type/program/this.cs:135 | terminal.start / open, Environment | `environment %env%` unset | the program starts without it (a missing token, a changed `PATH`) | W | fail |
| 38 | terminal/type/program/this.cs:104 | terminal.start / open, WorkingDirectory | `in folder %dir%` unset | starts in the app root, and the read check on the named folder (:105) is skipped | W | fail |
| 39 | terminal/type/program/this.Run.cs:79 | terminal.start, Input | `input %text%` can't be read | the program reads an empty stdin | W | fail |
| 40 | terminal/type/program/this.Run.cs:89,90,144,145 | terminal.start / open, OnOutput / OnError | as 21 | the lines are not handed on | M | fail |
| 41 | terminal/type/program/this.Run.cs:154 | terminal.open, OutputTo | `output to %screen%` unset | output goes to the line callbacks, not the screen | W | fail |
| 42 | terminal/type/program/this.cs:89 | terminal.start / open, Keep | `keep %names%` unset | keeps nothing (the safe direction) | M | fail |
| 43 | screen/code/Default.cs:20,21; Wayland.cs:22,23 | screen.open, OnInput / OnClose | as 21 | the window's input and close go nowhere | M | fail |
| 44 | browser/code/Chromium.cs:20 | browser.start, Screen | `on screen %s%` unset | a **headless** browser starts instead of one on the screen | W | fail |
| 45 | browser/code/Chromium.cs:22,26 | browser.start, OnMessage / OnFrame | as 21 | the messages / frames go nowhere | M | fail |
| 46 | window/type/window/this.cs:66 | window.*, Browser | `window %id% in %browser%`, `%browser%` unset | the id is looked up with no screen: "No such window" | M | the browser's read error |
| 47 | window/call.cs:32 | window.call, Name | `call %fn%` unset | calls `""` in the page | M | fail |
| 48 | ui/code/Fluid.cs:205 | ui.render, Parameter | `render page with %data%`, unset | the page renders with every value blank, a success | W | fail |
| 49 | ui/code/Fluid.cs:160 | ui.render, IsFile | `is file %f%` unset | the path is rendered as the template text | W | fail |
| 50 | ui/code/Fluid.cs:154 | ui.render, Template | `template %t%` unset | "requires a template" (misleading) | M | the read's error |
| 51 | on/cancel.cs:16 | on.cancel, Value | `cancel with %v%` unset | cancelled, and its result is an empty success instead of the value | W | fail |
| 52 | on/cache.cs:43 | on.cache, Key | `cache key "user-%id%"`, `%id%` unset | the step's own key (its goal and index): **every user shares one entry** | W | fail |
| 53 | on/cache.cs:68 | on.cache, Sliding | `sliding %s%` unset | fixed expiry | M | fail |
| 54 | on/cache.cs:67 | on.cache, Duration | `for %d%` unset | `(TimeSpan)null!` — an exception at End, after the work ran | M | fail at Begin |
| 55 | error/throw.cs:43,76 | error.throw, Data | `throw "x", data %d%` unset | the error carries a list holding the failed row | M | fail |
| 56 | error/throw.cs:70 | error.throw, Message | `throw %m%` unset | the error's message is `""` | M | fail with the read's error |
| 57 | error/throw.cs:46 | error.throw, FixSuggestion | as 56 | no fix | M | fail |
| 58 | error/throw.cs:85 | error.throw, Cause | `cause %errors%` unset | the cause chain is dropped | M | fail |
| 59 | error/throw.cs:68,69 | error.throw, Key / Status | `status %s%` unset | `(await X.Value())!` null → NullReferenceException is thrown instead of the error asked for | M | fail |
| 60 | build/code/Default.cs:23 | build.goals, Path | `build goals in %dir%`, unset | `"."`: **builds the whole app** | W | fail |
| 61 | build/code/Default.cs:52 | build.goals, the `files` setting's rows | a row can't be read | the row is skipped; with all skipped, no filter: builds every goal | W | fail |
| 62 | build/code/Default.cs:216 | build.match, Confirmed | `confirmed %c%` unset | none given (the builder's own goals call it) | M | fail |
| 63 | start.cs:41 | start, Goal | `start app "x" goal %g%` unset | the app's default goal runs, not the one named | W | fail |
| 64 | start.cs:65 | start, Setting | `start app "x" with setting %s%` unset | the sub app starts with **none of the settings** the step gave (a permission, a limit, a debug flag) | S | fail |
| 65 | start.cs:76 | start, Variable | `with variable %v%` unset | no variables handed in | W | fail |
| 66 | timer/start.cs:17 | timer.start, Name | `start timer %n%` unset | the timer named `default` — it collides with every other unnamed one | W | fail |
| 67 | timer/end.cs:17 | timer.end, Name | `end timer %n%` | `Peek() as text`: a `%n%` is a variable, not text → null → the `default` timer ended (a Peek, never read) | W | read it; fail |
| 68 | loop/foreach.cs:41 | loop.foreach, Key | `foreach %list%, key %k%`, `%k%` unset | no key variable: the body's `%k%` is unset | W | fail |
| 69 | loop/foreach.cs:51 | loop.foreach, Parallel | `in parallel %p%` unset | one after another | M | fail |
| 70 | goal/call.cs:66 | goal.call, Parallel | as 69 | runs to its end instead of as a task | M | fail |
| 71 | goal/call.cs:101 | goal.call, Parameter | `call G %params%` where the value can't be read | binds nothing: the goal runs with its own defaults | W | a read that *failed* fails the call (an *unset* reference to nothing is documented as "binds nothing", :100) |
| 72 | variable/set.cs:156 | variable.set, Type | `set %x% = 1 as %t%`, `%t%` unset | set untyped: the type check the step asked for falls away | S | fail |
| 73 | channel/type/goal/this.cs:29–43 | channel.set (goal channel), Encryption / Signing / Timeout / Buffer / Direction | a setting that isn't the type its slot makes | read by `Peek()` and `as T`: one of another type is **dropped to the default** — an encrypted or signed channel that isn't. **Not run: I did not trace what `Given()` hands this `Create`, so treat as unconfirmed** | S | refuse a setting that isn't the type it names |

### Counts

| how bad | rows |
|---|---|
| W — a wrong answer with no error | **36** (4, 5, 6, 8, 10, 14–20, 24–26, 28, 29, 33, 35, 37–39, 41, 44, 48, 49, 51, 52, 60, 61, 63, 65–68, 71) |
| S — a less safe run | **5** (2, 22, 36, 64, 72); 73 is a sixth if confirmed |
| M — only a worse message | **31** |
| total | 36 + 5 + 31 = 72, plus row 73 (S, unconfirmed) = 73 rows. One row per option; a row may name the same option on two or three actions. |

### The five worst

1. **#36 terminal.start / open, Clean.** A `clean` start that can't read its flag starts the program with plang's whole environment: the sandbox falls away and no error says so.
2. **#64 start, Setting.** A sub app started "with these settings" starts with none: a permission, a limit or the debug flag the step gave is gone.
3. **#52 on.cache, Key.** A key that can't be built falls to the step's shared key: users of one step share one cached answer.
4. **#14–17 the condition operators `contains`, `in`, `starts with`, `ends with`.** A side that can't be read answers false, and the negated forms answer **true**: an `if` takes the wrong branch, in every program that has one. (`Ordered`, `Equal`, `IsType` and `Truth` already return the failed operand; these four don't.)
5. **#35 terminal.start / open, Parameter.** A program that should have been given arguments is started with none and the step succeeds.

Next in line: #22 (the validator that isn't run), #28/#29 (a request without its auth header), #4–#6 (assertions that pass on an unreadable value: the tests go green).

## Left out, and why

- **`on.error` Status / Key / Message**: ruled already (the coder is on it).
- **`on.error` Ignore** (:42,:117): a flag that can't be read is false, so the error stands — the safe direction. **Recovery** (:38,:71): the clause's body, built at build time from actions, not a `%var%`; a read can't fail at run in any way a step writes.
- **Already right:** the five 188 sites (`permission.give` :36, `signing.verify` Contracts :28, `file.read` Template / Signature :54,:36, `http` `IAddressed` BaseUrl :19, `task.wait` :20), `channel.set` (`Given()` first, :36), `archive.pack / unpack` (`IsInitialized && !Success` returned by hand, `archive/code/Default.cs:26,32,78,82,84`), `http.download` Hash and Path (:165,:175), `llm.query` Messages (:66), `variable.set` Value (`Given()`, :148).
- **Not options:** `screen/window` Kept's `where` (:61), the display's font file (`display/this.cs:56`, an app file), the `debug?.Write` calls. No step to fail; a debug line is right.
- **`assert` Message by `Peek()`** (`?.Peek()?.ToString()`): a message that is a `%var%` shows the variable's name, not an unread value; no failure is lost (a diagnostic).
- **`Pipe`, `Binary`, `Width`, `Height`, `Quality`, `Url`, `Path` of `start`, `app` of terminal** (`(await X.Value())!`): the same NullReferenceException as #34, listed once there.
- **`module.add` Namespace** (`module/add.cs:12`): not read to the end, so not rated.

## One rule, and where it stands

### Does one rule fit them all

Almost. The rule: **an option the step gave that the run could not read is the step's failure, answered whole.** It
breaks in four places, and each is a different one:

1. **A question's operand** (assert, `if`): an unset `%var%` is *null by design* (`data/this.cs:681–687`, `Held`: "a reference to nothing answers
   the null item, with no error"); `assert %x% is null` before `%x%` is set is the use. So the rule can't be "unset fails" for those; it is
   "a read that **failed** (`Success` false) fails". Rows 4–11, 14–17 want that line, and it is not the same line as for a use-option.
2. **A flag whose false is the safe side** (`ignore`, `keep`): a failed read answering false is not wrong, only silent. The rule applies, but
   it doesn't decide a case here; it is fine to fail.
3. **A content that must stay unread** (`http` Body: "presence by `Peek`, never read until written", `default.cs:67–71`; a `ui` template file; `llm` Messages).
   `Given()` reads (it calls `Value()`, `data/this.cs:845`), so for these the rule is on the *reference*: `Follow(context)` and its `Success`, not the content.
4. **No step to fail** (a background loop, a callback after the step has gone): rows I left out. The failure goes to the debug channel.

`[Default]` doesn't break it: the generator fires the default only for a *present null* (`Peek() is null`, `Emission/.../Data/this.cs:186`), never for a failure.

### Where it stands once

**Not in the generator.** The tempting place is `Resolve` (it already does `if (!Local.Success) return error` for each slot, :155,:183): open every row-given optional slot there. That would fix all
73 with no handler edit, but a slot there is *not yet read* by design ("a `%var%` inside it is read at `Value()`, not before"), and reading them all at birth is
eager placement (smell 11) and reads a file or a body the handler might never use. It also breaks case 3.

**The member that answers it is already on `data`: `Given()`** (`data/this.cs:431` base, `:842` typed): *null when absent, else itself; its `Success` says whether it resolved*.
Its own comment says why: "a given carrier that didn't (an unset `%size%`) is its own answer, never 'not given' (which would quietly take a default)". Two call sites use it; the 73 don't.
So the rule at a site is two lines, no new member:

```csharp
if (await Clean.Given() is { Success: false } unread) return unread;   // a read that failed is the answer
var clean = await Clean.ToBooleanAsync();                              // absent or read: now it means what it says
```

**A new member on `data<T>` is, by my count, not worth the locked surface.** The one I tried — 188's shape as a member,
`Task<Data> Given(Func<T?, Task<Data>> then)` ("absent → `then(null)`; failed → itself; else `then(value)`") — removes the nested `X is { IsInitialized: true } ? X.Use(f) : f(null)` at **6 sites**
(`give.cs:36`, `signing/verify.cs:28`, `file/read.cs:54,:37`, `http/IAddressed.cs:19`, `task/wait.cs:20`) and fits only a handler whose option is the last thing it does. 67 of the 73 rows keep the option
in a local used across a body (terminal's six, http's, llm's), where a continuation makes the nesting worse (give.cs:36 is already three deep). It would also be a second member answering one question
beside `Given()` and `Use()` (smell 12). **Proposal: no new member.**

**What would put the rule in one place is a gate, not a member**, as PLNG001 and PLNG002 are: a Roslyn analyzer (PLNG00n, error) that refuses `await X.Value()` /
`X.ToBooleanAsync()` on a **partial `Data` property of an action** unless the same method has read it through `X.Given()`, `X.Use(...)`, or `X.Success`.
It is what makes the 73 unrepresentable the way PLNG002 did for `System.IO`; it adds nothing to a locked surface; and it catches the next one at the build.
The generator already knows each action's properties (`ActionClassInfo`), so the analyzer's list of slots is free. The cost: its false positives for case 1 and 3 need an
explicit marker at the site (a question's operand reads through `Held()` / `ToBooleanAsync`, a content through `Follow`) — and that marker is the useful part: it makes each
site say which of the three it is.

**Order of work, if you want it:** the five worst (36, 64, 52, 14–17, 35), then the two that make a test green on an unreadable value (4–6), then the rest by module. Each fix wants a C# test that gives the option an unset
variable and expects the step to fail with `VariableNotFound` (or the read's own error): one test per option is the deletion test for the guard.
