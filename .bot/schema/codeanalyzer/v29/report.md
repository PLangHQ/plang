# v29: stage 6, at 710ecbb6e. NEEDS WORK (small; the C# does what 168-177 say)

## 1. The builder's teaching still drops "no retry" (13f5b0775, ruling 172)

`os/system/modules/llm/query.notes.md:11`: "ONLY the cap the step names, never the default 16000 and never the tool/retry
defaults (no `"tool": 10`, no `"retry": 0`)". `retry` 0 is no longer the default, so a step that says it wants no second
try is, by this line, built without it: the model is asked twice and a validator goal runs twice. By reading; no model
call made. The builder's file; unchanged at f6d36acca.

## 2. Shapes, in code this stage added

- **naked collection:** `type/schema/file/this.cs` `Literal`, a bare `List<(string Word, place)>` on the file, added to by
  `serializer/Reader.cs:139` and walked by `serializer/Writer.cs`. (`Says` and `Names` beside it are the same, older on the
  branch.)
- **creative name:** `module/llm/query.cs` `Named()` answers the format, and `Shape()` what `Schema` says. In
  `Writer.Check` / `Walk`: `each`, `at` for types and places.
- **`ToString()` for a value's text:** `OpenAi.cs`, `raw.ToString()` for the conversation's turn and the debug response.
  The rule is `Letters` (`Documentation/v0.2/sensitive.md`); stage 7 makes this value a secret, so it matters there.

## 3. Minor

A cache row kept before 53e95b1fa has a `Value` entry; `RestoreFromCache` now copies every entry, so such an answer has a
stale `!Value` property.

## Holds

- **What a file writes out of a secret is refused**, 17 shapes: on the field, in an unused `$defs`, beside a `$ref`, in
  `if`, `then`, `not`, `allOf`, `anyOf`, `additionalProperties`, another file either way, capitals differing. `default` on
  an object, dict or array is refused by the reader before that; `example` is no word. A plain field's `default` is sent.
- A file type in a list, dict, dict field and alone is sent with its file after the store and after a snapshot.
- An event on a type runs for what `is` says (175): `dict` for a review, `text` for md, `type` for `type` only.
- C# suites: every red `S6xx` row is gone; 40 names red, in `S7xx`, `S8xx`, `ATeachingFileThatCantBeRead` (red before
  stage 5) and `S212k`, which timed out in the sweep (load 40-50) and passes alone twice in 12 s. The other suites green.

## Not probed

A live model; the tool loop's limit; `plang --test`.

## Verdict: NEEDS WORK (1 to the builder, 2 to the coder)
