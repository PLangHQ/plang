# webserver stage 1, codeanalyzer v2

**Verdict: PASS**
**Next bot: tester**

Read at `a53873144`, diff from `ae5ed0820`. The goal list and the step action class read whole. Probes were throwaway C# tests, deleted.

## Round 1's findings

| | Fixed? | How checked |
|---|---|---|
| 1. a gone `.pr` hides a built goal | yes | the two move tests go red with `Remove` taken out; a goal not built and a `.pr` that doesn't read are still refused |
| 2. `route.static` reads `%name%` | yes | one `ANameInAStaticRoutesAddress` case goes red with the old filter; `[...]` and `%files%` probed |
| 3. names, the cost | yes, but for `held` in `Load` | read |

The `Find` loop ends on everything a builder writes: each turn returns, or a goal has left the list or the name. The builder's report: nothing new for the builder, teaching unchanged since v1.

## Not blocking

**For the architect (the one-question-one-answer pattern): can an address come from a variable?** Probed, three answers today:

| Step | The variable holds `/one` | |
|---|---|---|
| `route.add(Path=%one%, …)` | the address is the text `%one%` | silent, also when unset |
| `route.static(Path=["/a", %extra%])` | `/a`, `%extra%` | silent |
| `route.static(Path=%files%)` | the variable's addresses | asked for when unset |

The first two follow "a name in an address is the request's" (doubt 5, documented on the option). The third is what a whole list variable has to do. A developer who writes `add route %address%, call X` gets a route at the literal `%address%` and no error. Nothing is served yet, so it can be settled before stage 2.

**For stage 2's coder.** A `list<route.address>` given by a variable holds texts. Read it by its rows (`Items(context)`, then `Value<route.address>()`), which converts; the typed `Items()` throws `InvalidCastException` on it. Probed both ways. The coder's test reads literal lists with `Items()`, so it doesn't show this.

**Small, in touched files**
- goal list, `Load`: `held` and `read` (a stamp) are creative names (`read` older).
- goal list, `Remove`: finds the row by `Items().ToList().FindIndex` where the list has an index by `.pr`. A rare path.
- goal list: a goal let go and read again goes to the end of the list, so of two goals of one name in a folder the other may then be found. By reading; `found`'s comment speaks of a reread in place, which still holds.
- goal list: a walk yields held goals without loading them, so one whose `.pr` is gone is still walked (older).
- action class: `resolveErr` (older). `IsCondition` by literal names is already in `.bot/architect/backlog.md`.

## OBP

Shape smells over the diff: glued name no, creative name **yes** (small, above), naked collection no, middleman no, cross-file lock no, stored twice no, split lifecycle no (fixed: `Add` and `Remove` hold the row's life under one gate), flat copy no, raw hand-off no, stray helper no, broken seal no, opened box only the older dot-folder test (backlog), clr leak no, late stamp no, envelope no, fork no, eager placement no, second answer no, verb+noun no. Return early: yes.

`Tools/ObpScan` not run; both files were read whole.

## Locked core

No member added that isn't private. The surface golden moves one line, `route.static`'s `Path` (decision 69's action). The action's `Variable()` answers differently for a list of names, and the only such option is this one.

## Tests run

`CalledGoalChangedTests` and `AddressTests` under the two temporary edits (red as above), both reverted. The full gate is the coder's on `f6bdc7f1e`; not run again.

## Bench

`birth` and `request`, planghost i5-11300H, load 2.2.

| | this (a53873144) | v1 (8d4dcb7cd) | kept-values (ac79da017), same machine |
|---|---|---|---|
| sub birth | 0.07 ms, 35 KB | 35 KB | 0.07 ms, 41 KB |
| root birth | 10.23 ms, 2040 KB | 2042 KB | 10.09 ms, 2177 KB |
| sub request | 0.73 ms, 194 KB | 192 KB | 0.71 ms, 206 KB |
| root request | 14.36 ms, 3126 KB | 3130 KB | 15.22 ms, 3597 KB |
| held MB | flat at 2.0 | flat at 2.0 | flat at 2.1 |

Nothing grew beyond noise. The request app's goal calls no other goal, so one call's lookup (the coder's numbers: 9.3 KB and 23 µs, was 2.2 KB and 4 µs) isn't in these rows; it is the architect's to accept.
