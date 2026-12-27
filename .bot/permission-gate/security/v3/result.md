# permission-gate, on 313a6ba10: the built fix (49 to 65), run

## Closed
The four swap runs (read, copy, delete, list), the store, and write, run again on 313a6ba10: each acts on the judged
file or is refused. The v1 high is **fixed**. A plain read and copy never gave a private file in any race run.

## Still winnable
Sub app B flips its own `a/x` between a real folder and a link into its maker M's `private/`, and acts on `a/x`.
"plang" = the flipper is a parallel goal of B, nothing else. "outside" = a loop outside plang swapping as fast as it can:
not something an app without a free program can do, it only shows the gap exists. Runs on the code before 64 (abd967c7c)
except the case rows; 64 did not change those doors. Machine heavily loaded (load 10-29), so read rates as rough.
The plang flipper stops after 20,000 flips, or earlier when its moves fail, so "attempts" overstates the raced ones.

| door | plang | outside |
|---|---|---|
| delete: a private file is deleted | 1 win in 12,000 attempts (and 0 in 4,000) | 27 of 300 |
| move: a private file is moved into the app | 1 in 4,000 (and 0 in 12,000) | 15 of 300 |
| save of a new file: an empty file is made in private/ | 83 of 2,000 | 44 of 300 |
| list: private names listed | 0 of 2,000 | 18 of 300 |
| program start: a program never allowed runs | not run | 41 of 300 |
| the folder a program runs in | not run | 31 of 300 |
| case twin, write (new in 64) | 1 of 20,000; 4 of 50,000 | 2 of 2,000 |
| case twin, read (new in 64) | 0 | 2 of 2,000 |

## 1. The name in another case (64): a new way in (medium)
`IsAt` takes a name that differs in case alone when a walk **afterwards** finds no link. On a disk that tells cases apart
those are two files. Link there at the open, gone at the walk: M's `b/a/x/v.txt` was written through B's `B/a/x/v.txt`.
Needs a twin whose path differs only in case, so narrow. Fix: compare the name exactly; where a disk takes any case, have
the gate's walk spell the place as the disk holds it (as `Long` does for short names on Windows).

## 2. Delete and move (medium)
Same prize as the v1 high, at about one win in thousands. A refused try reaches the maker's handler, so it is not silent.
The trick already used for opens closes it: open the parent folder, ask the descriptor where it is, then
`unlinkat` / `renameat` on that descriptor and the name. No link on the way can matter after that.

## 3. Empty files (low)
The open follows the link before the look, and `CreateNew` / `OpenOrCreate` makes the file. No content. The same folder
descriptor with `openat` closes it.

## The rest
- **Program and working folder:** winnable, but adds nothing: an app may run its own script, not held, which reaches
  everything already. A held program is held to the judged file and folders (read, not run).
- **` (deleted)` name (by reading, no way found):** the kernel gives `<place> (deleted)` only for a file that was at the
  place, or for one named so in the same folder. The first was judged; the second needs someone who may write that folder,
  and `File.Exists` plus the second ask catch it while it stays.
- **Database:** no step opens a store at a path whose folders the app can change (read, not run).
- **Listing once (60), pack (61, 62):** nothing nobody said yes to (read). Under 62 an event no longer sees each entry.
- **A forged or re-used place:** no way from plang found (read). No disk method looks at the place's verb, so that rests
  on the callers; a move's entries carry the read they were listed under, after the delete is asked on the folder.

Probes: `race.py`, `flip.py` here; run from a scratch folder (`FAST=1` for the outside flipper).
