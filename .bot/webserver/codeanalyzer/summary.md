# webserver, codeanalyzer

**Version:** v2. **Verdict: PASS, next: tester.** Details in `v2/report.md`.

**What this is.** Stage 1 of the web server: eight actions that answer `NotBuiltYet`, their teaching, and seven doubts tried. One runtime change: a called goal is read again when its file changed, and let go when its `.pr` is gone.

**What was done.** v1 failed on two things: a gone `.pr` hid a built goal, and `route.static` read `%name%`. Both fixed; the new tests go red without the fixes. Bench birth and request flat.

**Open**
- Architect: an address from a variable. `add route %path%` registers the literal `%path%`; `add static route %files%` reads the list.
- Stage 2: read a static route's addresses by rows, not the typed `Items()` (it throws on a list given by a variable).

**Example**

```
add route %address%, call X      →  a route at the text "%address%", no error
add static route %files%         →  the addresses in %files%
```
