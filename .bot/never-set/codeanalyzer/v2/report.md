# never-set — stages 2 and 3, and stage 1's fixes — codeanalyzer v2

**Verdict: NEEDS WORK.** Stage 1's fixes hold. Two things to fix in stages 2 and 3 (findings 1 and 2), one gap in stage 2's
claim (3), two small ones (4, 5).

Reviewed: b72bdaa38, b25e98e3c, d8d239bc7 (stages 2 and 3), 040907eb5 and a8d23e794 (the fixes), at 05f4d84ae. I read
the changed code and its callers; not every touched file whole.

## Findings (numbered; pattern in brackets)

### 1. A write into `%!test.x%`, `%!error.x%`, `%!event.x%` answers OK and keeps nothing [2: one class behaves differently by case] — blocking
Run: `set %!test.x% = 1` → OK, reads back null, nothing held. Same for `%!error.x%`, `%!event.x%`, `%!error.message%`,
`%!goal.x%`. `%Now%` refuses the same write with `VariableNotWritable`.
At 22e20ea9b the first four kept it (a dict, read back 1), so this branch made the loss silent (since stage 1,
bcfd21e58: the app member that is null answers as initialized, and `Write` writes into a copy nothing keeps). `%!goal.x%`
read back unset there too.
Where: `type/item/variable/code/Variable.cs`, `Binding`: `if (await Start(null, context) is { IsInitialized: true }) return data;`.

### 2. The refusal that replaces a fault is any error on a given option, and it is changed [12: one member answers two questions] — blocking, d8d239bc7
`goal/step/action/this.cs:378-393`. `Refusal` takes `FinalValue.Error` of a given option, whatever put it there.
`%held%` holds a failed step's error `Earlier`; `loop.foreach(Collection=%fault%, Parallel=%held%)`:

| run | answer | its list | `%held%`'s error list |
|---|---|---|---|
| 1 | `Earlier` | ServiceError | 1 |
| 2 | `Earlier` | ServiceError ×2 | 2 |
| 3 | `Earlier` | ServiceError ×3 | 3 |

The type refused nothing, the answer is an old error, and `refusal.list.Add(err)` grows the variable's own error on every
run (a value never changes; an app that shares it sees it too).
Fix: tell a type's refusal from a failure the value already held, and answer a new error holding the fault rather than
adding to the one found.
Unpinned: `.Where(option => this[option.Name] != null)`, nothing goes red without it.

### 3. A failed deep write on a `!` name still leaves an empty dict [7: new need beside existing mechanism]
`set %!foo.a.b% = 1` → `VariableNotFound`, and `%!foo%` now holds a dict. Same for `%!data.a.b%`. Stage 2's claim is that a
failed write changes nothing. Not new (22e20ea9b does the same). `Binding` stores through `Ensure` before the write is
known to succeed; a program's own name uses `Landed`, which stores nothing.

### 4. `VariableNotFoundException` is down to one throw and no catch (040907eb5) — already done
The coder removed it in a63947f2c while this review ran; nothing to do. As found:

`text/this.cs:162` is its only production use and nothing catches the type. The `string` constructor and `VariableName`
are used only by `ExceptionsTests` (no runtime code for tests). `throw new AppException(await variable.Unreached(context))`
does the job; the class and `VariableNotFound.Name` (read only to fill `VariableName`) can go.

### 5. `IsName` still asks a type by identity [2], by reading
`type/property/this.cs`: `_isMoment = value == typeof(@event.on.@this)`. `event.on.@this` implements `ICreate`
(`event/on/this.cs:15`), so it could answer `IsName` itself and the field would go. Check what `type/this.cs:356` does with a
yes first.

## Your questions

- **Two writers on a never-set name.** 2,000 rounds with 2 writers and with 8: none lost, none failed, one set event per
  write (2 and 8 per round). Stage 1 and 22e20ea9b ran one extra (3 and 9).
- **Deep write cost** (Release, TieredPGO=0, bytes, twice the same):

  | | stage 1 | stages 2+3 |
  |---|---|---|
  | `%x.a%`, set name | 2,464 | 2,336 |
  | `%x.a.b%`, set name | 3,256 | 3,128 |
  | `%z.a%`, never set (with the remove) | 4,648 | 3,744 |
  | step `set %x.a% = 1` | 8,096 | 7,968 |

- **`!` names storing a dict on a failed write:** `!foo` and `!data` (finding 3). `%!app.nosuch.x%` fails and stores nothing;
  `%!build.x%` is `ModuleShared`. `%!foo.a% = 1` succeeds and keeps the dict.
- **Fault with a refused option:** the refusal (`ParallelInvalid`), the fault in its list. **AppException with a refused
  option:** the AppException's error (`OwnKey`), the refusal is not listed.
- **With `on error retry 3 times`:** the list holds one `ServiceError`, the first attempt's. `Catch` returns
  `failed.Error` (`on/error.cs:127`), so later attempts' errors are dropped. Older, the file is not this branch's.
- **`cache` with a bad duration:** `DurationParseFailed` on a miss (action not run, nothing kept) and on a hit (the kept
  value is not served). The next good call is a hit again.
- **A clause option that is refused** (not asked): `on error(RetryCount=%o%)` with `%o%` = "abc" recovers or passes with no
  retry and says nothing. Older, not this branch's.
- **`TenThousandDistinctNames_WithAnEventBound`:** noise. It measures the whole process's heap, stage 2 did not change
  `Set`/`Bind`, it was red once for me before stage 2 (776,456) and green in the sweeps on head. `NotInParallel` or a
  per-thread allocation count would settle it.
- **`%x%` holds a failure, `set %x.a% = 1`:** answers that failure (`Boom`), `%x%` is unchanged, a read of `%x.a%` answers
  `Boom`. Same as 22e20ea9b.
- **`set %items[i]% = 1`, `add 1 to %items[i]%`, `%i%` never set:** both `IndexNotSet`, `%items%` unchanged. Same as
  22e20ea9b.

## Stage 1's fixes (040907eb5, a8d23e794)

- Finding 1 is fixed: a method in an `%!app…%` index is called once (read, in a text, through `variable.get`), a shortcut
  runs once.
- Findings 4 and 5: done (see 4 and 5 above for what's left). A text over a held failure answers that failure and leaves it
  unchanged.
- **Finding 6:** you're right that K7 pins it. I found no case where that read stays silent.
- **Deletion test:** removing `Index.IsLookup`, `Runs`' walk of inner variables, the text's `!bound.Success` stop and the
  `property.Variable` try/catch together turns G6, G7, G8, A19, A20 and K7 red.
- **`%!app…%` read, measured again:** `set %y% = %!app.filesystem.root%` is **10,721 bytes, unchanged**, against 7,328 for
  `set %y% = %a%`. All of the added 1.8 KB stays. `%!app.actor["user"].name%` reads 12,243.

## Tests and bench

- C# at 05f4d84ae: all green but the known `ATeachingFileThatCantBeRead…`. `plang --test`: 341 pass, 0 fail, 1 skipped.
  The three reds you named are green now.
- Bench row for 674828326 (stage 3): bytes and held memory inside their bands against the base. Load was about 40, so no
  time in it means anything. Build time not measured.
