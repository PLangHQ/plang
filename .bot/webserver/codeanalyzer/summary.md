# webserver, codeanalyzer

**Version:** v1. **Verdict: FAIL, next: coder.** Details in `v1/report.md`.

**What this is.** Stage 1 of the web server: eight actions that answer `NotBuiltYet`, their teaching, and seven doubts tried. One runtime change: a called goal is read again when its file changed.

**What was done.** Reviewed `3ef39a7a2..8d4dcb7cd`, probed with throwaway tests, ran the bench's birth and request parts (bytes down, nothing grown).

**Open for the coder**

1. `goal/list/this.cs` `Find`: a held goal whose `.pr` is gone errors for good and hides a built replacement (a moved goal; a removed app copy of a `/system/` goal).
2. `route.static` `Path` is `list<text>`, so `%name%` is a variable there, unlike `route.add` / `remove`.
3. Small: names in `goal/list/this.cs`; say what one goal call costs now (7.1 KB against +1.7 KB).

**Example**

```
held /Tools.goal holds "Called"  →  moved to /Called.goal and rebuilt
call Called  →  GoalNotBuilt: Goal /Tools.goal isn't built     (a fresh app finds /Called.goal)
```
