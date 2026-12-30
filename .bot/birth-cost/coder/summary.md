# birth-cost — coder

**Version:** v1. The plan is the architect's: `.bot/birth-cost/architect/plan/start.md`.

## What this is
A start and a request made things nobody asked for, and asked the disk the same question several times for one goal. Now each thing is made at its first ask, and a goal's `.pr` is asked about once. A plang developer sees no difference.

## What was done

**Part 2, loading a goal** (97bf9cbc1)
- `PLang/app/goal/list/this.cs`: one stat of the `.pr` says whether it is there, whether the goal held is still as it was read, and stamps the read. A refused stat is the load's answer; a question that waits is `PermissionDenied` with the read verb, so an event file never goes unbound in silence. The stamp is one record.
- `PLang/app/goal/setup/this.cs`: hands the loader the stat it takes. Only a `.pr` that isn't there means "no setup".
- `Beside` (goal list) and `Files` (`PLang/app/event/list/this.cs`) list a folder without asking first whether it is there.

**Part 1, what is made at birth** (21a7f2124, 6760dd8fb)
- context: its values, deadlines and trace at their first ask. The trace still says when the context was made.
- call: the set of argument names at the first name; tags are swapped in with compare-and-swap, no lock.
- action: its moments at the first clause, `Default` and `Child` at their first ask.
- type: `Owns` makes nothing. The type list's `Extension` makes no type only to carry a name.
- setting: `Get<T>` makes no Data to carry an error.

## Code example
What parallel runs may ask at once is made once:

```csharp
public TraceContext Trace
    => _trace ?? Interlocked.CompareExchange(ref _trace, new(CreatedAt, App.type.list), null) ?? _trace;
```

## Tests
- The plan's tests are green: `BirthTests` 34, `LoaderAsksTests` 12. The surface golden didn't move.
- The full run is on the branch's last code commit; its counts are in the message to the architect.

## After the review (PASS on 6760dd8fb)
- Row 6 (a type's facts asked without making its empty kind) came out, with its test: the bench showed one object saved in a root start and none in a sub request.
- `goal.list.Read` takes the source alone and asks it for its `.pr`.
- `Extension` asks `Made` with the names. A comment names `Start`. The action's field for its child list's type is `_type`, and its constructor has a block body.
- Kept as they are, by the architect: the stat comes before what is bound `before` a load; the loader makes the file reference without the format's `Check`, which is in the backlog for the day a `.pr` is checked.

## What is left
- The llm tests once live, the docs, the merge.
