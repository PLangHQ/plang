# v2 — build-checks 91d3db8c8..a52ce34c4 (stage 2, stage 3, the answers to v1, the null fixes, the split)

Verdict: **FAIL, small**: two branches of the null's birth have no test, and the split's "no change" is not exact in one corner. Everything the architect asked to be tried held.

## Stage 3 — the null's birth (`variable/code/this.cs` Ensure, `variable/list/this.cs` Ensure)
`Ensure` has one caller (`list.add`), so `count`, `remove`, `contains`, `foreach` never reach it: unchanged by construction.
1. **Every way a null is reached, the caller's own left alone:** whole name (`AnAddToANull_StartsAList`); a path (`AnAddToANullMember…`); a call's parameter and a loop's item (`ANullACallKeeps_IsBornInTheCall_TheCallersStaysNull`); a task reading its caller's (`TaskTests.AnAddToACallersNull…`); I added a path under a call's parameter (`user.cart`, `user` a parameter): the call's list is born, the caller's `user.cart` stays null. Held.
2. **The path's loop:** `while (true)` returns when a read finds a non-null value, when the write lands, or on a failure; it goes round only when another write landed between the binding's read and the write, so each turn is another writer's progress: no way to spin without it. `ManyAddsAtOnceOnANull` (20 × 20 at once, both forms), `ARowAddedWhileTheListIsBorn` and `ANullReplacedWhileTheListIsBorn_IsBornToo` (04873bced) hold two births and a set meeting. Nothing lost in my probes.
3. **What must not change:** `0`, `false` → `NotA` as before; an empty text refused (pinned); an empty list takes the row. All by construction (only a null enters the branch).
4. **Events:** one that refuses → the null stays (pinned); one that handles it → the answer, at any depth (`ADictAnsweredForTheBirth_EndsAWriteTwoLevelsDown`, red without 04873bced's `held.Handled`); one that adds a row while the birth's before runs: probe, `evt,apple`, both rows kept. One that cancels: same as handles.
5. **A `!` name holding null** (`%!data%`): `add` takes it (the non-program branch writes through `Set`). A null **row inside a list** (`l[0]`): `add x to %l[0]%` makes it a list `[x]`, like a null member. Probe. That is a rule to name: an index to a null row is born as a member is. Not pinned either way.

### Mutations (NullBirthTests 17, TaskTests)
| Mutation | Result |
|---|---|
| path branch without `!IsNull` | red ×3 |
| no re-read in the loop | red `ARowAddedWhileTheListIsBorn(user.cart)` |
| bare root branch off | red ×3 (`AnAddToANull`, `…Born`, `AnAddToACallersNull`) |
| no `held.Handled` in the member write | red `ADictAnswered…TwoLevelsDown` (20 s timeout) |
| no re-ensure after a null replaced the null | red ×2 |
| **`if (lost) continue;` removed** | **nothing red** |
| **the non-program (`!`) branch off** | **nothing red** |
**Finding 1:** the retry on a lost write and the `!`-root branch are unpinned (at ec9df52c8 and still at a52ce34c4).
**Finding 2:** an index to a null row (`l[0]`) is born; say it in a test or refuse it.

## Stage 2 — `Called`, `Callee`, `Missed`
- A miss is warned once: it is yielded once per action by `Called` (a held action and a body are walked inside it), and `Missed` visits each file's goals once (`ACallToAGoalThatIsNotThere_IsWarnedOnce`, `…InARecovery…`, `…InAnIfsBody…`, `…InAPrivateGoal…`).
- `Callee` is `Called` filtered to the goals found: the same answer as before for `Unreached` and for a test's reach (`test/this.cs:52`, `goal.Callee`).
- **Lookups:** one `Find` per name per walk; a build now has two walks (`Missed` and `Unreached`'s `Callee`), so each name is looked up twice after the build where it was once. Bounded, post-build, unmeasured on a large app. Finding 3 (small): one `Called` walk could feed both.
- Mutations (UnreachedTests 20): no body walk red; no held-action walk red ×3; `Missed` without its steps red ×3; `GoalNameClimbs` dropped red. The private-goals half of `Missed` (`, .. Child.Items()`) : mutated by the same text appears in `Unreached`, so I couldn't cut it alone; `ACallToAGoalThatIsNotThere_InAPrivateGoal_NamesThatGoal` is its pin by name.
- v1's pins, re-mutated at the tip: number 0.6 red (`ANumber_StandsFromTheHalfUp(0.5, True)`); action 0.8 red (`…StandsOnASureYes(0.89, False)`); `Share < Near` red (`ALeftOutAction_WhoseModuleIsCertain_IsRefused…`); `Inside` place red ×3; the `Match` early return red (`AQueryBesideAnOpenQuestion_IsWrittenBackOnlyWhenTheQuestionIsAnswered`). All held. A recovery's body asked: red with its row removed.

## The split (`step.Read`, `step.Judge`, e4a367080)
**Tried to break it:** an exception thrown at each of six points in `Judge` (after Body, Validate, Cover, Unwritten, Build, Agree), the same hooks put in the old `Check`: the refusals, the message the writer gets, the steps' codes (step 0 open, steps 1 and 2 still taking theirs), the cause keys — **identical, byte for byte, old and new.** Exceptions after `Judge` (the questions, `Scope`) still reach the outer catch; `refused.ContainsKey(i)` reopens the step there. Orders of refusals are the same code order.
- `ElseWithoutIf` was the first cause of `Validate`'s answer; now any top-level cause with that key sets the list's key. The only producer is `Validate`'s `Broken(..., "ElseWithoutIf")` (grep), and `Validate` returns at the first `Broken`, so a step has it first or not at all; nothing else can set that key (a refusal carried in `list` is not looked at). One corner: a later cause with the key, behind another first cause, would now key the list `ElseWithoutIf`: not reachable today. **Finding 4** (small, behaviour): "no change" is true for every path I can reach, and a unit pin for the key from a second cause or from `Judge`'s own causes would hold it.
- A line with an index and nothing after it: refused as before (`AnEmptyLine…` green); its scope isn't walked (a step with no code). Matches what the commit says.
- `Judge` asks the build's context in `Agree` (`context`) and the check's elsewhere: I see nothing in `Agree` that needs the build's own (it reads the picks, `context.App.type.list` and the debug channel through `context.App`, both the same app's): one context is enough.

## Bench (touched parts: birth, request; A B A B, load 2–3)
| | Sub birth | Root birth | Sub request | Root request | Held |
|---|---|---|---|---|---|
| 91d3db8c8 (A1, A2) | 53 KB | 2198 KB | 246 KB | 4081 / 4080 KB | 2.2 MB |
| a52ce34c4 (B1, B2) | 53 KB | 2200 / 2197 KB | 244 KB | 4081 KB | 2.1–2.2 MB |
Bytes unchanged (root birth +2 KB, request −2 KB, inside the bands). Times inside noise. The bench's request has no `list.add` on a null; the extra work in `Ensure` is a null check per add on a name that exists.

Mutations announced and reverted; plang-review clean.
