# Compound method names: what each one hides

Sweep for the architect (Ingi's idea, 2026-12-27), on `permission-gate` with `AuthGate` already gone (7d593e80c).
No code changed. Paths are under `PLang/app/`.

## The count

474 compound method names in `PLang/app`, `PLang/Executor.cs` and `PLang.Generators` (parsed, not grepped). Left out:
207 overrides, 116 `IsX`/`HasX`, 56 native calls, 31 .NET's own, 8 explicit interface members.
**Left: 467 declarations, 305 distinct names**, every one judged, in four slices by four readers. The bugs below marked
**run** I reproduced myself with throwaway probe tests (deleted after); **read** ones are not run.

## Bugs, in the order I'd take them

"Past it" marks the `AuthGate` shape: two ways to ask one thing, and they check differently.

| # | What goes wrong | Where | Past it? | How known | Locked |
|---|---|---|---|---|---|
| 1 | **`move <folder> to <folder>, overwrite` deletes the destination tree without asking, a `.data` with its keys included.** `delete <that folder> recursive` answers `PermissionDenied` and keeps the store; the move answers success and the store is gone. Only the source tree is walked and checked | `type/item/path/file/this.Operations.cs:546,574` → `file/filesystem/this.cs:196` (overlay `:163`); `Delete` `:388-409`, the stores check `:464` | yes: `Delete` | **run** | `path` |
| 2 | **A strict image refuses only its first load.** `as image/gif strict` over a png: first read `StrictKindMismatch`, the next read of the same value succeeds | `type/item/image/this.cs:209,220,222` | no (kept before it's checked) | **run** | item |
| 3 | **Cross-scheme copy and move ignore `Overwrite=false`.** `copy 'https://…' to 'a.json'` replaces the file; `move` then deletes the source | `type/item/path/this.Operations.cs:144-152` | yes: `file.CopyTo` refuses | read | `path` |
| 4 | **A waiting permission question reads as a yes one level above `Authorize`.** A path verb hands the question back as a success that exits; these look at `Success` alone. `download` answers the path with nothing written; `code.load` errors instead of waiting; the screen's `Mkdir`; upload content and llm image reads | `module/http/code/Default.cs:182-198,826-884`; `module/code/this.Load.cs:21-23`; `module/screen/type/screen/display/this.cs:47`; `module/llm/code/OpenAi.cs:640-655` | yes: what decision 10 fixed for `Authorize`, one step up | read | no |
| 5 | **`http.request`/`upload`: the size cap acts after the whole body is in memory.** Cap 1,000 bytes, a 5,000,000 byte answer: `ResponseTooLarge`, all 5,000,000 taken first. The slow-sender check then times memory reads | `module/http/code/Default.cs:273,329` | yes: `download` reads in pieces | **run** (cap) | no |
| 6 | **Streaming has no line cap**: a server sending no newline grows memory until the timeout | `module/http/code/Default.cs:677,696,758` | yes: `MaxResponseSize` never reaches it | read | no |
| 7 | **A fraction as an index is truncated.** `ToInt32` of 1.5 is 1, `Clr<int>` refuses it; so `set %list[1.5]%` writes element 1 | `type/item/number/this.cs:224-233` vs `:277,284`; `type/item/list/this.cs:394-421,749,865` | yes | **run** (the two answers); the list: read | `number` |
| 8 | **`text.MaxLength` counts UTF-16 units, `Length` counts characters.** `"😀😀"` has length 2 and `maxlength(2)` cuts it; `maxlength(1)` leaves half a character | `type/item/text/this.cs:350-375` | yes: two counts | **run** | `text` |
| 9 | **The llm cache key leaves out `max_completion_tokens` and `top_p`**: asked at 50 then 4000, the 50-token answer comes back | `module/llm/code/OpenAi.cs:781-799` vs `:201-202` | no | read | no |
| 10 | **`crypto.verify` reads a text digest as base64 only.** The right hex answers `false` with no error; `sha256:<hex>` answers `InvalidHash` | `module/crypto/code/Default.cs:76`; `type/…/hash/this.cs:65` vs `:102-144` | yes: `hash.Create` reads all three | **run** | no |
| 11 | **A url's `exists` and `stat` don't follow redirects** as `read` does; 401/403 is `false` for one and an error for the other | `type/item/path/http/this.cs:235-297,392` | yes: `Send` | read | `path` |
| 12 | **A callback of an http stream that fails tells only the System error channel**, never the asker's, and loses key and status | `module/http/code/Default.cs:656-660` | yes: `Channel.Report` | read | no |
| 13 | **`Exits` and `ShouldExit` disagree about an ask** that came from another plang | `data/this.Result.cs:72,87`; `data/this.cs:468,470,861` | yes | read | `data` |
| 14 | **The token reader formats a date or number with the machine's culture** and parses it as invariant | `type/format/value/reader.cs:92` (its comment says invariant) | yes: the json reader | read | reader |

Smaller, in the slices' detail below: `NaN`/huge numbers throw raw .NET exceptions; `as int128` refuses a whole double
`as long` takes; write verbs don't key IO failures; strict kind on empty bytes has two answers; `as image/svg|heic
strict` can never pass; four `new FromException` drop a carried error's key; `assert does not equal` and `if !=`
disagree; `list`/`dict` call `op.Evaluate` past the one catch.

**What the names told:** most of these are the `AuthGate` shape, a second way to ask one thing. The verbs glued to a
noun sit where the second way was added.

# The bugs in detail, by slice

## Slice: values

Likely real, most serious first.

### 1. A folder move with overwrite deletes the destination tree unasked, stores included (`PerformTransfer`)
- `type/item/path/file/this.Operations.cs:546` → `:574` → `file/filesystem/this.cs:196` `Directory.Delete(to, recursive: true)` (overlay: `overlay/this.cs:163`).
- What differs from `Delete` (`:388-409`): `Delete` walks the doomed tree and asks `Verb.delete` for each entry, and a store entry answers `StoreDenied`. `Transfer` (`:449-494`) walks only the **source** tree. The destination gets one `write` ask on the folder itself. The stores check at `:464` looks only at the source.
- Input: `move 'tmp' to '/B', overwrite`, where `B` is a sub app's folder holding `.data`. Its stores, identity keys included, are deleted, though `delete '/B' recursive` is refused. Moving onto `/` does the same to the app's own `.data`. Outside the root, a `write` permission alone removes a whole tree.

### 2. A waiting question reads as a yes one level above `Authorize` (`MoveTo`, `Write`, `LoadAssemblyAsync`)
Path verbs hand the waiting answer back whole (`Success` true, `Exits` true; `Data<T>.From` keeps it). Callers that look at `Success` alone:
- `module/http/code/Default.cs:182-198` (download): `written.Success` and `moved.Success`, no `Exits`. With no `Hash` and a destination that needs asking, `part.Write` waits, `MoveTo` waits, and `:198` answers `Ok(path)`: the step reports success, nothing is written and the question is lost. With a `Hash`, `:189` compares the digest of a body nobody read, and the mismatch replaces the question.
- `module/code/this.Load.cs:21-23`: `LoadAssemblyAsync` waits, `loaded.Success` passes, and `.Clr<Assembly>()!` runs on the ask. The step errors instead of waiting. Fails closed.
- Same shape, smaller: `module/screen/type/screen/display/this.cs:47` `Mkdir ... is { Success: false }`.
- Precondition: something makes the permission check wait (decision 10 says this is real). The base `MoveTo`, `file.Read` and `FollowRedirect` already check `Exits`.

### 3. Cross-scheme copy and move ignore `Overwrite=false` (the base behind `MoveTo`)
- `path/this.Operations.cs` base `CopyTo` (about `:140-151`) → `destination.WriteBytes`. `file.CopyTo` passes `overwrite` to `File.Copy`, which refuses an existing file.
- Input: `copy 'https://x/a.json' to 'a.json'` with `a.json` present and overwrite not said. The file is silently replaced. `move` does the same, then sends an HTTP DELETE.
- The doc comment calls the option "a no-op, a byte stream has no in-place target". That is false when the destination is a file. `subfolder` is harmlessly ignored.

### 4. `Exists` / `Stat` on a url go past `Send` / `SendWithHops`, so redirects aren't followed
- `path/http/this.cs:250` `Head` calls `_client.SendAsync` itself (auto-redirect is off, `:53`). `:392-396` `Send` → `SendWithHops` → `FollowRedirect` is the route `Bytes`, `Post` and `Delete` take.
- Input: a url answering 301/302. `read` works. `exists` returns an `HttpError` 301 error, and `if %url% exists` is **false** (`AsBooleanAsync`, `:281`).
- Related: `Exists` answers any 4xx as false (`:244`), while `Stat` answers only 404 as absent and errors on 401/403 (`:295-297`): two answers to "is it there".

### 5. A fractional number is truncated by `ToInt32` / `ToInt64` but refused by `Clr<int>` (`RemoveAt`, `SetAt`) LOCKED
- Rule: `number/this.cs:224-233`: "never a silent round/truncate" (`FractionalToInteger`).
- Bypassers: `:277`, `:284` cast straight through. They are used by `list/this.cs:394/419/420/421` (`Insert`/`RemoveAt`/`SetAt`), `:749` `At`, `:834`, `:865-868`; also `math/random.cs:18`, `goal/return.cs:20`, `on/error.cs:160`.
- Input: `%i%` = 1.5 (e.g. `%count% / 2`). `set item at %i% of %list%` overwrites element 1; `get` and `remove` take element 1. No error.
- `remove` at -0.5 (or at -5) isn't "outside the list": `at >= 0` fails at `:878`, so it removes **by value** (`Value` unset).

### 6. `text.MaxLength` counts UTF-16 units while `text.Length` counts codepoints. LOCKED
- `text/this.cs:370-375` against `:350-358`.
- Input: `"😀😀"` has `Length` 2, but `maxlength(2)` cuts it to `"😀..."`. `maxlength(1)` leaves a lone surrogate. `Substring` / `IndexOf` (`:421-424`) are in UTF-16 units too.

### 7. NaN, Infinity or a huge number throws a raw .NET exception on some routes (`AsDecimalLossy`) LOCKED
- `number/this.cs:237`: `(decimal)AsDouble()`, used by `Clr` at `:229`. NaN, ∞ or 1e40 to an int target throws `OverflowException`, while `ToInt32` answers the keyed `NumberNotFinite` (`:281`, `:299`).
- `list.At` / `Insert` with index 3000000000 throws `OverflowException` from `ToInt32`. `SetAt` avoids exactly this by comparing as double (`list/this.cs:864-865`) and answers `IndexOutOfRange`.

### 8. `as int128` / `biginteger` / `uint128` refuses a whole double that `as long` takes (`AsBigInteger`) LOCKED (kind)
- `number/this.cs:248-255` accepts an integral `decimal`, never an integral `double`/`float`. Used by `kind/{int128,uint128,biginteger}/this.cs`. `kind/int` and `kind/long` go through `Clr<>`, which accepts it.
- `IsKind` (`this.Ladder.cs`) says 5.0 **is** a biginteger. Input: double `5.0 as biginteger` gives `NotAnInteger`.

### 9. Write verbs don't key IO failures; their sibling verbs do (`WriteText`, `WriteBytes`) LOCKED
- `file/this.Operations.cs:174-210` and `Append` `:359`: no try/catch. `Bytes`, `Delete`, `Mkdir`, `Pour`, `List` answer `IOError`.
- Input: `write "x" to <a folder>`. A raw `UnauthorizedAccessException` leaves a `Data`-returning member instead of `IOError`. Smaller than the others.


## Slice: module

### Likely real

**1. `http.request` / `http.upload`: MaxResponseSize and the slow-sender guard act only after the whole body is in memory** (`ReadLimitedBytes`, `ParseResponse`)
- Guard: module/http/code/Default.cs:273 `ReadLimitedBytes` (size cap, <1KB/s cut-off), called at :462 and :513.
- What goes past it: `Send`, :329 `await response.Content.LoadIntoBufferAsync(ct)` with no size. Request (:109, `ResponseContentRead` when there is no OnStream) and upload (:229) both take this path.
- Input: a server answers with 1.5 GB. All of it is buffered (the default limit is int.MaxValue), then :462 says ResponseTooLarge at 100 MB. The 4 KB `MaxErrorBodySize` is the same. The slow-sender check times reads from memory, so it never fires. Only the cts timeout bounds the request.
- `download` is not affected (it reads headers first, :142).

**2. Streaming has no line cap** (`StreamLines`, `StreamPlang`, `StreamSSE`)
- module/http/code/Default.cs:677 and :758 `reader.ReadLineAsync` have no bound. `HandleStreaming` (:583) never takes `MaxResponseSize`.
- SSE caps the accumulated `data:` buffer (:709), but its own `ReadLineAsync` (:696) is unbounded too. (StreamSSE is counted with the renames.)
- Input: `on stream call ...` against a server that sends bytes with no newline: memory grows until the cts timeout.

**3. `crypto.verify` reads a text digest differently from every other reader** (`FromBase64`)
- module/crypto/type/hash/this.cs:65 `FromBase64` (base64 only), used at module/crypto/code/Default.cs:76.
- The type's own birth, `Create`/`Digest` (hash/this.cs:102-144), reads hex, base64 and `sha256:<hex>`. Comparison and `download ... Hash` go through it.
- Input: `verify %file% hash "9f86d0...<64 hex>"`. 64 hex characters are valid base64, so they decode to 48 wrong bytes and verify answers **false**, with no error. `"sha256:<hex>"` answers InvalidHash. `%digest% == "<same hex>"` answers true.
- Fails closed (never a false yes). verify.cs:12 documents "a bare base64 string", so base64-only is stated; hex silently being false is not.

**4. An http stream or progress callback reports its failure by its own route** (`RunCallback`)
- module/http/code/Default.cs:659-660 writes `result.Error?.Message` to the **System** actor's error channel.
- Every other callback runner uses `context.Actor.Channel.Report(result)`: module/on/code/Gate.cs:31, module/terminal/type/program/this.Run.cs:186 (`OnLine`), task/run/this.cs:88.
- Input: an OnStream goal fails. The asker's error channel (and what is bound on it) never sees it; the error's key, status and call stack are dropped; a failed write has no last-line fallback (channel/list/this.cs:134-143).
- Also: :656 ignores the answer of `context.Variable.Set`, so a refused set runs the callback with the previous `%chunk%`.

**5. The llm cache key omits two request inputs** (`ComputeCacheKey`)
- module/llm/code/OpenAi.cs:781-796 hashes messages, image *strings*, model, temperature, schema, format.
- The request also sends `max_completion_tokens` (:201) and `top_p` (:202).
- Input: ask with a limit of 50 tokens, then the same question with 4000: the second gets the cached 50-token answer. The same for top_p. An image path whose file changed also hits the old answer.

### Narrower (needs a waiting question, or a design call)

**6. A waiting permission question is not checked for on two of these reads** (`ResolveUploadContent`, `ResolveImage`, `CreateFileContent`)
- The gate's answer for "not yet" is Success with `Exits` (type/item/path/this.Authorize.cs:51), and `Exists`/`Bytes` hand it back.
- module/http/code/Default.cs:826-830 `exists.Success && await exists.ToBooleanAsync()`: no `Exits`. :848 `CreateFileContent` and :884 (the form field copy of it): `!read.Success || value == null`, no `Exits`.
- module/llm/code/OpenAi.cs:640-655 `ResolveImage`: a Success that is not binary falls to "assume base64", so the path string goes to OpenAI as an image and the step goes on.
- Other callers write `!read.Success || read.Exits` (type/item/content/this.cs:149, module/permission/give.cs:54).
- No file content leaks: each read is gated again. What goes wrong is that the question is not handed back. It needs an event on permission.check that asks.
- Outside this slice, same shape: `download` at Default.cs:182-198 checks `written.Success` and `moved.Success` without `Exits`.

**7. `if` and `list where/any` / `dict where` ask an operator differently** (`EvaluateOperator`)
- module/condition/code/Default.cs:42-55 wraps `Operator.Evaluate` and turns ArgumentException, OverflowException and InvalidCastException into `EvaluationError` (400).
- Bypassers: type/item/list/this.cs:821 and type/item/dict/this.cs:503 call `op.Evaluate` bare.
- The same pair of operands gives EvaluationError in `if` and a 500 ServiceError in `list where`. Harmless unless a program handles the key. Which operand pairs actually throw was not traced. The catch belongs inside `Operator`.

**8. `assert` and `if` answer "equal" differently** (`NotEquals`)
- module/assert/code/Default.cs:47 is `Compare(...) == Equal`, so Incomparable means "not equal". data/Operator.cs:213 onward makes Incomparable an error, and reads `x == true` as x's truthiness.
- `assert %dict% does not equal 5` **passes**; `if %dict% != 5` errors. `assert %path% equals true` fails; `if %path% == true` follows existence.
- A nonsense assert passing is the risky side.

**9. LOCKED (data): `Data.Exits` and `ShouldExit` disagree about an ask** (`ShouldExit`)
- module/output/ask.cs:24 says only a **waiting** ask stops. data/this.Result.cs:72-79 `Exits` is type-only: any ask.
- `ShouldExit()` callers: the step loops and actor/permission/this.cs:52. `Exits` callers: the path verbs, type/item/variable/this.cs:239 and :279, data/this.cs:470, content/binary/image.
- An ask that arrived from another plang (`Waiting=false`, the terminal `%!data%` case) flows through the step loop but counts as "exits" at the `Exits` sites. No concrete failing program was traced.


## Slice: types

1. **A strict image refuses only its first load.** LOCKED (app/type). Rows: CheckStrictKind.
   - Wrapper: `Mismatch()` over `CheckStrictKind()`, type/item/image/this.cs:164, called from `Value()` :222.
   - `Value()` stores `_bytes` at :220 BEFORE the check at :222. Next `Value()` skips the block (`_bytes == null` is false, :209) and returns `this` with no check.
   - State: path-backed `as image/gif strict` over png content. First read fails on that Data (StrictKindMismatch). A later read through another Data over the same value (a copy, a fresh parameter Data, after `on error` continue) succeeds with the wrong content; `Bytes` and `Write` serve it.
   - Likely real. LoadSeamTests.cs:78 covers the first read only.

2. **A value read as tokens writes its non-string leaves with `ToString()`, then parses them invariant.** LOCKED (IReader). Rows: value.Reader and item.Reader DateTime / DateTimeOffset / TimeSpan.
   - type/format/value/reader.cs:92 `_value?.ToString()` (the comment says invariant; it is current culture). item/reader.cs:51 hands it the leaf's `Backing` (DateOnly, TimeOnly, DateTimeOffset, TimeSpan, decimal, double).
   - json reader (type/item/kind/json/reader.cs:95-99) gets ISO text; item.Reader over the same value does not. Two answers to one question.
   - (a) A date/time/datetime in a dict read into a text or string member (item/reader.cs:61; reflection/this.cs:264) gives `02/01/2020`, not ISO, even under invariant culture. TimeOnly drops seconds; DateTimeOffset drops the fraction on re-parse (value/reader.cs:68).
   - (b) Under a comma-decimal culture (is-IS): `Double()`/`Float()`/`Decimal()` (value/reader.cs:62-64) on a leaf of another numeric CLR type: 1.5 -> "1,5" -> invariant parse gives 15. `DateTime()` swaps or refuses day and month. No invariant-culture setting found in PLang or PlangConsole.
   - (c) `DateTime()` (value/reader.cs:67) turns a `Z` time into local; json's TryGetDateTime keeps UTC. Only caller: error/serializer/Reader.cs:41.
   - Code is certain; how often a step reaches it is narrow (a dict/value read as another type).

3. **Two answers for "strict kind" on empty bytes.** LOCKED. Rows: ValidateKind, CheckStrictKind.
   - `CheckStrictKind` (image/this.cs:242) passes 0 bytes (null). `ValidateKind` (:275) refuses them.
   - Bypasser: module/variable/set.cs:252 (and :94) calls `ValidateKind` directly.
   - A 0-byte `x.png` read `as image/png strict` passes at load; empty bytes `set ... as image/png strict` are refused. Real, minor.

4. **`as image/svg strict` and `as image/heic strict` can never pass.** Row: ValidateKind.
   - image/this.cs:24,26 declare svg and heic; `Sniff` (this.Parse.cs:28-52) names neither, so ValidateKind answers (false, null) at :276 for real content. Minor.

5. Harmless today, listed for completeness (row: RequireStrictKind): set.cs:336 and image/this.cs:157 write `_requiredKind` onto an image that another variable may share (`set %b% = %a% as image/gif strict`; %a% is stamped even when refused). This breaks "a value never changes". Not observable while the bytes are loaded, since `Value()` never rechecks and every new check overwrites the requirement.

Checked, not a bug: list<record> from a dict throwing `NotTokens` (list/serializer/Reader.cs:63 `RawValue` on item.Reader) is the known limitation pinned by ItemReaderTests.cs:49.


## Slice: rest

### 1. Likely real, edge-triggered: `Exits` and `ShouldExit()` answer "does this stop the goal?" differently (LOCKED: data)
- Full answer: `data/this.Result.cs:87` `ShouldExit()` asks the value first (`IExitsGoal.ShouldExit()`, `IExitsGoal.cs:19`). `module/output/ask.cs:24` answers `Waiting`: only this goal's own waiting ask stops.
- Short answer: `data/this.Result.cs:72` `Exits` looks at the type only, so every `ask` value exits, waiting or not.
- Bypassers that use `Exits` for a stop: `data/this.cs:861` (`Data<T>.Use`), `data/this.cs:468` and `:470` (`Use<TAs>`).
- Input: an ask that arrived from another plang. `module/output/serializer/Reader.cs:28` builds it with `Waiting=false`, and `ask.cs:19-20` says it "flows through the goal that reads it". The step loop lets it through (`ShouldExit` false).
- What goes wrong: an action that reaches it through `Use` returns the ask itself, successful, and never calls `then`. The step silently does nothing and `%!data%` is the ask. In `Data<T>.Use` this needs `Value<T>()` to succeed on an ask. That holds for `T=item`; I did not check `text.Create(Ask)` for other slots.
- Other bare `Exits` users judge I/O, goal or permission results (`type/item/path/this.Authorize.cs:51`, `path/this.Operations.cs:147,161`, `path/file/this.cs:103`, `file/this.Operations.cs:51,191`, `content/this.cs:149`, `binary/this.cs:153`, `image/this.cs:44`, `variable/this.cs:239,279`, `module/permission/give.cs:54`, `store/sqlite/this.cs:114,120`, `http/this.cs:327,374,483`). An arrived ask is unlikely there: harmless in practice.
- One-member fix: `Exits` and `ShouldExit` become one question the value answers.

### 2. Likely real, narrow: the subclass `FromException` does not unwrap a carried error
- Wrapper: `error/this.cs:287` `Error.FromException` returns `AppException.Error` whole.
- `ActionError.cs:20`, `GoalError.cs:20`, `ProgramError.cs:19`, `ServiceError.cs:21` hide it with `new` and only copy `ex.Message` under the caller's key.
- Bypasser: `module/identity/type/identity.cs:146` `ActionError.FromException(ex, "SigningError", 500)` inside `catch (Exception)`.
- Input: any `AppException` raised inside the signing try (a signer that is another's code; I did not trace whether writing the bytes can raise one). It comes out as `SigningError`/500: its own key, status, fix text and causes are lost. This breaks CLAUDE.md "a carried one comes back whole".
- `module/signing/code/Ed25519.cs:44` is the same shape around NSec only: harmless.
- `SettingsError.FromException` (`store/sqlite/this.cs:260,380`) has a `catch (AppException)` before it: harmless.
- The `new` methods for Goal, Program and Service errors have no callers: delete all four and use the base.

### Differences checked, harmless today
- `Data.FromError` (`data/this.Result.cs:97`, `data/this.cs:828`) vs `context.Error` (`actor/context/this.cs:198`): only the latter stamps `error.Context`. An error from `FromError` (`channel/this.cs:192`, `channel/type/stream/this.cs:102,114,122`) answers `NoCallback` until an action records it (`call/this.cs:461` `At` stamps it). Two doors, one should go.
- Channel `WriteAsync`/`ReadAsync`/`AskAsync` (`channel/this.cs:148,177,205`) wrap `Write`/`Read`/`Ask` with `on.*` events and error capture. Bypassers:
  - `module/terminal/type/process/this.cs:236,253`: internal unregistered pipes, the results are checked. A bound `on write`/`on read` never sees them.
  - `actor/permission/this.cs:31`: deliberate (comment at :21-23), catches its own exceptions.
  - `channel/type/stream/this.cs:156`: the fallback prompt write skips the channel's own `on.write`, only when there is no output channel.
- Strict image kind is checked by three routes: `module/variable/set.cs:94` and `:252` call `ValidateKind` directly; `set.cs:337` and `type/item/image/this.cs:158,222` go through `CheckStrictKind`. They differ on empty bytes (`image:242` passes, `image:275` mismatches), with three error classes under one key. Low.
- `data.ToBoolean()` (sync, no read) vs `ToBooleanAsync()`: the sync callers hold evaluator bools only (`list/this.cs:805,1013`, `dict/this.cs:505`, `Operator.cs:123,142`).
- `item.EnumerateItems` called past `Data.EnumerateItems` (`Fluid.cs:97,395`, `OpenAi.cs:914`, `throw.cs:89`): the values are already opened or are sequences.


# Another object's job, by the object that should own it

## Slice: values

**path**
- `WithExtension` (`this.Derivation.cs:34`): only tests call it. `InFolder` (`:46`): nothing calls it. Both are dead production members. LOCKED, so removal needs a yes.
- `AskedByOs` (`this.Authorize.cs:82`): a question about the running call/goal. It belongs on the call or goal (`context.call.Goal.IsOs`). Both callers (Authorize, terminal program) would ask it there.
- `MapStatus` (`http/this.cs:518`): `type/item/status` is the object. It is also a second answer: `read <url>` 404 gives key `NotFound`, `http.request` 404 gives `HttpError` (`module/http/code/Default.cs:530`, `failure.cs`).
- `NetworkError` (`:540`): `read <url>` answers `NetworkError` 503; the http module answers the same failure as `HttpError` / `Timeout` (`failure.cs:17-23`). One owner should make it.

**number**
- `WiderInteger`, `LadderIndex`, `MaxMagnitude`, `NarrowStrict` (`this.Ladder.cs`): the Ladder / Level's job (`Ladder.Of(kind)`, `Ladder.Wider`, `level.Strict`).
- `CategoryOf` (`:15`): a string switch over kind names. The kind should answer its category.
- `TryIntegerValue` (`this.Equality.cs:136`): "is it whole". `IsKind` rewrites the same switch inline. Use one member.
- `ExactEquals` (`:109`) and `TryParse` (`this.Parse.cs:47`): no production caller (tests only, for `ExactEquals`).
- `ToDouble` (`this.cs:303`) is `AsDouble` again. `ToBigInteger` (`:308`) is `AsBigInteger` again with no caller. LOCKED

**dict**
- `PathSegments` (`this.cs:254`): a hand-written path scan, against "a reference has one definition" (`variable.parser`). No production caller of `Get<T>(path)` passes a dotted or indexed path, so delete the split. As it stands, `Get<T>(key)` splits a key holding `.` and `Get(key)` doesn't.

**list**
- `OrderOf` (`this.cs:447`): ordering two Data, nulls last, belongs on Data's compare.
- `SortAsync` (`:470`): a generic stable merge sort, a stray helper (also `Async`).
- `ReadOnlyElement` (`:657`): a question about a CLR type, belongs with the CLR conversion.

**binary, bool, choice, datetime, duration, text: `AreEqual(object)`**
- A second answer beside `Equals`. Outside `Equals`/`Order` only `text.AreEqual` has callers (`type/this.cs:801`, `on/error.cs:147`, `choice:142`). Fold into `Equals`. LOCKED for bool, datetime, duration, text.
- Harmless differences: `bool`/`datetime`/`duration` `AreEqual` accept the raw CLR value and `Equals(object)` doesn't.
- `choice.Equals` accepts a text but hashes by the enum, so the hash contract is broken and equality is one-way. No mixed-key set found, so harmless today.

**text**
- `StartsWith` / `EndsWith` (`this.cs:417-420`): the `startswith`/`endswith` operators (`data/Operator.cs:130-134`) lower both sides to string and go past them. Same OrdinalIgnoreCase rule, so harmless. The operator could ask the text.


## Slice: module

**cdp (browser)**
- `FirstPage` x2 (module/browser/type/browser/headless/this.cs:83, screen/this.cs:205): identical copies. One `cdp.FirstPage()` / `cdp.page.first`.

**type / image**
- `TryInstantiateValidator` (module/variable/set.cs:357): builds a throwaway value by reflection to ask a static question. The strict-kind check is written twice (:88-101 build, :246-260 run). It belongs on `type` (`type.Mismatch(value)`). A constructor that doesn't fit returns null and the check is skipped silently: at run only text and binary are unwrapped (:235-236), so a base64 value may skip it (not verified; a later strict check may catch it).

**on.code.Gate / the call**
- `OnLine` (terminal/type/program/this.Run.cs:182): a second "run a callback with %!data%" beside `Gate.Call`. It writes `!data` into actor memory (Gate pushes a frame) and takes no gate. Not gating looks right (inside a Gate callback it would deadlock); the binding should be one member.

**type.list**
- `PlangFormat` (terminal/type/process/this.cs:320): second accessor beside `context.App.type.list.Plang`.
- `NameOf` (list/type/query/this.cs:33): `new`-hides `item.NameOf(Type)` to answer a different name (the clause's word). Call it `Word`/`Clause`.

**llm message / tool / response**
- `CloneMessages` (OpenAi.cs:951) -> `message.Copy()`. All five properties are copied today.
- `ToApiMessages` (:548) -> the message writes itself.
- `ToolsOf`, `BuildParamSchema` (:935, :745) -> tool. `ParseToolCalls` (:805) -> `tool.call`. `RestoreFromCache`, local `AsText` (:838, :859) -> a cache-entry type; `AsText` is a hand-made "letters of this value".
- `SetProp` (:878): a middleman over `data.Properties[name] = value`. Delete.

**http response**
- `ReadErrorResponse`, `BuildProperties` (Default.cs:500, :542) -> a response type.

**signing keys**
- `GenerateKeyPair` x2 (signing/code/Ed25519.cs:22, IKey.cs:12): returns a tuple; should answer Data. Name: `Pair`.

**window / browser screen**
- `PagePlace` (screen/display/code/Display.cs:353): the window's own `Frame` when visible.
- `AddressOf` (browser/screen/this.cs:160): an `Address` birth.

**No runtime code for tests**
- `GetOrDefault` (module/code/this.cs:157): only NamedProviderRegistryTests calls it. Delete.
- `RemoveAsync` x2 (cache/ICache.cs:11, Memory.cs:35): only AnAppsCacheTests. Delete (LOCKED: reached through app.Cache).
- Also `CreateFileContent` (counted in Bugs) is `internal` for a test, has an unused `app` parameter, and is copied again at Default.cs:882-889.


## Slice: types

**The value's `Equals`** (second answer)
- `AreEqual`: type/item/date/this.cs:86, time/this.cs:86, guid/this.cs:96, tag/this.cs:77, null/this.cs:80. LOCKED. No production caller found for these five (only null's has tests, NullWrapperTests.cs:45). They also differ from `Equals` by taking raw CLR values. Delete ("no runtime code for tests").

**View**
- `Tagged.PropertiesFor(type, view)`, type/item/kind/reflection/Tagged.cs:25 -> the view already decides Shows/Tagged/Masks: `view.Member(type)`.

**list**
- `signature.ContractStrings()`, type/item/signature/this.Wire.cs:53 -> second answer to `list.Words(context)` (list/this.cs:772). It uses `ToString()` where Words asks Letters. Harmless: identity.cs:90 already stores words.

**binary / base64**
- `signature.SafeBase64`, this.Wire.cs:62 -> stray helper; base64 text to bytes is the base64 type's.

**code.language**
- `code.DetectLanguage`, type/code/this.Parse.cs:17 -> one caller (`Resolve`); it is the code kind's / language's.

**type / schema**
- `whole.MayHaveFields(type)`, type/schema/whole/this.cs:334 (with `HasFields` :330, and `make.IsAny` make/this.cs:343) -> the schema's own questions.

**input**
- `WriteStamp`, type/item/input/this.cs:46 -> the base's `Write` opens and closes the object, variants write their members; no helper.

Notes (rows counted fine):
- IReader/IWriter `TimeSpan` has no production caller beyond forwarding (LOCKED, dead surface).
- json/writer.cs doc on `Value` promises a Data record; the switch has no Data case.


## Slice: rest

**item / image (kind check)**: `ValidateKind`, `RequireStrictKind`, `CheckStrictKind` (`data/IKindValidatable.cs:26`, `IStrictKindEnforcer.cs:22,30`). One member on the value answering the error (image's private `Mismatch`). `set.cs:76-102,246-260,333-343` and `TryInstantiateValidator` (building a throwaway image by reflection) collapse into it. The two interfaces sit in `app/data` (LOCKED).

**type**
- `LiteralType`, `TypeName`, `TypeKind` (`goal/step/action/formal/reader.cs:449,506,507`): splitting the face `list<path>` is the inverse of `type.Face` (`type/this.cs:98`) and belongs to type (LOCKED). The only `<` splitter in the code. `LiteralType` is the literal's own (`literal.Type`).
- `KindsOffered` (`goal/step/pick/list/this.cs:692`): what a type offers as kind is type's (`type.Offers`).

**action / variable**: `ReadsData` (`goal/step/action/list/this.Route.cs:48`): `action.Reads("!data")`.

**path**: `AdjustPathToOs` (`Utils/PathExtension.cs:11`, a string extension used only by path's validate). `PathHelper.*` is the one deliberate bridge to System.IO.Path, no bypassers (PLNG002): fine.

**module**: `StringDistance.OrderBySimilarity` (one caller, `action/this.Validate.cs:26`): `module.Similar(name)` (LOCKED: registry).

**actor.channel**: `app.WireConsoleChannels` (`this.cs:397`) is a static middleman over `actor.Channel.Wire` (callers `Executor.cs:54,55` and tests) (LOCKED: app member).

**text**: `IGrep.Grep/GrepCount(Data, …)` takes a Data built around a text only to `ToString` it (`data/code/Default.cs:18,45`; callers `text/this.cs:384,398`).

**test only (CLAUDE.md "No runtime code for tests")**: `Data.Diff` with `SerializeForComparison`, `CompareElements`, `CompareObjects`, `CompareArrays` (`data/this.Diff.cs:35-230`): no production caller, only `DataDiffTests` (LOCKED: data).

**dead, delete**
- `Data.ToError<T>` (`data/this.Result.cs:103`, LOCKED)
- `context.GetOrCreate` and its `_wrapperCache` (`actor/context/this.cs:290`)
- `PathExtension.RemoveExtension` (`Utils/PathExtension.cs:44`)
- `error.WriteSpecific` (`error/this.cs:144`, no override anywhere)
- Generator `EquatableArray.AsArray`, `ToEquatableArray` (`PLang.Generators/EquatableArray.cs:28,67`)

**second names, one answer**: `Data.Uninitialized` = `NotFound` (`data/this.cs:561`, LOCKED). `IBooleanResolvable` is implemented only by `item` and never tested for: drop the interface.


# Plain renames

## Slice: values

- type/item/content/this.cs:156 `ContentText` -> `Text`
- type/item/dict/this.cs:531 `AreEqual` -> private `Equal` (only `Order` calls it) LOCKED
- type/item/list/this.cs:232 `AddRaw` -> `Add`
- type/item/list/this.cs:425 `RemoveAt(int)` -> `Remove`
- type/item/list/this.cs:421, :501 `SetAt` -> `Set`
- type/item/number/this.Arithmetic.cs `BigOp` / `DecimalOp` / `DoubleOp` -> `Big` / `Decimal` / `Double`
- same `DoOp` -> `Op`; `DoDivide`, `DivDouble`, `DivDecimal` -> one `Divide`; `DoIntDivide` -> `Quotient`; `DoPower` -> `Power`
- same `EnsureExponentInRange` -> `Bound`
- same:33 `IntDivide` -> `Quotient` LOCKED
- type/item/number/this.Unary.cs `DoAbs` / `DoFloor` / `DoCeiling` / `DoSqrt` / `DoRound` -> fold into `Abs` / `Floor` / `Ceiling` / `Sqrt` / `Round`
- type/item/path/file/this.Validate.cs:29 `ValidatePath` -> `Absolute` (it validates nothing) LOCKED
- type/item/path/http/this.cs:440 `FollowRedirect` -> `Redirect`
- type/item/path/scheme/this.cs:29 `ParseScheme` -> `scheme.Of`. `file/this.cs:132` uses a looser `Contains("://")` for the same question (harmless).
- type/item/path/this.Derivation.cs:27 `WithName` -> `Sibling` LOCKED
- type/item/text/this.cs:362-363 `ToUpper` / `ToLower` -> `Upper` / `Lower` (plang-visible) LOCKED
- type/item/text/this.cs:394 `GrepCount` -> `grep.count` LOCKED
- type/item/text/writer.cs:131-135 `BeginArray` / `EndArray` / `BeginObject` / `EndObject` -> `Array` / `Object` scopes. `IWriter`-wide, mirrors Utf8JsonWriter, low value. LOCKED

Also, for rows placed above: `LoadAssemblyAsync` -> `Assembly`; `MoveTo` -> `Move`; `WriteText` / `WriteBytes` -> `Write(text)` / `Write(binary)` (they take CLR primitives); `SendWithHops` -> `Send`; `PerformTransfer` -> part of `Transfer`; `SortAsync` -> `Sort`. All path verbs are LOCKED.


## Slice: module

- module/ICodeGenerated.cs:45 SnapshotParams -> Params (LOCKED: module registry)
- module/build/code/Default.cs:184, IBuilder.cs:15 GoalsSave -> Save (goals)
- module/build/code/Default.cs:243, IBuilder.cs:20 AppSave -> App
- module/build/code/Default.cs:59 MatchesPattern -> inline
- module/cache/ICache.cs:9, Memory.cs:22 GetAsync -> Get (LOCKED: app.Cache)
- module/cache/ICache.cs:10, Memory.cs:28 SetAsync -> Set (LOCKED)
- module/cache/ICache.cs:17, Memory.cs:42 TryAddAsync -> Add (LOCKED)
- module/code/this.cs:169, :276 SetDefault -> Choose (LOCKED: app.Code)
- module/condition/code/Default.cs:60 EvaluationError -> Unevaluated
- module/http/code/Default.cs:902 ToSystemMethod -> System
- module/http/code/Default.cs:663 DetectStreamFormat -> Format
- module/http/code/Default.cs:858 CreateBase64Content -> Base64
- module/http/code/Default.cs:583 HandleStreaming -> Stream (unused `app` parameter)
- module/http/code/Default.cs:685 StreamSSE -> Events
- module/http/code/Default.cs:737 StreamBytes -> Bytes
- module/llm/code/OpenAi.cs:40 PriceFor -> Price
- module/llm/code/OpenAi.cs:672 BuildFormatInstruction -> Instruction
- module/llm/code/OpenAi.cs:681 ExtractResponse -> Block
- module/screen/.../display/code/Display.cs:287 ButtonOf -> Code
- module/screen/.../display/code/Panels.cs:73 OnCopy -> OverCopy (reads as an event handler)
- module/screen/.../display/code/Client.cs:78 ServerId -> Next
- module/screen/.../display/code/Font.cs:104, :110, :142 AdvanceOf, GlyphIndex, GlyphData -> glyph.Advance, glyph, glyph.Data
- module/screen/.../window/code/Window.cs:475 OpenClipboardRetry -> Open
- module/terminal/code/child/this.cs:29 WaitForExitAsync -> Exit
- module/terminal/type/process/this.cs:196 ReadMessages -> Messages
- ById x2 (screen/display/code/window/list/this.cs:54, window/type/window/list/this.cs:36) -> an indexer `[id]`

(StreamSSE is listed here and mentioned under bug 2; it is counted once, as a rename.)


## Slice: types
- type/item/serializer/json.cs:185 ObjectLeaf -> Dict
- type/item/serializer/json.cs:195 ArrayLeaf -> List
- type/item/serializer/json.cs:228 TextLeaf -> Text
- type/item/signature/this.Wire.cs:27 ToSigningBytes -> Signed
- type/item/this.cs:311 EnumerateItems -> Each (LOCKED)
- type/item/this.cs:546 IdentityOf -> Identity
- type/item/this.cs:566 NameOf(type) -> Called (differs in question from the Registry one)
- type/item/this.cs:572 NameOf(assembly, namespace) -> Called
- type/item/this.cs:578 NamespaceOf -> Space
- type/item/this.cs:583 FamilyOf -> Family
- type/item/this.cs:631 NoField -> Unknown
- type/item/this.cs:765 AsBooleanAsync -> Truthy (LOCKED, Async suffix)
- type/list/Registry.cs:417 NameOf(type) -> Claim ("is it a type of its own, under what name")
- type/list/Registry.cs:420 NameOf(type, family) -> Claim
- type/list/Registry.cs:440 FamilyName -> Family
- type/list/this.cs:288 ContainerFamily -> Container
- type/list/this.cs:337 PlangName -> Name
- type/reader/this.cs:105 TypeOf -> Type (LOCKED)
- type/schema/make/this.cs:347 AsSent -> Sent
- type/this.cs:148 BornKind -> Bare (LOCKED)
- type/this.cs:202 SameShape -> Same, overload (LOCKED)
- type/this.cs:886 OwnDescription -> Own.Description (LOCKED)
- type/this.cs:888 OwnExample -> Own.Example (LOCKED)


## Slice: rest
- `data/IBooleanResolvable.cs:21` AsBooleanAsync -> Truthy (LOCKED: item virtual)
- `data/this.cs:673,682` ToBoolean / ToBooleanAsync -> Truthy (LOCKED)
- `data/this.cs:412,485` SetValue / SetValueDirect -> Set / hold (LOCKED)
- `data/this.cs:528` EnumerateItems -> Items (LOCKED)
- `data/this.cs:745` BuildPath -> Path (private)
- `data/Wire.cs:67,74` ReadBuffered / ReadCore -> Read (LOCKED)
- `channel/this.cs:205` AskAsync -> Ask, beside Write/Read pairs that need one name each (LOCKED)
- `channel/this.cs:139` WriteText -> Write(text) (LOCKED)
- `channel/this.cs:270` ResolveEncoding -> Encoding (LOCKED)
- `channel/type/goal/this.cs:119` InvokeGoal -> Run
- `goal/setup/this.cs:36` DiscoverAsync -> Discover
- `this.cs:315` RequestShutdown -> Shutdown (LOCKED)
- `test/Coverage.cs:69,75,86,108` RecordModuleAction / RecordBranch / RecordBranchLabel / RecordBranchChain -> action.Add / branch.Add / branch.label.Add / branch.chain.Add
- `store/this.cs:45`, `store/sqlite/this.cs:194,312` GetAll -> All
- `actor/context/this.cs:90,95` PushCancellation / PopCancellation -> cancellation.Push / Pop
- `actor/context/this.cs:275` GetModuleStatic -> Static (used by generated code)
- `call/this.cs:398,408` GetItem / SetItem -> Item / Item.Set (LOCKED: call memory)
- `goal/step/pick/list/this.cs:537` YesNo -> Used
- `PLang.Generators/this.cs:67` SanitizeHintName -> Hint

