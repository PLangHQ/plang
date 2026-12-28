# security — permission-gate

**Version:** v3, on 313a6ba10. PASS (no critical or high open).

**What this is:** the branch makes the gate judge a `place` and the disk act on that place alone, so an app's own events
and links can't turn a no into a yes.

**Done:** v1 found the high (link swapped between judge and open), v2 read the rule (49), v3 ran the built fix: the high
is fixed. See `v3/result.md` for the table of what a parallel goal can still win.

**Open:** medium — a name differing in case alone is accepted (64); medium — delete/move window; low — empty file made
before the look. Fixes are in `v3/result.md`. Next: re-run `v3/race.py` (cases case-write, delete, move, create) on a fix.

**The pattern:**
```
goal.call(Name="Flipper", Parallel=true)   / B swaps its own a/x between a folder and a link
file.move(Source="a/x/v.txt", ...)         / judged: B's own, now and then moved: the maker's
```
