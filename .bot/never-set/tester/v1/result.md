# tester v1 — never-set: PASS, two small findings

Head fdfafb6b9, parent runtime2 aec406663. Probes are formal steps, built and run on both (`probe/`).

## Gate (`./dev.sh full` on fdfafb6b9)

Modules 2191 (1 red), Types 1096, Wire 694, Data 973, Generator 194, Runtime 1502 (all 0 red); plang 342: 341 pass, 1 skipped, 0 stale. The red is `ATeachingFileThatCantBeRead…` (root, known). No new red name. Tree clean after.

## Findings

### 1. The error's first way out doesn't work where the step needs more than "something"

The stops I printed say: "give it a value first (`set default %x% to empty`), or ask whether it is there". `empty` as a value is null (decision 11), so following the first way (`probe/follow`):

```
- set default %rows% to empty          (never set before)
- count %rows%                         → NotA: 'rows' is a null, not a list
- set default %queue% to empty
- first of %queue%                     → NotA
- set default %total% to empty
- add 1 to %total% (math.add)          → InvalidInput: math.add requires two numbers
- set default %i% to empty
- write out %items[i]%                 → IndexNotSet
- set default %user% to empty
- write out %user.phone%               → VariableNotFound again
```

`set default %total% = 0` works (`probe/retry`). The suggestion could name a value of the kind the step needs, or lead with asking. Also: `%!app.nosuch%` stops with no suggestion at all.

### 2. Nothing pins that `on.event` listens without reading (`type/property/this.cs`, `_isMoment`)

With `IsName => Type.IsName` (the `|| _isMoment` removed) Modules, Runtime, Data and plang stay green. It changes behaviour:

```
- on.event(Event=%later.on.set%, When="after", Action=goal.call(Name="Log"))     (%later% never set)
  branch and parent:  EventUnreached
  without the guard:  VariableNotFound
```

D7 (`AtBind_AnItemThatIsNotThere_IsUnreached`) uses `%!channel.audit.on.write%`, which answers the same either way (run). A test with the goal above pins it.

## Held

- Ordinary programs (`probe/ordinary`): loops (list, dict with key, unnamed, empty, nested), a called goal's writes and return, bodies, recoveries, `set default`, exists, parallel and async calls, task.wait, `%!error%` with and without an error, paths, indexes, methods, a missing field given to a call, plang's own names, an event on a never-set variable.
- Ways past (`probe/past`, `past2`): query filter and order, `set default` of a set one, return, throw's message, elseif (only when reached), foreach's collection and `parallel`, call's name and nested parameters, nested values, `%x?%`, an event's parameter, `as %t%`, math, assert's message, an ignored write, an index, the channel option, parallel loop, async call. All stop. A recovery or filter that reads one keeps the action's own error.
- retry, timeout, cache: the variable never set is the answer and `on error` takes it; recovery then retry goes through.
- Mutations, each red: clause list / record / after-moment, call rows, `Use`, `Change`, `variable.get`, names inside a name, "member of nothing is nothing", `Stands`' `Runs` (the new test).

## Stops that are new, and by the rule (for the developer's eyes)

- A flag set only in a branch: `if %n% > 5, set %big% = true` then `if %big% == true` stops when the first is false. The parent went on.
- `%!app.shop.nothing%` on a dict the program put under `%!app%` stops (whole path); a program's own `%shop.nothing%` is a field and isn't asked.

## Older than the branch (same on the parent)

A text with two `%` around anything reads as a variable: `set %fmt% = "%Y-%m-%d"` and `"… like '%abc%'"` stop with `VariableNotFound`. The new suggestion reads oddly there (`set default %Y-% to empty`, by the message's shape; not printed).

## Not done

- A build from words: no key. I read the builder's `.pr` for `AsksFromTheWords` against its steps.
- llm tool calls and sub apps: by their C# tests and the recorded llm answers only.
