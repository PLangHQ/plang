# last-answer: stages 1 and 2 (5858f17e0, ee78a0338)

Verdict: **NEEDS WORK** (coder). No bench and no whole suite, as asked. Stage 3 (9b0f9a6ec) is not read yet.

Patterns the branch follows: the plan's "one door" (7: a new need uses the frame that already keeps `!data`), and "read where the step is". Findings are numbered by the pattern in `obp-patterns.md`.

## Stage 1

### 1. Pattern 11 (ready before it's used): `%!data%` is built for every bound before-event, read by one kind
`goal/step/action/this.cs` (`Attempt`, `Given`). `Given` runs whenever `on.before.Count > 0`. Only a program's event reads what it makes (`event/call/this.cs`). A C# event ignores it, and `--debug` binds one on every action it follows (`module/debug/this.cs:91`, handler `(item, _, context)`).

- **Read without a reader.** `module/debug/this.cs:183-185` says a before-display must not run value doors, since that renders templates and changes what is watched. `Given` now does exactly that under `--debug`.
- **Cost**, one action, 3000 runs, bytes per run (times are not usable at load 25):

| step | no event | after event | before event |
|---|---|---|---|
| `set %x% = 5` | 14,656 | 15,760 | 22,048 |
| `set %y% = "a %x% b %x% c"` | 12,479 | 13,584 | 35,211 |

So `Given` is about 6 KB on the smallest action and 22 KB with one template.

**Made twice:** the handler (`Bind`, then `Dispatch` resolves again), a `Data<T>` per property, a `ParamSnapshot` per property and their list, and a new dict per property (`given.Set` copies).

**Root fix:** the first asker makes it. `event.call.Start` knows it runs before an action and asks the action for its properties there, in the step's flow, before it pushes its frame. A code event then pays nothing and `Attempt` goes back to one line. It needs `Given` to be `internal` on the action.

### 2. Pattern 12 (one question, one answer): a property is read twice, and the two reads differ
Probe, `before file.save`, `Value="%Now.Ticks%"`: the event saw `639340210446781676`, the file holds `639340210448556266`. The same holds for `%GUID%`, a method call, or a file that changes between the two reads. The plan says the event sees what comes in; here it sees another value. Fixing 1 does not fix this: what the event reads and what the dispatch runs with have to be one resolve.

### 3. Pattern 7 (a new need beside an existing mechanism): the properties come from the error diagnostic
`Given` walks `handler.SnapshotParams()`, which exists to put parameters on an error: it computes `PrValue`, `DeclaredType` and `PrType` that are thrown away, hands a `[Sensitive]` property over as the text `"******"`, and types the value `object?` so `Given` has to test `is not data.@this`. A door that answers name and Data is the right source. It would be a member on the handler interface, so it is your call with Ingi.

### Found by probe and already fixed (d15b8324f, read, not run)
An option that names a variable was settled, so `before variable.set` showed `%!data.name%` as the old value, and with `x` unset, reading it failed the set.

### 4. Pattern 7: `"!data"` and its frame are spelled at five sites
`event/call/this.cs:88-89`, `channel/type/goal/this.cs:135-143`, `module/on/error.cs:134-135`, `module/permission/code/Default.cs:138`, and `module/on/code/Gate.cs:25` (older). The plan asked whether the frame should say it. A door on the call stack would be an addition to locked call memory. Not blocking; I would not ask Ingi for it alone.

### 5. Smaller, this branch
- **Creative names:** `asked` (`Default.cs:132`, while `asked` is also the verb at `:25`), `came` (`event/call/this.cs:88`), `found` (`error.cs:134`), `given` (`action/this.cs`). They are `properties`, `data`, `data`, `properties`.
- **Stacked comments:** `goal/this.cs:378-379`. The first describes `var result` two lines down, the second the line under it.
- **Stale doc:** `Documentation/v0.2/io-channels.md:242` still says the goal gets the value as `%message%`.

### 6. Risk, not probed
`Given` runs outside `Dispatch`'s catch. A C# exception from a render or a resolve (not an `AppException`) would leave `Action.Start`, past `on error` and the frame's record.

## Stage 2

The fix is at the right place: the read now happens before the stream is held. I found no hang: signing inside `Encode` runs no action, and a file's content inside a list wrote with an event on `permission.check`.

### 7. Deletion test: nothing holds `channel/type/stream/this.cs:72`
Removed `if (data.Signature == null) settled.Signature = null;` and ran Modules: 6281 tests, 7 failed, none of them about it (six are stage 3 rows not yet built at that commit, one is the known `ModulePageTests`). The line needs a test: a signed variable written to a plang channel goes out under a fresh signature. (On the stage 1 tree two writes of a signed variable already went out with two new nonces.)

## Older, in touched files
- Pattern 2: `goal/step/action/this.cs` `IsCondition`, `IsBranch`, `Link` decide by name strings (c15662280e, 4e9e84ce4d, 308bb583f9).
- `os/system/builder/.build/builderchannel.pr`: the body step says line 7 under a step at line 8. I take it the cached code was carried over with its old line (`Step.Merge`); not verified.

## Locked core
Non-private members added by stages 1 and 2: **none** (two private constants removed in the channel; `Recover` and `Given` are private). Behaviour changes, all the plan's: a before-event is handed a result, and `%!event.data%` before an action or a goal is now that dict.

## Probed after the review: a run saved inside an event's goal (41f88ed24)
Pause as the first step of a before-action event's goal, save to a file, resume from the file. Read back as `%!event!data.<property>%`; `%!data%` itself can't be read after a resume here, since the paused save runs again and overwrites it. The written `!data` entry on the frame holds every property.

| before | properties | after resume |
|---|---|---|
| `file.delete`, `file.read`, `timer.sleep`, `condition.if`, `variable.set` | path, bool, template, duration, choice, name, dict value | come back |
| `file.save` of a secret | value | written as null, as a snapshot never keeps a secret |
| `goal.call` | `name` (type goal) | **does not**: reading it fails with `MaterializeFailed failed to read %% as goal: json.Reader.BeginObject: expected StartObject, got String` |

### 8. A goal in the dict is written as its name and can't be read back
The run resumes as long as nothing reads `name` (checked). The error surfaces only at the read, and names neither the variable nor the goal. On fd2306a4c the same run resumes and there is no such property, so this arrives with the dict. The producer is how a goal value is written and read in the snapshot view; a special case in `Given` would be the wrong place.
