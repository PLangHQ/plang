# tester v2 — PASS

## The gate, at 0a4dbf503 (the code of 9bb0389ad), fresh build
- C#: 10,829 cases, 10,794 passed, 34 skipped, 1 failed: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`
  (root; it passes as `nobody`).
- `plang --test`: 407, 406 passed, 0 failed, 1 skipped.
- `plang --test --test.setting.llm=live`: the same. The key is in neither log; no file was rewritten.

## Race rows
`GateHeldFolderTests`, `GateNewFileTests`, `GatePlaceAnswerTests`, `GateStaysTests`, `SchemaStoredTests` (387 cases),
8 times quiet and 6 times beside 16 busy processes: 0 failures. S537 and `AnExpiredPermission_OpensNothing` are among
them. The loop was stopped there.

## As a user who isn't root (`nobody`), at 0a4dbf503
- The permission, archive and http classes: 688 passed, 0 failed, 0 skipped.
- A throwaway app:

| Case | What happens |
|---|---|
| pack into a folder that may not be written | refused, names the folder; key is `ServiceError`, message starts `UnauthorizedAccessException:` |
| `file.exists` in a folder that may not be looked in | `exists` is false |
| copy of a file its owner may not write | copied, the copy keeps 0444 |
| copy over such a file, overwrite | refused (`IOError`), the file unchanged |
| move of such a file | moved |
| move over such a file, overwrite | replaced (a rename; the folder may be written) — as `mv -f` does |

## Faults, at d221702b8 (27, one at a time unless said; all reverted)

Red in the permission, archive and http classes (baseline 686/0):

| Fault | Red |
|---|---|
| an opened file is not looked at | 6 |
| ` (deleted)` taken as the place with no second look | 2 |
| a held folder is not looked at | 11 |
| stream write: folder not looked at again | 1 |
| move without overwrite replaces | 1 |
| `Look` does nothing | 1 |
| a link into the stores is listed | 1 |
| listing: a folder gone through again | 1 |
| listing: a link above is gone into | 1 |
| listing: the link's place asked as write | 2 |
| `Under` covers stores | 6 |
| `Under` covers what is outside | 1 |
| `Tree` goes into links | 8 |
| the stores' name matched by case | 2 |
| no second ask in the gate | 21 |
| a waiting check not handed back | 25 |
| `Clear`'s refusal ignored | 3 |
| transfer: a waiting entry skipped | 1 |

Red only in the Runtime suite (all three of Modules, Runtime, Types run): the link at a destination on another disk is
not deleted (1); a folder holding the stores may be moved (2); a moved folder link's target is not asked (1).

Green in all of Modules, Runtime and Types:

| Fault | Read |
|---|---|
| `filesystem.Move`: `overwrite &= isFile` removed | no test moves a folder link (or one to nothing) over a file with overwrite |
| `Stat`: a link found at the entry is answered, not asked again | no test reaches it |
| `Stat`, named branch (a device, a program): no `Look` after | no test reaches it |
| copy of a folder: an entry that is a link by now is not refused | the file reads are stopped by the open's own look; nothing else shows it |
| gate: the second check's `Exits` not read | `permission.Check` never asks, so it can't happen: not a gap |
| delete: a waiting entry skipped | an entry under the folder is never asked a question: not a gap |

One fault did not compile: making a place outside the gate is refused by PLNG008.

## Open (none blocks)
1. **`Look` has one test** (major, missing coverage). With it off, only `AProgramThroughALink_MovedWhileAsked` (True)
   goes red. No test moves a link before the sqlite store's open, an assembly load, the browser's profile, the screen's
   display, the sandbox's paths, or a program's folder.
2. The four green faults above that are gaps (minor).
3. **The C# suite's time.** Modules takes 3m10s (3m01s at cfc2f2c5d); `dev.sh` expects ~43s, and
   `Tools/Bench/record.md` has runtime2's whole sweep at 63.8 s (2026-12-27, Modules red in that row). The branch has no
   sweep row. Not compared under the same conditions, so whether the branch made it slower is not known.

## Not run
Faults on 76's own changes (a listing's own path, a single-file pack); coverage; a disk or libc without
`RENAME_NOREPLACE`; a full disk; the whole suites as a non-root user.
