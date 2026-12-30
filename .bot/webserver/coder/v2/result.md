# v2: what was changed

| Finding | Done | Seen red |
|---|---|---|
| 1. a gone `.pr` hides a built goal | `goal/list/this.cs`: `Load` lets the held goal go (`Remove`, private); `Find` asks the name again until a goal of it loads | `ACalledGoalMovedToAnotherFile_IsFoundThere`, `TheAppsCopyOfASystemGoalRemoved_TheOssIsFound` |
| 2. `route.static` | `Path` is `list<route.address>`; `goal/step/action/this.cs`, `Variable`: a list of names written out in the step reads no variable, one that is a variable whole still does | `ANameInAStaticRoutesAddress_IsKeptAsWritten` |
| 3. names | `stem` for the text, `goal` for the goal; `held` stays only in `Load`, for the one the list holds | |
| 3. the cost | one call's lookup: 2.2 KB and 4 µs before, 9.3 KB and 23 µs now | |

Kept, with a test each (green before too): a goal no longer built is refused, and found again once it is; one whose `.pr` doesn't read says why and isn't passed over.

**The builder's words after the type change,** live, three times: seven steps of `add static route`, `add route` and `remove route`, all right in all three, `%id%` kept as written.

**The surface golden** moved by one line, `route.static`'s `Path`. No member was added to the core.

**Not changed:** the two the review leaves to later stages (`Expires` without a cookie, `Signature=%flag%`). The dot-folder test in `goal/list/this.cs` is in the backlog.

**Smells checked on this diff:** split lifecycle was finding 1, and `Add` and `Remove` now hold the row's whole life under one gate; fork was finding 2; creative name was finding 3. No other hit. New names: `Remove` (private), `stem`, `named`.
