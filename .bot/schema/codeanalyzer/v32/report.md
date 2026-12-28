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

6. **A condition's `IsGate` is held only by three decider pins, which are red with it.** They are the three the coder left
   for a decision (`d23203af7`): `%vat%`'s type after an `if`/`else` that both set it. With `IsGate => false`, all 8
   `PickListTests` pass; with it on, 3 are red. No row asks for the forgetting on purpose (`SchemaBuildTests`, Runtime stay
   green without it). Once the pins are re-pinned, a row in `ScopeTests` for the flat form would say what is meant. (My
   first word to the architect didn't have this.)
7. Four built test goals now stop, rightly, but each tests the run's refusal, so none can be rebuilt:
   `AFieldTheSchemaDoesntHave`, `AnAddressNotSent`, `TheShortFormMakesTheFields`, `ATypeMisspeltIsNotFreeWords`. To the test
   designer (212).

## What was asked

- **Is a right goal stopped?** A real build walks a goal only when a step of it is open, so each built goal was walked as if
  one were: 592 `.pr`, 810 goals, 2,884 steps, before stage 8 and after. Before: no stop. After: the four of finding 7,
  nothing under `os/`. No `.pr` failed to read. To be run again when 211 and 212 are in.
- **Rows 16 and 17's field cases, the rule off:** with `body.Leave` doing nothing, all six "may not have run" rows of `S816`
  are red, the four field cases too. (`IsGate` alone turns none of them: finding 6.)
- **`Hop.Of`:** every public member name a value class has, on eleven places of a schema'd value (3,548 asks): the build and
  the run agree. `then`, `else`, `allOf`, `$ref` with more beside it, `additionalProperties`, a field named `count`/`type`,
  indexes: agree. `anyOf` under a declared field: finding 1. `is empty` of a field neither has stops the run too (`S27`).
- **The action frame:** nothing the walk binds is lost: the frame has no variables of its own (its store is for the diff).
  A loop's item is only for an inline body (indented steps under `foreach` aren't plang), and `S804` has it.
- **`Leave` (197):** every action started from C# is composed. One thing by reading, not run: a composed `goal.Call` (the
  permission ask, an event's goal) still runs a goal whose own actions leave their answers. After success the outer answer
  overwrites them; after a failure an `on error` sees them. Events are 199; the permission ask is not in its words.
- **`Code`:** finding 2.

## Suites and bench (at 11a5eec46)

- `Wire` 3 red: the three pins of finding 6.
- `Modules` 13 red: `S829` ×9 (212, not yet in), `S822` ×3 (194's names line, the builder's), `ATeachingFileThatCantBeRead`
  (older).
- Bench at 964838f7b (row `stage8`; sweep, plang test, birth, request): bytes no higher than any recent row on the branch,
  held memory 2.1 MB flat over 3,000 requests. Load 43, so times aren't compared. `plang --test` 374 pass, 1 fail.

## 211 (11a5eec46)

Read: a declared type is now what the build knows, and only a literal's value with it. No finding by reading; the walk
with it is the one still owed.

## After 212 (87ed04d50), run at 153719b7e: PASS

- **The walk:** 810 goals; only the four old `.pr`s of the goals the test designer changed stop. Nothing under `os/`, none
  under another test. They need the builder's rebuild.
- **The refusals the run agrees with:** 954 of 954 on the schema with no option; on the `anyOf` shape 3,209 of 3,209
  (3,210 before, one of them the false stop). No disagreement on any shape, brackets, rows by index and a `then`'s
  `additionalProperties` included (before the mend it had two more false stops: a list's rows by index, and
  `%form["zz"].c%` under `then`).
- **What builds now that stopped:** a wrong name where an option speaks: in a row an `anyOf` speaks of (`%form[0].nope%`),
  under a `then`'s `additionalProperties` (`%form.zz.nope%`), and under the field itself. As chosen.
- **A loop over a list:** rows with `anyOf` or `then` build; a whole list variable is checked (`S804`).
- **Two places the build is loose, both before the mend too, neither a false stop:** a loop over a *field*
  (`loop.foreach(Collection=%form.items%, …); %row.nope%` builds with no option at all, so `foreach %order.items%` checks
  nothing); a name in brackets (`%form.pay["nope"]%`).
- **`plang --test`:** 393 = 386 pass, 1 fail (`EachRowIsAnOrder`), 5 stale, 1 skipped. The bench's 374 is the same with the
  `llm` tag left out (12 more skipped). The 5 stale don't run: `IsItsSchemaInACalledGoal` (never built), and
  `AnAddressNotSent`, `AFieldTheSchemaDoesntHave`, `ATypeMisspeltIsNotFreeWords`, `TheShortFormMakesTheFields` (changed,
  not rebuilt).
- **Suites:** Runtime green; `Wire` 3 (the pins); `Modules` 4 (`S822` ×3, the older one).

## The tidy commit (73f3ac8ae) and 217 (b48ded94e): FAIL, mended by one line (220)

- **73f3ac8ae stops right goals**, though it says nothing built changes. `variable.set`'s `Given` answers whatever the
  follow gave; a follow the walk can't do is a failed Data, and `Scope` returns its error (`!known.Success`, meant for
  `Made`). Seen on `set %a% = %rows[%i%]%` and `test/module/goal/call/tasklistedwhilerunning`; with `set.cs` as it was,
  neither. Mend tried: `is { IsInitialized: true, Success: true }`. Pattern: a choice belongs on the element (one branch
  reads two different answers' `Success`).
- Known code: `keep.Know` places a kept set in its place when nothing produces a value, where it was written last. By
  reading only a typed hint can differ.
- **217 is enough:** every answer type the catalog has, handed to every option of every action (7,896 pairs): none is
  refused only for its empty value. Older: a list or dict handed to a `browser`, `screen` or `task` option throws out of
  the walk instead of refusing.
- The walk is now a test: `v32/BuiltGoalWalkTests.cs`.

## 220 (3f75f178e): the walk is clean

- `BuiltGoalWalkTests` passes: no built goal refused, the four rebuilt ones included. The mend is the one asked, and
  `foreach` reads `Success` too.
- `Modules` 10 red: `S831` ×2 and `S832` ×3 (216, not in), `S837` ×4 (221, not in), the older one. `Wire` 3 (the pins).
  Runtime green.
- 219 (c1e24cfa6), by reading: right for what it says. A `%!…%` written into a text the step doesn't have (`"%!error% world"`)
  is now taken, as a bare `Value=%!error%` already was; a variable of the program's that the step doesn't name is still refused.

## Stage 8's C#, last look (216, 225), at 5965d72be: FAIL, on tests only

The code does what it should by every run. Two things that would undo it go unseen by the tests.

**Behaviour (pattern 12, one question one answer): holds.**
- The walk over all built goals is clean. 26 right programs that hand a schema'd field on (`set`, two `set`s, a loop over
  a field, brackets), where an option says more of it, all build. The build against the run: nothing that reads is refused.
- 225: the three throws do what they say; `Schema.Unsent`, the one catch beside them, answers the error.
- A loop over one of the app's own gives its item no type now. The types told to the model are the same for every built
  goal before and after 216 (602 lines). Not worth a change.

**Findings (tests; the deletion test).**
1. **Security's case has no test, and the old code passes the suite.** With `Fit` out of stack answering again (as 221
   did), no schema test goes red, and security's write is **taken** (`not`^44, 45 and 58 deep). With the throw it is
   refused. The case is `v32/TooDeepPartedWrite.cs`: `if`/`then` names `f` again with the same node, `set %x.f% = %b.f%`,
   wrong at the bottom. Row 38's parted ways use an even count of `not` and another `then`.
2. **216: six changes to the field check leave the whole Modules suite as it was** (run together): `IsAddress` dropped
   from `Field`; `Naming` dropped (a field only an `if` names would be refused: a right goal stopped); the list check
   dropped in `Index.Of`, and in `Property.Of`; a variable inside brackets no longer checked in `Known`
   (`%orders[%form.phnoe%]%`); the `Polymorphic` answer in `Known` (maybe no different). Worth a row each for the
   `if`-named field and the bracket variable first.
3. Caught by one test or only by the walk: 220's `Success` (the walk alone), `set`'s `Known` fallback, the loop's `Known`.
4. `make` mutations: `Sent` off and as an answer (S838 / S547), `Inside` off (22 red), `Fit` off (17 red), all caught;
   the llm's cases go red. `Inside` as an answer survives: it tells the top of the walk too, and I found no door that
   takes it.

**Cost: none.** 10,000 rows, before 221, before 225 and now, four rounds: bytes identical (12.93 / 15.98 / 14.61 MB),
time within the noise of one binary (34–57 ms). A refusal at its worst (`anyOf` 30, `not` 54 and 55, 62 deep, 1 to 100
values): 0.2–0.5 s; each runs out of stack on the first value, so the count doesn't matter.

**Wording.** A write too deep into a field a part speaks of says `it isn't a dict: f.next.next… is nested too deep`; one
no part names says `it isn't a node.schema.json`. "Isn't a dict" can mislead someone who sent a dict: the true reason is
at the far end of a long path. Small; "can't be checked" instead of "isn't a X" would do. Other write refusals name the
whole value rightly.

## Why row 38 did not see 221's answer (asked by the architect)

**It depends on where the stack runs out, so those cases guard nothing reliably.** `SchemaUncheckedTests`:

| code | Debug (`dev.sh`) | Release |
|---|---|---|
| 680c1c10a as it stood (221's code) | 4 red | **0 red** |
| be3ca04fb with 221's answer in `Fit` | **0 red** | 4 red |
| be3ca04fb as it is | 0 red | 0 red |

My first mutation run was Release, and its mutation sat behind a switch beside others in the same method: none red. The
same answer written plainly gives 4 red in Release. A few locals move the frames enough.

**A shape that holds:** the parted write of `v32/TooDeepPartedWrite.cs` with `not`^54, 45 or 58 deep, on the ordinary
thread: the old answer is **taken** in Debug and in Release. `not`^44 is taken in Release only. Better still, ask several
of these shapes in one test, so it doesn't hang on one frame size.

## Last round, at ebf1d49b6 (456b553cf, a1781427d): PASS

- **Mutations, one at a time, Debug: all seven caught.** `Naming` off (S840), `Known`'s inner loop (S840), the list rule in
  `Hop.Field` off (3 rows) and a number taken as a name (3 rows), 220's `Success` (the walk alone, which is in the
  suite), `set`'s `Known` fallback (S831), the loop's `Known` (S831).
- **Row 38 with 221's answer in `Fit`:** red in Debug (the sweep) and in Release (7 rows); green on the code in both.
- **Lists, build against run** (5 shapes, 450 asks: names and numbers, dots and brackets, read and written): the build
  refuses 76, and none of them runs. No right step stopped.
- **The walk** is clean. **Suites:** Modules 5979 with 1 red (`ATeachingFileThatCantBeRead`, older), Wire 698 and Runtime
  1582 green. `plang --test` and the bench not run this round.
- a1781427d: a write too deep names the whole; its rows are green.

## Bench at the branch's end (330361317 against a9fe0e380, same machine and sitting, load 7–8, 300 s rests)

No row of a9fe0e380 existed, so it was measured here. Rows in `Tools/Bench/record.md` (`end-*`, `again-*`).

| Number | a9fe0e380 | tip | |
|---|---|---|---|
| Sub birth | 0.16 ms, 53 KB | 0.11 ms, 41 KB | better |
| Root birth | 13.4 ms, 2206 KB | 14.7 ms, 2134 KB | time inside the band (±1.5), bytes better |
| Sub request | 1.13 ms, 240 KB | 1.03 ms, 209 KB | better |
| Root request | 31.1 ms, 4038 KB | 24.8 ms, 3613 KB | better; 16 KB over the lowest on record (615f8a5b2, not traced) |
| Held, sub and root | flat 2.2 / 2.1 MB | flat 2.1 / 2.1 MB | same, after the rest too; no growth |
| `plang --test` | 4.3, 3.9 s (338 pass) | 4.9, 4.2 s (379 pass, 1 fail, 1 stale) | second round inside the band |
| Build, incremental | 10.5, 12.7 s | 17.2, 11.9 s | second round inside the band |
| **Build, clean** | 53.6, 34.2 s | 70.7, 49.9 s | **+16 s, both rounds** |
| **C# sweep** | 63.8 s | 189.0 s | **3×** |

- **Clean build and sweep have no decision; they are the branch's size.** 5,660 lines added in `PLang/*.cs` and 19,497 in
  `PLang.Tests/*.cs`. Modules without the schema tests: 3,574 tests in 46 s (runtime2: 3,143 in 53 s). The 2,405 schema
  tests take 135 s by themselves, some on purpose (deep walks in child processes). Wire and Runtime alone are as before;
  in the sweep they are slower only beside the longer Modules.
- **Sweep red:** `ATeachingFileThatCantBeRead`, red on a9fe0e380 too.
- **`plang --test`, both new with the branch:** `EachRowIsAnOrder` fails (`'dict' and 'text' values cannot be compared
  with '=='`): its sub goal's `if %order% is order` is built as `==`, last built before 194's line of schema names.
  `AddATextToAText` is stale (row 35, its `.pr` not built). Both are the builder's.

## 9abfbebed (the audit's two small things): PASS, by reading

`schema.whole`'s private `Element` was `type.Element` (`type/this.cs:208`) word for word; the rest is words, and the doc's
claims about the operators and `Settle` match the code. Added members in the locked core: none.

## After the cuts (126a1111f): the sweep's row, the schema tests alone, the clean build

- **C# sweep 152.6 s** (was 189.0), load 4.95, row `after-cuts`. Red: Modules, 1 of 5972,
  `ATeachingFileThatCantBeRead_…` (older, red on runtime2 too).
- **Schema tests alone 93.0 s and 89.4 s** (2,398 tests, 0 failed; load 4.3–4.4 at each start, ~16 at the end: the run's
  own). The earlier 135 s was taken under load up to ~22.
- **Ten slowest** (s, round 2, under the run's own crowding), 404 s of 2,282 summed: S531 whole files 52.8; S531 each
  type 50.4; S212z 49.4; S531 each option 48.6; S308p 46.5; S308o 46.2; S212aa 35.4; S546 34.5;
  S529 thousand kept orders store 20.4, snapshot 19.7.
- **Clean build**, each project compiled alone, runtime2 → schema, two rounds: PLang 8.7/8.5 → 12.3/10.0 s,
  Tests.Modules 8.1/7.8 → 15.6/9.9 s, Runtime 5.7/6.3 → 8.7/5.8, the others level. Sum 37.3/38.4 → 53.1/40.4 s: +16 in
  the first round, +2 in the second. Generator: PLang 1.6 → 2.3 s, Tests.Modules 2.0 → 2.6 s. So not the generator
  (under 1.5 s of it); the rest is more source, and its size alone isn't settled by these (the rounds disagree).
