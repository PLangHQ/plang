# two-answers — code review: PASS (at 54bbe1310)

Bench left out, Ingi 2026-12-28 (as the architect passed it on). The review's first part was written at 146a4d986; "The last three commits" below closes it, and its open items with it.

Patterns: one question, one answer, on the element (12); one concept, one name. No blocking finding.

## Locked core: non-private, non-override members added

| Member | Where | Ingi's yes |
|---|---|---|
| `path.Append(file.Append, context)` replaces `Append(string, context)` (abstract; file and url override) | `type/item/path/this.Operations.cs` | decision 5 |
| `internal Use(data, then, ct)` | `channel/type/file/this.cs` | decision 6 |
| action `file.append { Path, Value, Prefix, Postfix }` | `module/file/append.cs` | the plan; `Prefix`/`Postfix` Ingi, 2026-12-28 |

Nothing else: the rest of the added members in locked folders are private or overrides.

## Behaviour (caused here, none blocking)

1. **`Take` stops at the first entry it can't take** (`path/file/filesystem/this.cs`, `Take`). The `try` wraps the loop. Run: one file added during the copy left `/f` and `/link` behind too, though both were copied and unchanged. Nothing is lost, but the `.part` holds far more than the error says ("something came to where it was"), and the same happens to the half copy when a copy fails. Fix: `try` inside the loop, remember that something stayed.
2. **A file written to after it was copied is deleted** (by reading). The list is by name, so a log that grows during a move to another disk loses what came after its copy. `mv` does the same. A choice to record, or compare size and time before the delete.
3. **An answer that drops mid-body now has key `IOError` (500), was `HttpError`** (both run; the old one by putting the buffering back). `failure.cs` documents `IOError` for a broken stream, so it may be right; a program's `on error` on `HttpError` no longer catches it.
4. **`append line` to a `.jsonl` leaves blank lines** (run: the record ends itself, then the postfix). The reader skips them. The teaching covers plain `append` to `.jsonl`, not `append line`. To `json-append`, whose decision 6 is about the same break.
5. **`crypto.verify` with no digest names no variable** (run): the cause reads `%% is no digest`. `module/crypto/code/Default.cs:62-67`.
6. **The stream overflow says `0MB` for a size under 1 MB** (by reading, `http/code/Default.cs`, `StreamSSE`). `TooLarge` beside it already writes a size properly.

## Shape (none blocking)

7. **A second word for a named thing** (Ingi's rule today):
   - `file.Append.Added(...)` (`module/file/append.cs:150`): it is the append's text. `Text`.
   - the screen window's local `Add(file, line)` calls `file.Append`: `Append`.
   - http path `Taken(resp)`: the `Answer` of a write.
   - `Written(rest)` in the filesystem is `Relative(rest).Raw`; `Written` already means other things on a hash and a place.
   - `OpenAi.cs:64` `__m` (older): `model`.
8. **Second answer** (`type/item/image/this.cs`): `Mismatch(bytes)` now states the condition `CheckStrictKind()` states. One `Check(bytes)` that both use.
9. **The screen's error record is encoded twice over** (`screen/window/this.cs`, `Kept`). `append` now writes in the file's format, so `file.Append(Value = value)` replaces the `kind.Encode`, the stream and the bytes (about 8 lines, and the `json`-unrelated `kind` local).
10. **Older smells in touched files, small:**
    - `image/this.cs`: docs name a `BytesAsync` that doesn't exist (lines 64, 69-73, 241); a second `<summary>` sits loose above `Path`'s (104-107).
    - `crypto/code/Default.cs:64`: `written?.ToString()` takes a value's text by `ToString`.
    - `list/this.cs:522`: missing space after the comma on the changed line.

`append`'s `.json` refusal is a test on the kind's name (`this.Operations.cs`, `Append`). It is decision 7's temporary answer, and `json-append` replaces it.

## Tests seen red

Each mutation was announced and reverted; nothing committed.

| Broken on purpose | Red |
|---|---|
| `.json` refusal | AppendTests, 3 |
| `top_p`/token limit out of the cache key | QueryCacheTests, 2 |
| stream line limit, plain body buffered whole, callback and overflow errors on the system channel | StoppedAtTheLimitTests, 5 |
| `ToInt32` cuts a fraction | FractionIndexTests, 3 |
| hex digest not read | DefaultCryptoProviderTests, 3; HashTypeTests, 1 |
| image keeps refused bytes | LazyPathHandleTests, 1 |
| HEAD doesn't follow a redirect | HttpPathRedirectTests, 3 |
| `maxlength` cuts UTF-16 units | VariableCodeTests, 1 |
| `Take` is a recursive delete | MoveToAnotherDiskTests, 4 |

Not covered: the two lines in the overlay's `Move` (I found no test that names it; not mutated), and decision 8 (the slow rule's removal would take a 30 s test).

## The last three commits (up to 54bbe1310)

`kept` (`targetPart` now) is read: the list is made by the disk right before the old folder is renamed aside (`Entries`), each entry covered by the folder's own yes, and an app's store in it stops the move before anything changes. `Tree` doesn't go into a link. Findings 1, 5, 6, 7, 8, 9 and 10 are fixed. No new non-private member.

Seen red, each announced and reverted:

| Broken on purpose | Red |
|---|---|
| the old target deleted recursively | MoveOverAFolderTests, 1 |
| one entry that can't go stops the rest | MoveToAnotherDiskTests, 3 |
| verify takes the hash's text by `ToString` | SensitiveHashTests, 1 (a secret) |

New, neither blocking (to the backlog):
- `crypto.verify` with a written-out text that is no digest says `%Hash% is no digest` (run): the slot's name reads as a variable the program doesn't have.
- In the inner `catch` of the move to another disk, the rename of the half copy (`Directory.Move(target, into[targetPart])`) can itself throw and then hides why the move failed (by reading).

## Backlog (not caused here)

- Parallel appends lose records: run, 200 appends left 100 to 142 lines. Known, `json-append` (decision 10).
- A number, dict or list can't be saved or appended to `.log`, `.dat` or a file with no extension, and text to a file with no extension fails with "nothing writes null content" (run). `append %count% to app.log` is a likely step.
- A url redirect rebuilds the body as `ByteArrayContent`, and `Sign` only signs `StringContent`, so the second hop's signature doesn't cover the body (`path/http/this.cs`, by reading). For security.
- `ComputeCacheKey` is verb+noun with eight loose arguments.
- A url read has no size limit.
