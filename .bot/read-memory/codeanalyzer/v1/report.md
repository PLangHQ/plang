# read-memory — codeanalyzer v1

Read: `228955cf0..114f63daa`. **Verdict: NEEDS WORK** (small). The production code is right; one line of it has no test.
Next: **coder**.

## Caused by the branch (fix here)

### 1. `copy._read = null` has no test — `PLang/app/type/item/source.cs:380`

**Deletion test (run):** with the line removed, all 16 `ReadIsLetGoTests` pass.

It is needed. `Retype` is a `MemberwiseClone`, so once one context has opened the content, the next context's copy
carries the same `_read` table. That copy goes into the value's history, and the table is held from the living
context again. It is the plan's "both tables" case.

A probe (run, then deleted) is green on the tip and red without the line. It watches the opened values, not the
source (the source dies either way):

```csharp
var value = new source("""{"id": 1}""", App.type.list["dict"], format: App.type.list["item"].kind["json"]);
await value.Open(Ctx);
await value.Open(App.actor.list.System.Context);
var table = (ConditionalWeakTable<context, item>)typeof(source)
    .GetField("_read", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(value)!;
return table.Select(one => new WeakReference(one.Value)).ToArray();
// twenty of these, then a collection: none alive
```

It belongs in `ReadIsLetGoTests`, beside row 6.

### 2. Comment now misleads — `source.cs:362-367`

`_read` says "Weakly held: a context gone takes its read with it", right beside a json table that now holds its value
weakly. `_read` holds its value **strongly**, for as long as the context and the source live: until the write takes
it. Say that.

### 3. Row 7's guard is not row 7 — `ReadIsLetGoTests.cs:223-232`

The plan's row is "`if %orders%`, then a field: parsed once". The test reads the value first, holds it, then asks
truth, then reads again. The `AsBooleanAsync` line (229) can be deleted and nothing changes. It does pin that a held
parse is reused. It does not pin that a truth asked **first** and a navigation after parse once. Either rename it to
what it shows, or ask truth first and compare with what the table then holds.

## Older, in a touched file (boy scout, small)

- `source.cs:133-139` — two `<summary>` blocks stacked on `IsFinal`. The first describes the parse, not this property.
- `source.cs:19-21` — a comment about the declaration field, which is gone; it now sits on top of `_format`'s comment.

## For the backlog (by reading, not run)

`Retype` (`type/item/this.cs:405`) clones a source's `_read` and `_opened` tables along with it. A re-declared source
can then find the other's entry: `Open` returns early (`source.cs:375`) and writes what was read under the old type.
Older than this branch.

## The cut (passes 1–4.5)

- Each half is covered on its own. No copy: 2 tests red (cancelled write, bytes to a file). Parse held strongly:
  9 red. Together the coder's 11.
- Root cause, not symptom: the cycle is history → content → table, and it is broken at both tables.
- A weak parse can be collected between `if %orders%` and `%orders[0]%`, then it parses again. The plan allows that.
- A kind that parses to a shared value (`bool.True`) takes no history (`history/closed`), so nothing sticks to it.
- OBP 1a/1b: nothing new. No new member, no new type, no new fork.

## Locked core: added non-private members

None. The diff changes one private field's type and one method's body.

## Deletion test on the rest

`json/source.cs:29` (`TryGetTarget`): covered by `AParseStillHeld`. `source.cs:384` (`!ReferenceEquals(value, copy)`):
not mutated.

## Bench (request part only)

Row in `Tools/Bench/record.md` (`read-memory-review`, load 2.52, no rest: no store or pool change).

| | this | parent (`last-answer` tip) |
|---|---|---|
| sub request | 206 KB | 206 KB (lowest on record) |
| root request | 3,590 KB | 3,610 KB |
| held, 0 → 3k | 1.6 → 2.1, flat; 0.1 → 2.1, flat | |

Nothing grew. `json-append` has no row of its own.

## Tests

`ReadIsLetGoTests` 16/16 on the tip. I did not rerun the classes around it (the coder's counts) or the 400-read
program. No full run exists for 114f63daa (the task said not to).
