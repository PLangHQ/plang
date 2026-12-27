# schema — codeanalyzer v1: stage 1, Part A (bed37b28b) — FAIL

Patterns: the value answers; one question, one answer, on the element.

## 1. An image `as text` is destroyed (major)

`module/variable/set.cs:269-279`

```
read a.png, write to %photo%
set %x% = %photo% as text      -> %x% is the text "[12 bytes]"
```

At bed37b28b~1 `%x%` stayed the image, and `file.save` wrote its 12 bytes. Now the variable holds the placeholder a
dump writes for bytes, and every later use (a save, a request, a hash) is of those characters. No error.
Same for `"/a.png" as image` then `as text`. Probe, both sides.

- Cause: the branch writes anything that is `IsLeaf: false`. That means "not a single token on the wire", not "a dict,
  a list or a record" (21, 25, 32): path, directory, image and table are not leaves either.
- A path, a directory and a table write their location or rows, which is what a template shows. An image writes a
  placeholder.
- What `as text` gives for an image (most likely: stop, "cannot make a 'text' from a image value") is the architect's.
- Needs a row: an image `as text`.

## 2. Stale prose in the two touched files (boy scout, small)

- `type/serializer/Reader.cs:9-10` (fa102876f9): "The entity's own `JsonConverter` owns the wire shape; the reader
  deserializes through it". The reader parses the tokens itself, and its own line 20 says "no per-type converter". The
  refusal added here makes the list of words the thing to document.
- `module/variable/set.cs:322-324` (4a4a0f6a04): "Reflection construction of Data<T> for a runtime type not in the hot
  if-chain". The method under it builds a validator probe; there is no if-chain.

## For the architect (not findings)

- **What now stops beyond dicts and lists**, each a no-op before: `%path% as image` (and as number, bool, …),
  `%rows% as list` / `as dict` on a CSV table, `%folder% as file`, an image `as file` when it was made from a path
  string. It reads as 21 ("a type the value isn't and can't be made"), but 21 names dicts and lists.
- `%!app% as text` answered ok before; it now answers `VariableNotFound … %y% is not set`, naming the variable being
  written. Writing `%!app%` meets something unset.
- Shape: `set` recognises a decline by `IsLeaf && ReferenceEquals(...)` and switches on `targetType == text`. What a
  text makes of a dict belongs on `text`; 32 puts the stop in the `as`, and moving it needs a member on a locked
  surface. Finding 1 comes from this stand-in for "the type declined".

## Checked and holds

- Leaf values: same type, kind, strict flag and shown text as before, in every row of the matrix (1,280 rows, 380
  differ, all of them non-leaf values). `made ? null : type` costs nothing there.
- The deleted properties read was dead: the bag refuses a `Data` (`data/Properties.cs:133`).
- The reader accepts exactly what a type writes (`name`, `kind`, `strict`, `template`); tracked `.pr` files hold
  nothing else.
- `%MyIdentity% as text` is the 43-character key `%MyIdentity%` shows, not the identity value. `dict as text` holding a
  secret is a `sensitive`, shown `****`.
- Pins: the `Type` failure line (`S45b`), `made` (`S45h` ×2, `ADictHoldingOne_SetAsAText_StopsWhenHashed`), the
  reader (`S45b`).

## Gate

- C#: Types, Wire, Data, Generator, Runtime green. Modules 262 red at the commit, 277 at its parent: 16 rows fixed
  (S45b, e, f, g, h, j), one newly red.
- Newly red: `S44b_ATypeAFieldMayBe_IsMade(text, …)`. Its type is written with `schema:`, which part B builds; the
  reader skipped the word and the row passed without testing it. It now answers "a type has no 'schema'". Not a fault.
- Not run: `plang --test`, the bench (a branch in `set` and in the reader's refusal), the live llm.
- `HEAD` also holds test-designer and architect commits after bed37b28b; not reviewed.

## Verdict: NEEDS WORK
An image `as text` silently becomes `[N bytes]`.
