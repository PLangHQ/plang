# never-set — final review — codeanalyzer v3

**Verdict: PASS.** Tester next. The v2 findings are settled on the merged head. What's left is one missing test, one stale
comment and two older things, none of them blocking.

Reviewed: a63947f2c, fac392092, bb55819e2 on 6b6c61970. I read the diff of the production code and its callers, not every
touched file whole.

## The v2 findings

1. **Writes into plang's `!` answers.** `%!test.x%`, `%!error.x%`, `%!error.message%`, `%!event.x%` and `add 1 to` them are
   `VariableNotWritable`. `%!goal.x% = 1` is kept and reads back 1 in a goal; with no goal running it is
   `VariableNotWritable`. (I had read it unset from C# with no goal.) `%!step.x% = 1` is kept on the step it runs in: read
   in the same step it is 1, in the next step it isn't there, as at 71cf00d89.
2. **The held error.** Its list isn't added to by the dispatch any more; the fault is on the frame before it.
3. **A failed write on a `!` name** leaves nothing (`%!foo%`, `%!data%` not held).
5. Stays, `Type.IsName` also decides a value's birth. Fine.

## What you asked to run

- **Cancelled run:** a sleeping action answers `ServiceError`; with `on error ignore` or `on timeout` over it the run ends
  in `OperationCanceledException`; the next step doesn't run. The same three at 71cf00d89.
- **Timeout:** `Timeout`, and `on error` recovers it.
- **Fault in `Start`:** `NullReferenceException`, `OperationCanceledException`, `TaskCanceledException`,
  `InvalidOperationException` each answer `ServiceError` naming the type, and `ignore` takes them. Same at 71cf00d89.
- **Fault inside `Resolve`:** `NullReferenceException` and `OperationCanceledException` answer `ServiceError`; an
  `AppException` answers its own error.
- **Unset index:** `set %items[i]% = 1` with `%i%` never set is now `VariableNotFound` (was `IndexNotSet`).
- **Bytes per step,** Release, TieredPGO=0, 71cf00d89 → head:

  | step | base | head |
  |---|---|---|
  | `count %l%` | 5,512 | 5,512 |
  | `set %y% = 1` / `= %a%` | 7,328 | 7,328 |
  | text with 3 variables | 11,288 | 11,288 |
  | `set %y% = %l[%a%]%` | 8,336 | 8,392 |
  | `set %x.a% = 1` | 8,096 | 7,936 |
  | `set %y% = %!app.filesystem.root%` | 8,874 | 10,721 |

  An ordinary step costs what it did. The `%!app…%` read is the one that grew, as reported before.
- **Bench** (row `never-set-final`): sub birth 53 KB, root birth 2,205 KB, sub request 242 KB, root request 4,080 KB,
  held memory flat: all inside their bands against the base row. Load was 12, so no time in it is compared. `plang --test`
  334 pass, 0 fail (8 skipped, the llm tag left out). C# sweep red on the one known test only,
  `ATeachingFileThatCantBeRead…`. No clean-build timing.

## Deletion test

| removed | red |
|---|---|
| `Index.Resolve`'s `Missing` | J11, `Start_AnUnsetIndexVariable` |
| `Land`'s `data.Peek().IsNull` | J9 |
| `Dispatch`'s `call.Record(fault, …)` | K1 |
| `Stands`' `await Runs(context) ||` | **nothing** |
| `Stands`' `!held.Success ||` | nothing |

## Left

### A. A write through a shortcut runs its goal once, and no test says so
`code/Variable.cs:61`. Without `await Runs(context) ||`, `set %!goal.x% = 1` and `set %!goal.tags% = 1` run the shortcut's
goal **twice** (counted by an event on the goal's start; once with the line). The code is right; it needs a test.

### B. A stale comment [the boy scout rule]
`module/ICodeGenerated.cs:18-20` still says the generated `Start` wraps bare exceptions. fac392092 removed that; `Dispatch`
is the one catch. Older file, the sentence became false on this branch.

Smaller: `Stands`' `!held.Success ||` gives the same answer without it (by reading: the write goes to the rebind loop,
which answers the held failure), so it can go or stay. `Refusal` / `refusal` in `Dispatch` now hold any option's read
error, not a type's refusal.

## Older, not this branch

- A held error is still changed in two places: the first action that answers it stamps its `Params` and frame on it
  (`err.Params ??= given`, `error.At`), and `on error` with a recovery that fails adds to its list on every run
  (`on/error.cs:85,111`; seen: list 1, then 2). Decision 19's "a held error is never changed" holds for the dispatch's
  fault path only.
- A refused clause option (`RetryCount="abc"`) is still silent.
