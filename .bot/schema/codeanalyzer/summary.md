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
The coder fixes finding 1 with a row for it, and the two stale comments. What an image `as text` gives, and whether
`%path% as image` and `%table% as list` should stop, are the architect's.
