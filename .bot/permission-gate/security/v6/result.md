# permission-gate, HEAD ea85f18f4 (includes 148dd7f7a and 115db7de7): the slow flip, and the cheaper gate read

## Races: delete, move, new file, with a flip every 3 ms (about what a plang goal does)
The same test on 313a6ba10 (before the held folder) and now:

| door | 313a6ba10, wins / 1,000 | now, wins / 3,000 (flips seen) |
|---|---|---|
| delete | 2 | 0 (3,225) |
| move | 6 | 0 (4,206) |
| new file (empty file in private/) | 98 | 0 (4,104) |

The fast outside flipper (no pause) on a9c694df2: 0 of 3,000 each, against 27, 15, 44 of 300 on 313a6ba10 (v5).
A program's start and the folder it runs in are still won (903 of 3,000): decided, an app's own script reaches it all.

**The plang flipper on move and delete stays thin**: 191 and 1,731 flips in 130 s (0 wins), 20,000 attempts each. The
flipper runs at 50 flips a second alone and is starved when the attempts run beside it; without `Overwrite` it jams
after one round. So for these two the number rests on the slow outside flipper above, not on a plang goal. For new file,
list, size and the case twin the plang flipper made 13,000 to 22,000 flips each, 0 wins (v5).

## Reading: the cheaper gate (115db7de7, decision 74)
- **The yes** (`path/file/this.Authorize.cs`): the base gate's every yes is `Ok(place)` (standing, trusted-by-os, the
  permission module's), so `new Place((@this)place!, ...)` is the same object the answer held; a null place is refused
  before it. Holds.
- **`IsStore`**: a part the splitting catches is `.data` after a cut at `:` and a trim of dots and spaces; the text
  `.data` is in the part, so in `Absolute`, and both compare ordinally ignoring case. The splitting works on a piece of
  `Absolute`. A short name (`DATA~1`) was missed before too (`Long` spells it out first). Holds.
- **`Holds`**: the old text-glued form `folder + '/'` and the new test of the character after the folder say the same,
  for a folder with or without its own trailing separator. Holds.
- **`Leads`** (`readlink` bytes against the UTF-8 of the place): fails closed on a name that isn't UTF-8 (the text of it
  differs); a link text can't be longer than PATH_MAX, so no truncation passes. Holds.

Nothing found. Not run: a non-root user.
