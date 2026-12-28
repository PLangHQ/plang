# Part 1 of option-read: blocked on one question

The plan is the architect's, `../../architect/plan/start.md`, read at 6b3f834f7. No production code or test is written.

## The question: how does an option that has failed throw at every read?

Decision 10 has `data.option<T>` override `Value()`. C# refuses it. `data<T>` hides the virtual `Value()` with one of its
own that isn't virtual (`PLang/app/data/this.cs:798`, `public new ValueTask<T?> Value() => Value<T>();`), and `option<T>`
is a `data<T>`:

    error CS0506: 'option<T>.Value()': cannot override inherited member 'data<T>.Value()' because it is not marked
    virtual, abstract, or override

Tried in a small program outside the repo, with the same class shape as `data`, `data<T>` and `option<T>`. Nothing was
tried in plang itself.

| Shape | `Value()` first | `Value()` again | `Clr("default")` on the failed one | Locked core, beyond what is approved |
|---|---|---|---|---|
| the plan's | doesn't compile | | | |
| `Fail` alone | throws | silent | silent | nothing |
| B: `virtual` on `data<T>.Value()`, overridden | throws | throws | **silent** | a surface change |
| A: a failed `data.Value()` calls `Fail(Error!)` again | throws | throws | throws | one line in a body, no surface |

`Clr("default")` is how `timer.start` reads `Name` (`module/timer/start.cs:17`). It is a member of `data`, so it asks the
untyped door, which B doesn't reach.

**A, recommended.** `PLang/app/data/this.cs:374`:

    if (!Success) return Empty;                         // today
    if (!Success) { Fail(Error!); return Empty; }       // A

On a plain `data`, `Fail` puts the same error where it already is, so it still answers its empty value. On an option it
throws. The option is then two overrides, `Fail` and `Given()`, and the surface gets only what Ingi has said yes to.

**C, with nothing in the core.** `Given()` reads a copy and answers that, so a check never leaves its error on the option.
`Stale` is then no trouble, but an option read again after its own throw is still silent, which decision 10 refuses. The
callers would also have to look at what `Given()` answered, not at the option.

**Beside it:** `Held()` (`data/this.cs:695`) answers what a failed `data` holds, without `Value()`. `ToBooleanAsync` goes
through it, so by reading, a failed option asked that way stays silent under A too. Part 2 replaces those 19 reads, but
`Held()` is also asked directly by `llm.query` (Schema) and `permission.give` (Expires). The same line there would close it:
`if (!Success) { Fail(Error!); return Peek(); }`. Is it part of A?

## The count so far, by reading

| Place | Found |
|---|---|
| Generated `Resolve` | the step's row and the setting's, `Emission/Property/Data/this.cs:169` and `:177`. The frozen default (`:178`) was given by nobody, so it stays as it is |
| Generated `Parse` | two reads: the typed one, and the untyped one for a selected name (a goal's) |
| Generated `Check` | one read |
| `Validate` | `on.error` (3), `goal.call` (1). The others read only literals `Parse` has already taken: `permission.give`, `condition` (3), `variable.set`, `llm.query` |
| `Build` | `file.read` (`Type` held in a variable). The others are held to `HasVariable: false` first |
| `Scope` | `variable.set` (`Type`, `Default`), `llm.query` (`Format`), `loop.foreach` (`Item`, from the plan, not counted again) |
| Clauses | one place, `event/clause/this.cs`, for all three |
| `on.cache`'s key | `on/cache.cs` |
| `%!data%` in a `before` event | `option.cs`, which becomes `option/list/this.cs` |

## Order, once answered

1. C# tests, seen red; the plang tests' goals.
2. `data.option<T>`, `virtual` on `Fail`, the answer to the question, the generator.
3. The guards run once against the bare type; which went red is written down.
4. Those who ask quietly.
5. `option` becomes `option.list`.
6. The surface golden, with the plan's table as its reason.
