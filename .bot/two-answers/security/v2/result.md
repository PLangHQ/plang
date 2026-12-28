# two-answers: security v2 on 54bbe1310 (the folder move)

v1 (f2d9a7e42): fail (high), `Directory.Delete(kept, recursive)` followed a sub folder swapped for a link during the walk;
M/private emptied 4 of 4 (`../v1/result.md`, `.bot/last-answer/security/v1/result.md` Addendum 5). 146a4d986 closed the
other-disk take-away (4 of 4 kept). 54bbe1310: no recursive delete left; each entry alone, its folder held at the exact path.

Runs on 54bbe1310 (harness `mv.py`, `mv2.py`, `mv3.py` in the scratchpad; maker M with `private/`, 300 files):
| Place | Attack | Result |
|---|---|---|
| `kept` (old target, folder over folder, 8 sub folders of 2,500 files) | the 7 full sub folders swapped for a link to `private/` while the delete is inside one | **private 300 of 300, 4 of 4**; the move answered success (the links were removed, their files out of reach) |
| the source taken away after a move to /dev/shm | same swap on the `.part` source | **300 of 300, 3 of 3** |
| the target itself, `dst`, exchanged with a link to `private/` all the time (renameat2 EXCHANGE, outside), 40 moves | swap before the list, the aside, or the delete | **0 lost of 40**; where the swap was in place at the judgement the gate asked the user about `private/` and, unanswered, refused |
| the same, the swapper a plang goal (three moves rotating `dst`, `dlink`, `t`), 3 moves | | **0 lost of 3** (thin: a plang flipper is slow; the gate asked about `private/` in 2) |

Not run: the failed copy at the target (`lands`), a plang goal doing the swap during the delete walk (the outside flipper
did), a non-root user. By reading: `Take` removes only what the copy made, children first, each with its folder held at the
exact `.part` path; an entry swapped for a link is removed as a link.
Notes: a hidden `.GUID.part` can be left beside the target after a stopped move, and a stopped delete can leave an
`.part` with the rest; say so in the docs. A move that meets a link at a folder's turn answers success, so a caller reading
the answer can't tell: it is not a security point, the files stay.

Verdict: **pass** (no critical/high open). The one finding of this branch (high) is fixed.

## Addendum: the failed copy at the target (`lands`), run on 54bbe1310 (`mv4.py`)
`/dev/shm` (63 MB) was filled to leave 30 MB; B moves a source of 7 sub folders of 12,000 empty files and a sub folder of 17
files of 4 MB to it. The copy stopped when the disk was full (sub folders 0 to 3 and 6 complete, 5 partly copied, 4 and 7
not made); its part was renamed aside and deleted entry by entry (`Delete(targetPart, to, entries)`). A harness flipper,
once the delete was inside one sub folder, swapped the five complete sub folders for a link to `M/private`.
Result: **private 300 of 300 kept, 3 of 3.** The copy at the target was gone, and the filler and the test folders are deleted.
(A first version of the harness swapped nothing: the aside folder was on another disk, so the rename failed; fixed.)
Verdict stands: **pass**. Still not run: a plang goal swapping during the delete walk, a non-root user.
