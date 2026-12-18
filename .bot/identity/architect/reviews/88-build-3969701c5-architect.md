# 88's build (3969701c5) and the v6 nits (f5db04a53): my read, before the codeanalyzer's

Decision 95. Read: `data/this.cs` Carry and Value with their docs, `Fluid.cs` the three readers, the two tests.

## Matches 95

- `data/this.cs:373` keeps an answer only on `Success`; the doc says a failure keeps nothing and the error stays until a read succeeds.
- `Carry` takes `Error = read.Error`; its one caller (`content/this.cs:102`) asks it only after a successful read, so it clears the last failure.
- Fluid: a 404 is nil in all three readers, any other error throws; the gone-file test renders `Doc: `; `AFailedUseTests` asserts `%doc%` says success. `content/this.cs` unchanged.
- Coder's numbers: C# all green but the environment-only baseline; `plang --test` 324/323/1 skipped.

## Findings

1. **No statics** (CLAUDE.md, "No statics (except constants)"): `Item.Read` is now `internal static`, so three nested classes can share it. The rule a template reads a value by (nothing bound or 404 is nil, a value, any other error fails) is the template's; it belongs on an instance the three readers hold, not a static on `Item`. Blocking by the rule; the owner is the open question.
2. **Pattern 12, a null-forgiving answer:** `PlangDoorAccessor.GetAsync` returns `(await Item.Read(...))!`, a nil handed back as a non-null object; the `!` says it can't be null when it is the nil case. Nit.
3. **Watch, not a finding:** `Value()` reads `Success` after the ask, so a Data failed before the ask by something other than a read (a stale error no `Carry` clears) never narrows again. Only content reads change between asks, and content's success clears through `Carry`; no case found where it matters.

## Nit 4 (held by the coder)

`myidentity`/`identity` `Read` copy with the asker's context, then set `Name` (a late stamp). `Copy(name, context)` is `private protected` on locked `data`. (a) `Copy(Called)` keeps the answer's own context: for `%MyIdentity%` that is the System's, against 89's "the asker's own Data". (b) `Copy(name, context)` internal: a locked-surface change, Ingi's. Mine: (b).

## Compared with the codeanalyzer's status (before its report)

- **Both:** `Item.Read` `internal static` breaks "no statics but constants". Its note: the three readers can't share a base (two are `ObjectValueBase`, one an interface). My call: the template's rule is an instance member on the Fluid template, which the accessor, Memory and Item hold; `Item.Liquid` (`:315`) and `Plang` (`:61`) are the same static in the same file, boy scout. Blocking.
- **Only its:** `Carry`'s `Error = read.Error` clears an error from another cause (a handler's `Fail` on a Data holding an unread file) at the next successful read. A watch, not blocking: Ingi's rule is that a successful read clears the error. Mine (3) was the same field seen from the other side: a stale error that no read clears stops the narrow.
- **Only mine:** the null-forgiving `!` on the accessor's nil (nit).
- **Only its:** the `builtin` lambda parameter named like its type (nit).
- Sweep and `plang --test` agree with the coder's. Bench pending (load 5.4).

## Nit 4, probed (the coder)

Ingi: "why cant it just give me the identity?" The identity code already makes a new Data at each ask (`Default.cs:287`); the copy only added the asker's context and a name nothing reads. Probe: the two reads answer the code's Data as it comes, `Default(asker)` makes its answer in the asker's context (the store still the System's). No new red; `plang --test` as the baseline. The probe gave `Settle` an optional answering context because `Create` shares it (`Default.cs:56`): a fork; each caller makes its own answer instead. Decision 96; built with the review's fixes.
