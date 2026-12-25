# codeanalyzer v15 — ba2ccff8a, 17f23e1fc (decisions 96–100): FAIL

Probes and mutations ran with no key in the environment, and are reverted and deleted.

## Findings

### 1. A module option takes a value that failed to read (99 not met) — run

`PLang/app/type/item/setting/module/this.cs:36` → `setting/this.cs:260-265` (`Write` does `await data.Value();` and
never asks whether it failed).

```
set %!http.setting.unsigned% = true        -> ok, holds true
set %!http.setting.unsigned% = %got%       -> ok, holds /bad.json      (%got% a file that isn't json)
http.request                               -> MaterializeFailed: failed to read %% as item/json
```

- Same for `timeout`, for `%!app.module["http"].setting.unsigned%`, and for a replayed message:
  `set %!http.setting.unsigned% = %got%` answers ok, then every request stops with `NonceReplay`.
- The write says ok, the good value is gone, and the error shows up at a later step.
- `%!app.test.list%` is a third place (`test/list/this.cs:88`): `ServiceError: InvalidCastException: Unable to cast
  object of type 'app.type.item.null.this' to 'app.type.item.list.this'`.
- Both are as on runtime2 (read). `%!llm.setting.cache%`, `%!http.request.setting.timeout%`, a whole setting and the
  headers answer the read's error (run).

**One door:** `setting.Write` is where an option is stored from `Set`. If it answers the failure (returns a Data) and
`module.Set` returns that, module options are closed. `With` and the whole-setting `Set` need their own check as long as
they read before it.

### 2. A template file of plain bytes, unread, is still saved as words (98 "read or not") — run

`PLang/app/type/item/content/this.cs:164` (`Type.Template == null`).

```
file.read(Path="photo.bin", Template="plang"), then file.save(Path="copy.txt")
  unread:            5B31322062797465735D      "[12 bytes]"
  read first:        FFD8FFE000104A46225C0AFE  the bytes
  to a url, either:  the bytes
```

Removing the condition turns no test red (mutation). Check what it protects before dropping it: a template file of an
extension no type declares is bytes here too.

### 3. Unread json saved to a url is read and written again — run; older than these commits

```
in.json / the answer:  { "b" : 1.50,\n   "a":[ 1,2 ] }\n
to a file:             as it came
to a url:              {"b":1.5,"a":[1,2]}
```

`path/http/this.cs` `Save` calls `value.Value()` before it encodes; runtime2 has the same order (read, not run). Its doc
comment says "content not yet read, its characters as they are", which isn't so. Architect's call whether it goes now.

## The five questions

1. **One member for "bytes and nothing more"?** No. `source.Plain` asks `Type.ClrType == binary`, `content.Plain` asks
   `format.Owner` is none or binary. `list/this.cs:157` and `kind.type(context)` also take "no owner" as binary, but
   the latter needs a context and `Plain` has none. A shared member would be an addition to `kind` or `item` (locked).
2. **Is `Plain` asked more than once?** Once per save. But a base64 `source` is decoded twice: `Open` reads it, then
   `Plain` decodes again. 30 MB: 60–64 MB allocated, ~430 ms; a byte source 0.1 MB. By reading, what `Open` kept in
   `_read` is also never handed on, so a later write in that context would find it (same bytes for binary). Not blocking.
3. **Does judging look through the bytes?** No: a look's `Bytes` is empty (`View.cs:217`). 30 MB file: unread 31.9 MB
   (the read itself), read 0.9 MB, byte source 0.1 MB. The bench has no file-saving part.
4. **One door for "did it fail"?** See finding 1. There are three checks and two places without one.
5. **Unread json as it came?** To a file yes, from a file and from an http answer. To a url no (finding 3).

## Mutations

| Removed | Result |
|---|---|
| check in `setting/action/this.cs:54` | 2 red |
| check in `setting/this.cs:239` (whole setting) | 2 red |
| check in `setting/this.cs:217` (`With`, one option) | **0 red** |
| `!HasVariable` in `source.Plain` | **0 red** |
| `Type.Template == null` in `content.Plain` | **0 red** |
| `Plain` asked before the judging, as it was | 0 red (bytes hold no secret) |

## Sweep

At 1e6ebfe47, fresh build: C# 7,571 tests, 1 red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, the
long-standing one); `plang --test` 338 pass, 0 fail. The row is in `Tools/Bench/record.md`; it ran at load 12.95, so
its times (sweep 84.4 s, ptest 5.1 s) compare with nothing. No birth, request or build part.

## The rest

- `Lowered` as it is now is fine: the slot as stored, no context needed. Its dict and list cases are tested.
- The two surface lines are the approved overrides (100).

### Verdict: NEEDS WORK
Plain bytes and the dict member are right. A setting write still accepts a failed value through a module option, and a
template file of bytes is still saved as words when unread.
