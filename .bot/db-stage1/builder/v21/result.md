# v21: an event on a per-user data source can't be built from words

Codeanalyzer v39's finding is the coder's and is fixed in a774a042ca. While checking the one path of mine that has a `%`
in it, I found it has never built. **I missed it in v19:** I measured `in data source shop`, not one of each user.

## The fault (for the coder)
```plang
Setup
- create table log, columns: message(text)
- create data source users/%user.id%, setup goal UserTables     / UserTables: create table orders, columns: product(text)
En
- after insert into orders in data source users/%user.id%, call Handle order=%!data%
```
Five builds each of this, its Icelandic, and the same with a misspelled table: **15/15 refused.**

- The writer's first answer is right: `on.event(Event=%!db.source["users/%user.id%"].table["orders"].on.insert%, …)`.
- The build answers `step 0: %user.id% is in the step but not in your answer: copy it exactly`.
- Told that, it writes the same again (12 of 15), or `db.source["users/" + %user.id%]`, which doesn't parse (3 of 15).

**Where:** `Cover` (`goal/step/this.Validate.cs`) asks each of the answer's variables whether it `Names` the step's
(`type/item/variable/this.cs:108`). `Names` compares the whole variable and what a walk of the path reaches, never
what stands inside a hop (`hop.Inside`), so `%user.id%` in a quoted key of an app path is not seen. `Missing` and
`Known` in the same file do read `Inside`. Neither file is changed by this branch; events on tables are what brings a
step that writes such a path.

No teaching gets round it: the step holds the variable, and the only right path holds it too.

**Test wanted:** a whole build of the step above builds, with the `Event` as written. `EventTests` covers the per-user
table from formal steps, which don't pass through `Cover`.

## With it, read from the code and not run
`on/event.cs` now skips a hop with `Inside`. `source["users/%user.id%"]` is such a hop, but its name is not a run's
value: it is how Setup writes the data source (203). So once the step builds, `…table["ordres"]…` behind it will be a
warning (`EventUnreached`) where `shop`'s is refused. It is still refused when the step runs.

## The rest
No teaching, `.goal` or `.pr` changed. The coder's gate on a774a042ca has plang 661, none stale. The first run with the
keys ended `MissingLlmKey` as expected, the second saved `CheckKeys`; the scratch app is deleted.
