# never-set: "an option is settled before its action runs" (cb76d42a3)

## Answer: the shape is wrong. Don't replace the slot with its settled Data.

Several handlers read facts of the option **as written** (`Peek().Variable`, the slot's name, the binding's
properties). Settle returns a rendered copy, so those facts are gone. Two of them are permission checks.

| What broke, with settle on | Why | Where |
|---|---|---|
| **A fenced program runs free and writes outside its folders** (`Write=["%given%"]`, `%given%` null). Today: `PermissionInvalid`, nothing written. Observed: `ok=True wroteOutside=True` | `Named()` asks the slot as written; settled, it holds null, so the step "names no folders" | `terminal/code/Sandbox.cs:73` |
| **A caller's `%program%` starts unasked from an os goal** | `Written()` counts the slot's variables; settled, there are none | `terminal/type/program/this.cs:65` |
| **llm messages are sent unrendered** (`Say hello to %name%`), and an unset one is sent too (1 call, expected 0) | the typed render of `list<message>` leaves rows unrendered and drops the `HasVariable` source `Messages()` looks for | `llm/query.cs:66` |
| `{continue: %answer%}` fails: `%% isn't one` | the copy loses the name and `Properties["Messages"]` | `llm/code/OpenAi.cs:112` |
| `call %target%`, goal chosen by name: `GoalNotFound` | a selected slot is made from text, without the caller's place | `Data<Goal>` |
| `%identity% holds nothing` becomes `'List' has no value` | the required-slot guard sees no variable any more | generated `__Live` |
| Snapshot `"anything"`: `ServiceError` instead of `SnapshotUnsigned`; `NoSnapshot` becomes `TypeConversionFailed` | `Declare` runs before the action's own refusal; a throw that isn't `DeclinedException` escapes | `data/this.cs:818` |
| `assert … "through %y% leaves %x%"` fails on a passing assert | every message renders now, and a text naming two dicts throws (a fault today, below) | |

Excluding selected slots and settling after the guard fixes the goal and `%identity%` rows only. 23 C# and 2
plang tests stay red.

## What I'd do instead: ask each name, leave the slot alone

At the same run-only spot (`__Live`, after the required-slot guard), for each typed slot the step gave:

```csharp
if (action["x"] != null && X.HasVariable)
    foreach (var v in X.Peek().Variable)
        if (v.Code.IsLookup && await v.Start(context) is { IsInitialized: false } miss)
            return miss.Error ?? /* VariableNotFound, naming v.Text */;
```

It's the read the guard already does (`Emission/Action/this.cs:416-429`). No render, no copy, no conversion, one
path, no flag, no new member for steps. Run as a probe, **three reds** besides the known `ATeachingFile…`:

| Red | Expected | Got |
|---|---|---|
| `callstack/HandledFlagSetWhenRecoverySucceeds` | `assert %!error% is null` passes | `%!error%` not set: your decision 1, fixed by answering null |
| `AtBind_AnItemThatIsNotThere_IsUnreached` | `EventUnreached` | `VariableNotFound`: a ruling, which answer wins |
| `APathTemplateNamingAnUnsetVariable_FailsNotSet` | `%missing% is not set` | my probe's message doubled the `%`: wording only |

Limits: a variable that calls a method (`%x.next()%`) is skipped, so a never-set root under one doesn't stop.
It covers steps only. **Clauses don't pass through `__Live`** (below).

## Your questions

**1. Slot kinds.** Broken: `list<message>`, a record holding a reference (`conversation`), `list<path>` and any
slot a permission check reads as written, `Goal`, `snapshot`. Unchanged: number, a file or url variable (same
answer, read at use), a signature (the variable's own survives `Copy`, checked), a list and a dict (question 3),
`goal.call`'s parameters (excluded). Not found, by reading only: an action that depends on re-reading a slot
while it runs. Not probed: screen, window, browser, binary, size, sensitive values.

**2. "abc".** Refused, with the type's own key, for number (`NumberConversionFailed`, as today), duration
(`DurationParseFailed`) and choice (`ChoiceInvalid`). The same from an unread file. Not let through as null.

**3. Built lists from `.pr`.** Yes, with `template: plang`: `["push","%branch%"]`, a dict inside a list and a list
inside a list each answer `VariableNotFound`. Today each runs with nothing. Unstamped stays literal both ways.

**4. Parallel, task, llm tool.** A tool's `goal.call` rows report `HasVariable=false`, so settle does nothing
(probed on made actions, not on a built `.pr`). A call's parameters are excluded, parallel or not. A task slot
had no red in either suite; I didn't probe it alone.

**5. Where.** Not `Resolve`. The run-only door is the generated `__Live`, called by `ICodeGenerated.Start`: no
flag, the build's `Bind` never reaches it. Clauses bind at the fire (`event/clause/this.cs:54`) and hand the
handler on without `Start`, so they need either a member on `ICodeGenerated` (**locked surface: the golden
goes red, Ingi's yes**) or the same names asked from `_clause.Property` in `clause.Start`. Nothing reads a
clause's options before the fire, by reading.

With settle at the fire, a filter naming an unset variable (`on error key=%k%`) answers `VariableNotFound`
**in place of the program's error**, which is lost (5 rows of `Handle_AFilterThatReadsToNoValue…`, and
`ANamedKey_ThatHoldsNothing`: `CacheKeyEmpty` becomes `VariableNotFound`). Rule that before writing the plan.

**6. Cost of settle.** None visible. `list.range`, bytes per run, off and on, two rounds: literals 15,720 and
15,720; 1 variable 17,060 and 17,060; 3 variables 17,104 and 17,104. Time was noise (50–100 µs, load ~6).
Request bench A B A B (literal goal): child 244/242/242/242 KB, root 4061/4076/4069/4068 KB; times overlap.
The existence check's cost is not measured.

**7. Red with settle on** (baseline: C# 1 known red, plang 335 pass, 1 skip). First run, 31 C# and 4 plang:
- llm: messages (2), a held reference re-read (1), permission "shown and asked" flows (5), conversation (2),
  `ANamedKey…` (1)
- terminal: `NamedFoldersHoldingNone`, `AProgramOutsideTheApp_StartsUnasked`
- goal by variable: `H1`, `H2`, `AnErrorEvent_HoldingAClause`
- snapshot: 5 C#, `EventComesBack`, `FreshAppGoesOn`
- clause filters (5), `AtBind_AnItemThatIsNotThere`, `%identity% holds nothing`, `ARequiredVariableHoldingNothing`
- `AValueIsAValue`, `LlmContinue`
- `TheCoresSurface_IsThePinnedOne` (my probe's member)

## Two faults today, found on the way
- A text naming two dict variables throws: `"through %y% leaves %x%"`, both dicts, gives `InvalidOperationException:
  Cannot write the start of an object/array after a single JSON value…`. One dict renders. Checked without the probe.
- `timer.sleep` with a duration of `"abc"`, and `math.subtract` with an overflow of `"abc"`, null or never set,
  answer `ServiceError: NullReferenceException`.

Probes: the generator, `ICodeGenerated`, `event/clause` and two throwaway test files, all reverted. Tree clean,
rebuilt, nothing of it committed.
