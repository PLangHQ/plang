# builder — cleanup

**Version:** v1.

**What this is:** two steps didn't do what they said: a counting step in an `if` didn't build, and a cache bound on
every read never cached. Part 2 (counting, and the words for every-request clauses) is the builder's.

**Done**
- Measured and found the cause (`part2.md`): the writer only gets the actions the decider lists. The coder changed
  the listing, the body question, the starting line and two refusals.
- Teaching (6be886305): a clause said of every run of an action is an event (`on/` descriptions, `event.notes`,
  one example); a calculation is never a `Value` (`variable/set.notes`); `exists` in `variable`'s description.
  `pick_golden.json` re-pinned.
- The seven stale `.pr` rebuilt, `BuiltGoalWalkTests` green (8cb4677a3); the plan's tests built (3a1f37f25).
- Every row of the table is 10 of 10 but one: `if %x% exists, set %t% = %t% + 1` among other counting steps, 9.

**Open**
- The one miss is silent: `Value="%t% + 1"`, a text, which nothing refuses. With the architect.
- `EveryReadIsCached` and `AnUnboundCacheReadsTheDisk` are red at run (second read not cached). With the coder.
- `decider.json` wording for `on.cache`/`on.timeout` was tried and dropped (`decider.on-cache-attempt.json`): a
  held clause the decider doesn't list is refused.

**Example**
```
- if %ready%, set %tally% = %tally% + 1
  -> condition.if(Left=%ready%) { math.add(A=%tally%, B=1); variable.set(Name=%tally%, Value=%!data%) }
- before each file.read, cache for 10 minutes
  -> on.event(Event=%!app.module.file.read.on.start%, When="before", Action=on.cache(Duration="10m"))
```
