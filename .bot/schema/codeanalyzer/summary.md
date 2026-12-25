# schema — codeanalyzer

**Version:** v1 (stage 1, Part A, bed37b28b)

**State:** **FAIL**. An image `as text` becomes the text `[12 bytes]`; before, it stayed the image.

## What this is
`set %x% = %v% as <type>` now stops when a dict, a list or a record can't be made the type, writes it as text for
`as text`, and a type written with an unknown word is an error (decisions 19, 21, 25, 32).

## What was done
`v1/report.md`: before/after matrix (values × `as` types), mutations (all three pinned), sweep against the parent.

## Code example
```
read a.png, write to %photo%
set %x% = %photo% as text    ->  "[12 bytes]"   (was: the image)
```

## Next
The coder fixes finding 1 (an image `as text` stops, read or not) and the two stale comments, then comes back with the
commit. Decision 36: the stop is meant for every value, so `%path% as image` and `%table% as list` stopping is right.

**Check at part B's review** (decision 34 point 6, where `variable.set` is rebuilt): `made` and the question whether the
target type is text (`targetType != typeof(text)`) must be gone from `set.cs`. If either is still there, it is a FAIL.
