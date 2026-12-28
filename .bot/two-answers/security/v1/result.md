# two-answers: security v1 (the folder move and the url hops)

First found on f2d9a7e42 (recorded as Addendum 5 in `.bot/last-answer/security/v1/result.md`): a folder moved over another
folder (`file.move Overwrite=true`) removed the old target with `Directory.Delete(.., recursive: true)`, which follows a sub
folder swapped for a link during the walk. Run `mv.py` (scratchpad): maker M's `private/` emptied, 0 of 300 left, 4 of 4.
Verdict then: **fail (high)**. `exists`/`stat` on a url: read, nothing found.

## 146a4d986 (the coder's first part: `moved` and `lands`)
Run `mv2.py`: B moves a folder (8 sub folders of 2,500 files) to /dev/shm (another disk); the source is renamed to
`.GUID.part` and taken away by `Take`; the harness swaps the full sub folders for a link to `M/private` once the take-away is
inside one sub folder. **7 sub folders swapped in each try; M/private 300 of 300 kept, 4 of 4.** The step answered an error
(stopped at the first child), and the copy was left on /dev/shm.
Not run: the failed copy at the target (`lands`), a plang goal doing the swap, the old target (`kept`, still open on this hash).

Verdict on 146a4d986: still **fail (high)**, for the old target's delete (not yet changed).
