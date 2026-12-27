# permission-gate on a9c694df2 (67 to 70): the races again

No run reached a private file, listed a private name, made a file in `private/`, wrote the case twin, or answered
`exists`/`size` from a private file. The four first attacks and write act on the judged file or are refused.

| door | outside flipper: wins / attempts (flips) | plang flipper: wins / flips |
|---|---|---|
| delete | 0 / 3,000 (3,003) | 0 / 1,731 |
| move | 0 / 3,000 (5,711) | 0 / 191 (the flipper stalls: thin) |
| new file | 0 / 3,000 (5,201) | 0 / 13,616 |
| list | 0 / 3,000 (4,852) | 0 / 17,683 |
| move to another disk, the file itself swapped | 0 / 3,000 (1,605) | 0 / 9,271 |
| exists, folder swapped | 0 / 3,000 (4,074) | not run |
| size, folder swapped | 0 / 3,000 (3,907) | 0 / 16,389 |
| size, the file itself swapped | 0 / 6,000 (11,723) | 0 / 22,782 |
| case twin, write | 0 / 3,000 (4,672) | 0 / 14,360 |
| case twin, read | 0 / 3,000 (4,035) | not run |

Flips are counted by a poller, so they are a floor. Load 19 to 49. For comparison, the outside flipper on 313a6ba10 won
delete 27, move 15, new file 44, list 18 of 300.

Not run: a non-root user; a chmod (no step reaches it but unpack); a device or an execute-verb stat.
Still to do: move and delete again with a plang flipper that doesn't stall.

Probes: `race5.py` here, with `v3/flip.py` beside it.
