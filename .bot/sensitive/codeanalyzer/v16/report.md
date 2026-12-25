# codeanalyzer v16 — 36d73e741 (decisions 101, 102): FAIL, one line

Probes and mutations ran with no key in the environment, and are reverted and deleted.

## Finding

### 1. `set … as <type>` never hands `Judged` the value that failed — run; the line is as on runtime2

`PLang/app/module/variable/set.cs:237` (`if (unread) converted = await value.Value();`) reads and never asks whether it
failed. What reaches `Judged` is a new, successful Data holding the empty answer.

`%got%` a file that isn't json, or a replayed message:

```
set %!http.setting.unsigned% = true
set %!http.setting.unsigned% = %got% as bool          -> ok, holds null; the request goes out
set %!http.setting.timeout% = %got% as number         -> ok, holds null
set %!app.note% = %got% as text                       -> ok, holds null
set %!http.request.setting.defaultheaders% = %got% as dict  -> ServiceError: NullReferenceException
set %!app.test.list% = %got% as list                  -> ServiceError: InvalidCastException
set %!llm.setting.cache% = %got% as text              -> CreateItemDeclined "holds a text"
set %x% = %got% as text                               -> ok, holds null
```

The first is silent: a good value is replaced by nothing and every later request uses the default. 101's "every such
write passes there" holds, but not with the value the step gave.

**Fix, tried:** `if (!value.Success) return value;` after line 237. Every row above then answers `MaterializeFailed` /
`NonceReplay`, the plain variable too, and `unsigned` stays `true`. It needs a row with `Type=` in the matrix.

## Your three questions

1. **A write into a setting that doesn't pass `Judged`?**
   - Command line: closed. `start`'s `Write` hands a Data to `variable.Set` on `%!app.…%`, and a line's values are
     typed text or json, so none can fail to read.
   - `setting.save`: writes no value. It takes a setting and saves what it holds.
   - `list.add` / `set` / `remove` / `reverse`: these don't pass it (`Change` → `Replace` → `Rebind`). Run:
     `add %got% to %!build.setting.files%` and to `%!debug.setting.variables%` answers ok and holds the file's path,
     which nothing has read, so there is no failure to answer. A secret added this way was accepted under 94. Not a finding.
   - `set … as` passes it with the wrong Data (finding 1).
2. **Something that should stay unread?** No setting: a setting read its value before this too. A running task isn't
   waited for (`task` has no `Value` of its own; by reading). What changes is a `!` name that is no setting:
   `set %!app.note% = %got%` now holds the content, not the unread file (`!path` still answers), so a large file is read
   whole and a url is fetched at the write. I see no step that wants otherwise.
3. **The v15 cases without the three checks?** Yes, each answers the read's error: module options, whole settings,
   `%!app.test.list%`, a replayed message (the matrix in `SensitiveSettingWriteTests`). The template file of bytes is
   its bytes, unread and read (`ATemplate`).

## Mutations

| Removed | Result |
|---|---|
| `await judged.Value();` (`variable/code/this.cs:89`) | 12 red of 37 |

## The rest

- 3 of v15 stays as it was (102). The new comment on `Save` says what it does, and `SavedToAUrlTests` pins that a secret
  inside and a replayed message send nothing.
- `!HasVariable` and the template condition are out. Nothing else reads them.

## Sweep

At f151d85f6, fresh build: C# 7,597 tests, 1 red (the long-standing teaching-file one); `plang --test` 338 pass, 0 fail.
The row is in `Tools/Bench/record.md`, at load 9.70, so its times compare with nothing. No birth, request or build part.

### Verdict: NEEDS WORK
One place and the check is right; `set … as` reads before it and drops the failure.
