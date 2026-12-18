# 88: a failure is not a value to keep — the architect's own pass, with the codeanalyzer's

The codeanalyzer's trace came in before my own was written; mine below is my reading of the code, then where it differs.

## The chain (I agree with the codeanalyzer's on 1–3)

1. A failed use leaves the variable failed and its reference gone: two writes in `Data.Value()` (`data/this.cs:364-374`): the item fails the Data it is handed (`content/this.cs:90-100`, `Fail` sets `Error`), and `:371-372` keeps the failure's `Empty` as the value (no look at `Success`).
2. The Data handed is the variable's own: a step's `%doc%` resolves to the stored Data and asks its value door (`source.cs:170-182`); `Held`, `Given`, `Use`, `Settle` do the same on a `Follow` result.
3. The stamp is today's channel: the reader sees the failure because it is on the variable's Data.
4. **Two meanings on one field:** `Error` on a stored Data also means "this variable holds a failure", on purpose (`Settle`'s doc tells a reference that names nothing from "a variable that holds a failure", `data/this.cs:136-138`). A use's failure is written into the field that means the variable is one.

**Root (the same as its):** the carrier of a use's outcome and the holder of the variable are one Data.

## The codeanalyzer's fix, and my question about it

Its fix: NEW internal `Use()` on data beside `Open()`: the item is handed a Data of the use's own; only a success is kept on the variable. `source.cs:182` and `Held` call it. Probed: the step still sees the failure, the variable keeps its file reference, the file back reads; the sweep doesn't move.

**My question:** data already has two doors for "use this value": `Value()` ("THE value door — I am going to use this value", `:356-364`) and `Open()` ("A USE opens the value", `:376-385`). A third, `Use()`, is a second answer to the same question (pattern 12). The reader already has a Data of its own: the step's parameter Data in `source.cs` (`data`, the one the source item is asked through). Could the referenced item answer on that Data (the use's own, so the item convention holds) with the success kept on the variable by `Value()`'s own rebind? To compare with the coder's trace before Ingi.

**Not covered by either, to say to Ingi:** a C# caller that reads `variable.Get(name).Value()` directly still uses the variable's own Data; a signed file read's signature carried onto the use, not the variable (`content/this.cs:102`).

## The no-new-door shape, probed (the codeanalyzer)

Two edits: `Value()`'s rebind keeps only a success (`data/this.cs:371`, `Success &&`); `source.cs:182` asks the variable's item on the step's own Data. Probed: the step sees the failure, the variable keeps its file, the file back reads. The sweep and `plang --test` don't move.

**But it loses half of what Ingi described:** "variables are only materialized on first use, .Value()". With it, a reference read never materializes the variable: a file decodes at every read, an unread json is parsed at every `%x%`. So the requirement has two halves: a successful first use materializes the variable; a failed use leaves it as it was. `Use()` keeps both but is a third door; the no-door shape keeps only the second.

**A shape to probe for both halves:** materializing may be the item's own, as a file's content already keeps its bytes on the item (`content/this.cs:112-117`) and keeps nothing on a failure. If an item keeps what it read (a source its parsed value), a reference read shares the item, so the variable is materialized by its first successful use with no rebind of the variable's Data, and a failure keeps nothing anywhere (pattern 8, the value answers). Sent to the codeanalyzer.

## The item keeping its read, probed (the codeanalyzer): fails

A parse or decode kept on the item hands the next actor the first's context: a source is shared by reference (`source.cs:123`, `Clone() => this`) and what it parses to is born with the asker's context (`source.cs:290-291`, `content/this.cs:94`). Red: `JsonParseContextTests.ATypedRow_TheSystemOpenedFirst_IsTheUsersWhenTheUserReadsIt`. Only the raw bytes are context-free and safe on the item (they already are, `content/this.cs:112-117`). So materializing stays per actor, on the variable's Data: the rebind at `data/this.cs:371-372` stays, guarded by `Success`.

## My own why-chain, read in the code

1. The variable stays failed: `Value()` rebinds to the failure's `Empty` (`data/this.cs:371-372`, no look at `Success`), and the item's `data.Fail` stays on the Data (`content/this.cs:93`).
2. The Data asked is the variable's own: `source.cs:182`, `resolved.Value()`.
3. The failure is written on the Data asked because `Value()` answers an item (`data/this.cs:364`), and the caller learns of a failure only by `Success` on the Data afterwards: the item convention (`item/this.cs:137`) has nowhere else to put it.
4. But an error is an item (`error/this.cs:21`, `class @this : type.item.@this`).
5. **Root, as I read it:** `Value()`'s answer can't be a failure, so a use's failure is written on the holder. If an item answered its failure as its answer (the error item), `Value()` keeps only a success and writes nothing on a failure, through the one door. The cost: every caller that checks `Success` after `Value()` (~22 sites directly, more through Held/Given) reads the answer instead. To probe, not to propose.

The codeanalyzer's last idea (`Follow` answers a Data of the use's own with a reference back to the variable) keeps today's contract but adds a back-reference to `data`: machinery. Neither probed yet.

## `Open()` (91)

`Value()` rests an unread json source (`source.cs:208`) for couriers, and every use that needs content calls `Open()` (9 sites in 6 files). The courier's write goes through `Peek()` (`View.cs:82`), not `Value()`, so `Value()` may need no rest: if it parses, the 9 sites become `Value()` and `Open()` goes. The probe: take out the rest at `source.cs:208`, run the sweep and `plang --test`.

## The coder's 91 probe and 88 trace (226f17b0e, nothing built)

**91, `Value()` parsing an unread json, `Open()` gone (10 sites, not 9: `data/this.Navigation.cs:41` too):** Modules 2 red (1 baseline), Types 3, Wire 1, Data and Generator green, Runtime 1 (88's own), `plang --test` 1 (`/plan/kind-is-type/app/type/json/PassedOnUnread`). Every red traces to one of three couriers that call `Value()` on a value they only pass on: the `%ref%` hop (`source.cs:182`, `text/this.cs:145`, `variable/this.cs:205`), content's own `read.Value()` (`content/this.cs:99`), and text's `Encode` (`text/this.cs:57`), plus tests that use `Value()` to look at the form. PassedOnUnread: `write %cfg% to copy.json` narrows the stored `%cfg%` to a dict through the `%ref%` hop, so the copy is compact.

**88:** the test's hop is `source.cs:182` (a bare `%x%` slot is born a source, `formal/reader.cs:452`). Three reference forms each make the same hop with the same two lines (`source.cs:170-183`, `text/this.cs:135-146`, `variable/this.cs:192-208`); the owner is the variable, so one hop.

**Root shared by 88 and 91, as I read both traces:** the `%ref%` hop opens the variable's stored Data through its value door. For 91 that parses the stored value when the step only passes it on; for 88 it writes the use's failure on the stored value. Both are the hop using the holder as the asker.

**The coder's three constraints:** (1) the failure is the use's own, (2) a success is kept on the variable, per actor, (3) no new member on `data`. With today's members it meets two: (i) the failure moved off after (writes then erases shared state, races a parallel task), (ii) ask the item with the use's Data (no cache: a parse per use), (iii) a member on `data`. It leans (ii). Ingi expects the cache ("I would think it is cached after first successful read"), so (ii) costs what he expects. To the codeanalyzer; then one question to Ingi.

## The codeanalyzer's pick (read only, not probed) and mine

**91:** it agrees the couriers are the root. The `%ref%` hop stays a use; the writer writes what the slot holds without opening it (`Follow`, then `Peek`/`Output`, `data/this.cs:119-123`, the door made for "a pending read stays unread"); text's `Encode` likewise; `content/this.cs:99` is a real use. Then `Open()`, the rest at `source.cs:208` and the 10 `Open()` callers go. The url tests pin the rest and are re-pointed at "a url served json decodes by its Content-Type". Ingi: `write %cfg% to copy.json` "should just be the raw bytes". Agreed by all three.

**88, its pick:** NEW internal `Keep(answer)` on data, "a write, not a read"; the hop asks `resolved.Item!.Value(data)` (the use's Data the asker) and on success `resolved.Keep(answer)`. Its two risks, untested: the kept answer carries the asker's context (`JsonParseContextTests` pins it), and `data.Carry(read)` (`content/this.cs:102`) lands on the use, not the variable.

**Mine:** the hop reaching into the holder's item and then telling the holder to keep is the hop doing the holder's job (pattern 8). The holder answers its own materializing if `Value()` is told who asks: `resolved.Value(data)`. The item is asked with the asker's Data, so a failure is the asker's; a success is kept on the holder, as today. One door, one optional parameter, no `Keep`, no reach into `Item`:

```csharp
// data/this.cs:364, today: public virtual async ValueTask<item> Value()
public virtual async ValueTask<item> Value(@this? asker = null)           // NEW: who asks; none, this Data itself
{
    var use = asker ?? this;
    var answer = await _item.Value(use);                                     // the failure lands on the asker
    if (use.Success && !ReferenceEquals(answer, _item) && _item.Cacheable)  // NEW: only a success is kept
        _item = answer;
    return answer;
}
// source.cs:182, text/this.cs:145, variable/this.cs:205, today: return await resolved.Value();
return await resolved.Value(data);                                           // NEW: one hop, on the variable
```

A change to `data`'s surface (locked): Ingi's. The same two risks as its pick; the probe first.

## `Value(asker)` probed (the codeanalyzer): works, with one line more

88's test green, `JsonParseContextTests` green, the sweep green but the surface golden (`Value` gains a parameter). One hole: what a read brings (a signed file's signature, `content/this.cs:102` `data.Carry(read)`) lands on the asker, not the variable; no test covered it. The holder takes it on a success: `Carry(use)` (`data/this.cs:90`). Its pick: `Value(asker)` + that line, over `Keep`. Mine too. To Ingi: the parameter on `data.Value` (locked).

## Ingi: "objects are responsible for themselves, so there shouldn't be any data as parameter"

`Value(asker)` refused. The same shape is one level down: an item takes `data` (`item/this.cs:141`) and writes its failure on it (`:134-139`, "the blessed surface of data here is Fail alone"). The idea: an item answers its failure (an error is an item), `data.Value()` keeps only a success. Ingi: "feels cleaner, but I feel like there was a reason error wasn't on item". The written reason: couriers read success and error state without opening the package (`object_pattern_formal.md:189`); errors stay in Data (`type-system.md:154`).

The digging, counted (grep, 18 Dec):
- 13 item types override `Value(data)`. 12 of them read `data.Context`: an item is shared by every run (a source in a `.pr`), so it can't hold a context, and the asker's comes in with `data`. Without `data` the item still needs the context passed.
- About 19 `data.Fail` sites in those 13 (source 5, content 3, image 3, text 2, note, directory, dict, list, variable 1 each); `content` alone also `Carry`s.
- About 97 places check `Success`/`Error` within three lines after a `.Value()`, out of about 408 `.Value()` calls; and the generator's slot guards check `Success` after resolving (`Emission/Property/Data/this.cs:155,183,213,238`, `Emission/Action/this.cs:203`).
- 88's bug itself is narrow: only the variable lookup (three copies, plus Fluid's `Memory`) asks the shared stored Data.

## 94 traced: the codeanalyzer's shape, compared with mine

**Mine (before its reply):** the same crux. If `data.Value()` stamps `this`, the variable's own Data is stamped, so the failure must ride the answer and the callers that check `Success` after `.Value()` must read the answer. I counted about 97 and the generator's guards.

**Its shape:** the item door answers its failure (an error is an item) and takes the asker's context, not a Data; `data.Value()` keeps only a success and stamps nothing; the typed ask (`Value<T>`, `data/this.cs:605-607`) is the use and stamps its own slot. The three lookups stay as they are. Its corrections to my count: the generator's guards check a slot at its birth (`__Copy`/`As<T>` declines), before anything is opened, so they don't change; typed `Data<T>.Value()` callers read the slot the typed ask stamps, so they don't change. A floor of about 45 untyped callers, plus some plain-`Data` slots. The ICreate creators (60+ `data.Fail` sites) stamp a per-run slot, never a stored one: out of scope. Carry (`content/this.cs:102`) doesn't fit "an item or an error": it would take the item door answering a Data.

**Its doubts, which I share:** (1) an error item reaching a caller that forgets to check rides on as a value; making `error`'s own doors loud would show it. (2) `Value<T>()` on a stored Data (C# only) still stamps it. (4) a Data born failed answers its error from `Value()`.

**Mine, added:** `answer is error` inside `data.Value()` and the typed ask is a type check (pattern 12); if the item door answers a Data (its Carry fix), `answer.Success` says it without one.

## 94 trial (the codeanalyzer, run 4, loud doors on)

88's pins green: `AFailedUseTests`, `JsonParseContextTests`, the signed-file Carry test (Carry needs one line once the item door answers a Data). The cost: 65 reds, `plang --test` aborted by the loud doors. By cause: about 30 read a failure off `Success` after an untyped `.Value()` (http module readers, path/url reads, variable-read handlers); about 16 lost the error's key, probably the loud doors' noise; 13 pages and goldens read an absent teaching file's failure by `Success`; 6 null dereferences; a few unset-variable reads. Its read: about 35 tests and 25 callers depend on the stamp, and no third way exists besides "callers change" or "the hop asks without stamping" (refused). A second run without the loud doors to get the real count, and `plang --test` to finish.

## 94 trial, run 5 (no loud doors)

63 C# reds (Modules 10 with the baseline, Types 10, Wire 6, Data 5, Generator 1, Runtime 31); `plang --test` 306 of 324 pass, 17 fail. `AFailedUseTests` red: `output.write` writes the error item as a value and succeeds. About 25 reds come from `Rendered()`/`Missed()` (`data/this.cs:160-185`), which read `asked.Error` after `Value()`; about 15 are couriers that write a failure as a value (`output.write`, url/path reads, Wire builder requests). The trial took the error off `data`, so a courier can't see a failure without opening it.

## Ingi, after run 5

- "data must contain error, but wasn't the test about if item could contain error message": the trial was meant to test the item holding its error, not taking it off `data`. Run 5 did both.
- "data does not define the variable, so reading missing file, shouldn't define %doc% as initialized=true". Today it doesn't: a missing file fails at the read (`path/file/this.Operations.cs:53-54`), `%doc%` stays unset. My example to him was wrong. 88 is the file there at the read, gone at the first use, back before the second; today the second use fails because the first use's failure was stamped on `%doc%`'s own Data (`source.cs:182` asks `resolved.Value()`, the item fails `resolved`).

## The trace with Ingi: what `%doc%` holds

- After `read late.txt into %doc%`: a `file` item, a reference with nothing read (`path/file/this.Operations.cs:59-60`, `file/this.cs:4-5`). The `source` is `write out`'s slot, `%doc%` as written.
- First `write out %doc%`: text's Encode asks the slot (`text/this.cs:57`); the source asks `%doc%`'s own Data (`source.cs:182`, memory `Get` hands back the stored Data, `variable/list/this.cs:322`); the file's read fails, it marks `%doc%`'s Data and answers `null` (`content/this.cs:93`); `%doc%`'s Data keeps the `null` in place of the file (`data/this.cs:371-372`).
- Second write: `%doc%` is `null` with the error; nothing is left to read. The root: a failure's empty answer replaced the value.

**Probe (codeanalyzer), `:93` answers `this`:** 88 green; Runtime, Types, Data 0 reds. Modules 6 (one baseline) and Wire 3: an absent teaching file now looks present. The error stays stamped on `%doc%` after the second read succeeds; the test passes only because text is written straight out (`text/this.cs:59-60`).

**The teaching-file reds:** `{% if m.Examples %}` asks `Fluid.cs:277-283`; the read of the absent file fails NotFound, is not thrown (`:281`), and its `null` answer was the nil. Ingi: "it should count on 404 for file not being there".

Decision 95. Probe v2 sent: run 1 `:93` + `Carry` clears the error (and %doc% says success after), run 2 adds `:95`/`:100`, run 3 adds the three Fluid readers answering nil on a 404.

## Probe v2 and v3 (the codeanalyzer)

- **v2, run 1** (`content:93` answers `this`, `Carry` clears, `%doc%` says success after): 88 green; the same 9 reds as before (8 absent teaching file + the baseline).
- **v2, run 2** (+ `:95`, `:100`): the same 9.
- **v2, run 3** (+ the three Fluid readers answer nil on a 404): only the baseline red (`ATeachingFileThatCantBeRead…`: the container runs as root, so a 000 chmod doesn't stop the read; environment only).
- **Its guard trace, matching mine:** `Fluid.cs:277-283`; the absent file's read fails NotFound at `content/this.cs:93`; `:281` only decides throw-or-not; the nil was the `null` answer; a file item answers `IsTruthy()` true (`item/this.cs:630`), and a content item is not a path, so it has no existence truthiness.
- **v3, one door** (`data/this.cs:371` keeps only on `Success`, `Carry` clears, Fluid 404 → nil, content untouched): C# sweep only the baseline red; `plang --test` 324 / 323 pass / 0 fail / 1 skipped, as the baseline. The rule sits where every read passes, once; no item changes.

Decision 95 updated to v3's shape.
