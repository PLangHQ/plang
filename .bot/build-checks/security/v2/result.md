# build-checks security v2: PASS

2b8713349, on my own build. v1's two findings are fixed.

1. **`%identity%` (Medium): fixed.** `list.add(ListName=%identity%)`, `variable.set(Name=%identity.name%)` and `list.add(ListName=%identity.tags%)`, built from formal and run: each is taken by `on.error`, and the one without ends `VariableNotWritable (400)`. No crash.
2. **A before-set that re-nulls (Low): fixed.** `on.event` before the set of `%cart%` calling a goal that sets it null, then `add`: ends `WriteUndone (409)` at once (the whole run took 1.9 s).

The fix is read: built-ins are asked apart from memory (`Builtin`), and only a null `Find` holds is filled. The same bound is on `Ensure`, the path's `Set` and `Ensure`, and `Change`. `NullBirthTests` 33 and `PlangsOwnNullTests` 11, none failed.

## The retry bound (my judgement asked)

It is fine.

- The event running up to 1,000 times is the program's own event doing what it wrote.

## Info, from reading, not run

The bound also counts losses to honest writers. More than about 1,000 writing one name at the same moment could get `WriteUndone`, with a message that blames an event that isn't there. It fails loudly and loses nothing silently. If it ever shows, the message is the thing to widen.

## Not run

Full C# sweep and `plang --test` (the coder reports both), semgrep (not installed). No production change.
