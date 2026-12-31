# v18: the codeanalyzer's findings on stage 7

Code: `c6c2738bfc`. Webserver C# tests 622 of 622 (616 before).

| # | Now | Where |
|---|---|---|
| 1 | What is counted is the place's: an address and a method. A route that takes another's place stands in the same one, and nothing leads from the old route to the new. No lock, no chain | `type/route/place/this.cs`, `type/route/this.cs` |
| 2 | One lookup over the running server's routes and the setup's: at one method the running one, then the GET | `type/route/list/this.cs` |
| 3 | The body keeps what broke it, and throws it to whoever reads that far, after what came before | `type/request/body/this.cs` |
| 4 | As many slots as the longest request takes | `type/metric/stretch/this.cs` |
| 5 | `Now` makes nothing when nothing is old | `type/metric/this.cs` |
| 6 | `turn.list.Limit` takes the number, and so does `connection`, which had the same | `type/turn/list`, `type/connection` |
| 7 | `named` is `name.list`: the names a setting is given | `type/name/list/this.cs` |

**Finding 3 isn't fixed the way the report says.** It says to let the exception out, to `Start`'s catch. Then `after request`
doesn't run, and `ABodyThatBreaksInAnotherWay_IsA500_AndWhatRunsAfterRuns` says it has to. A goal that never reads the body
answers as it did.

**Row 127 (nothing for the numbers until one is asked):** a place is about 48 bytes for each route, by its fields, not
measured. It holds the address and the method; its numbers are null until one is asked, and the test looks at that field.

**Tests, each seen red before the code:**

- `ARouteWhosePlaceWasTaken_IsLetGo`: 20 added at one address, with the setup's there and without. Red with it. The numbers
  go on through all 20.
- `ARouteIsAskedByItsAddress_WhoeverAddedIt`: the GET the setup's and the POST the running server's (red), and the other way.
- `ABodyThatBreaksOnTheWay_IsNeverReadAsWhole`: read, a 500 that is told (red: it was a 200 with the rest); not read, a 200.
- `TenKnownTimes_GiveTheirNumbers` goes to a day now, from five minutes (red at eight minutes).

The allocation in `Now`, the `number`s and the new name have no test of their own.

An older test changed: `TenThousandRoutes_HoldLittleForTheirNumbers` looks at the place's field, where the numbers are now.

**The surface golden:** the one line of `named`, now `name.list`. Nothing in the locked core changed.

**Names new here:** `route.place`, `name.list`, `body._failure`.
**Smells looked for in the diff:** creative name, second answer, split lifecycle, cross-file lock, clr leak, late stamp.

**The gate:** `./dev.sh full` on `c6c2738bfc`. Modules 9666, 1 red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`,
red in the baseline too). Types 1486, Wire 726, Data 1024, Generator 207, Runtime 1671: 0 red. plang --test 693: 692 pass,
0 fail, 0 stale, 1 skipped.
