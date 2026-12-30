# codeanalyzer v31: run 9, the build knows the data sources (`c864e310e`)

Read at HEAD `5879aade8` (only `.bot/` after the code).

**Verdict: FAIL. Next bot: coder.** One fault: brief point 4, the order, doesn't hold for ordinary goal names. I found no
other fault that stops a build or a run. The other findings are small and go with the fix.

## Fault

### 1. A birth fact, not a search: a goal named like a table is built before the setup goal it needs
`PLang/app/module/build/setup/this.cs:92-100` (`Order`).

`Order` moves up **every** goal whose name is any word of any step of Setup, in the order the words appear. Setup's words
are table names, column names, `create`, `data`, `source`. So a goal `Users` or `Orders` comes before `ShopTables`, which
is mentioned later, and its steps are judged on a setup goal with no code yet.

Probe (C#, not committed): `Built.Shop()` plus one goal with `select price from sale, in data source shop`.

| Goal | Asked | Result |
|---|---|---|
| `/Apple.goal` | Setup, ShopTables, Apple | builds |
| `/Users.goal`, `/Orders.goal`, `/Create.goal`, `/Data.goal` | Setup, **the goal**, ShopTables | stops: `ShopTables isn't built. Fix that step and build again.` |

So a first build of an ordinary app fails, and nothing is wrong with what the developer wrote. The brief says "`Setup`,
then the goals its data sources name, then the rest". `ASetupGoal_IsBuiltAfterSetup_AndBeforeTheRest` passes because its
goal is `Apple`, which no step of Setup says. A second build should go through, the setup goal being saved by then (not
checked). A setup goal whose name is more than one word isn't moved up at all (by reading).

**Root:** the order is fixed when the goals are listed, and which goals are setup goals is known only once Setup has its
code. No rule over Setup's words can be right in every language.

**The fix I'd take:** ask for the order of the rest once Setup is built, from its `db.source` actions' `Setup` names. It
takes a line in `Build.goal`, and the brief leaves the builder out, so that is the architect's to say.
**The test:** the one there is, with the goal named `Users`.

## Small, with the fix

2. **Stray helper.** `app/module/db/source/this.Build.cs:31`: `Always(step)` uses nothing of a source and is reached as
   `data.Always` (`source/list/build/this.cs:56`, `:124`). It is the step's: `step.Always`.
3. **Creative name, one name for two questions** (`source/list/build/this.cs`): the local `Its(Source)` in `Table`
   (`:549`) hides `Its(Goal)` (`:109`) and answers "is its setup goal there"; `its_` (`:385`); `Written(action, context)`
   (`:203`) is another `Written` that answers names, beside the base's `Written(name)`.
4. **Built at each ask.** `build/setup/this.cs:47`: a goal with no Setup gets a new list at every ask (two semaphores,
   `data`, dictionaries), and every validated step asks. Keep one.
5. **The run and the build differ on one refusal** (by reading). Two `create data source shop` steps: the run keeps the
   last (`source/list/this.cs`, `Add` skips the same key), the build refuses the second (`source/list/build/this.cs:64`,
   `:137`) with "The data sources shop and shop would have one database". Refusing is reasonable; the sentence should say
   the data source is made twice. Which of the two is right is the architect's.

## For the architect, not to block on

6. **Whose decision.** `source/list/build/this.cs:213-309` (`Set`, `Walk`, `Held`): "what has surely run before this
   action" is a question about a goal's code, answered by the data source list. Its place is the goal's steps. The file
   is 558 lines, about 100 of them this. I wouldn't move it in this round.

## The brief's questions

- **One list or two?** One. The build's derives from `source.list` and shares `Said`, `Twice`, `Find`, `Written` and the
  `Elsewhere` sentence. The conditions for `OutsideSetup`, `SetupOutside` and `SetInSetup` are written a second time
  (`:366`, `:374-375`), since a build has no frames; the errors themselves are the actions' members.
- **Which data source is a step on?** The run and the cache's key both ask `Of`. The build's static answer is in one
  place, `Look` (`:362-390`).

## Passes 1 to 5

- v30's two leftovers are fixed (`IsKept: true`, `IsComposite`), and `sqlite/list` is the type that was missing.
  `ReferenceEquals(write, _upsert)` is now the writer's own `IsSeeking`.
- **`goal/step/this.Judge.cs`, the older bug.** Mutation: without `Error = null`, 6 tests in `BuildCheckTests` go red.
  Reverted.
- **The upsert's "found" flag.** A trigger can't trip it: the upsert's list refuses an update by a trigger
  (`allow/upsert.cs`), and the throw gives the statement back (`connection/this.cs`, `finally`).
- `Tools/ObpScan` matched no type by the names I gave it, so the files were read whole instead.

## Locked core

`app/type/item/setting/this.cs` alone. Added non-private members: **none** (`IsSetting` is private; `IsComposite` is
gone). The new types are the db module's own.

## Bench

planghost, i5-11300H, `DOTNET_TieredPGO=0`, no OpenAI call. Parts `birth request db`, load 1.75 to 2.72.

- **db**, against v30's rows (`f8c329c57`): bytes unmoved. Times in band, but csv read 10.1 ms (band 5.0 to 6.3, the
  record has had 12.3, the diff doesn't touch it).
- **birth, request**: run 9 adds nothing. Measured at `810b25ad1` in a worktree: 2,295 KB sub and 3,781 KB root per
  request, against 2,295 and 3,775 now.
- **But the branch has grown outside the ±3 KB band since its last request rows:** sub 2,244 (`95f9c3f1a`) and root 3,746
  (`24be3a3cb`). It arrived between those and `810b25ad1` (run 7's end or run 8). I didn't find which commit.
- **Upsert** (a row that is there, Debug, A B A B, median of 15 rounds of 500 steps): 315 and 338 us against 283 and 308
  at `810b25ad1`; lowest 217 and 216 against 221 and 225. This can't tell 10 us apart. The lowest rounds don't contradict
  the coder's 4 to 5 us in Release.
- **Opening with 10,000 open** (Debug, the goal's own load in each number): closing one for it, 35.2 and 35.8 ms now,
  41.2 and 39.7 before. None closed, 29.8 and 29.4 against 31.8 and 32.1. Point 19 holds. "Memory low" was made with
  `open.max` at what was open, which takes the same path.
- A build's cost was not measured here; the coder's numbers are in their summary.

## Not mine

- Security: the `without rowid` upsert the coder names.
- Point 23 is half done: `%goal.IsCached%` as one awaited member takes `isCached` off the pinned surface and needs a yes.
- `BuiltGoalWalkTests` excuses five old `.pr` files until run 10.

I did not run the full gate again (`coder/v31/gate-tests.md`).
