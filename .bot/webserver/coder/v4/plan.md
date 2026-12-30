# webserver, stage 2, run 1, round 2: the review's findings

Each finding is fixed at its owner, with a test seen red on the old code where behaviour changes.

| # | Pattern | Fix |
|---|---|---|
| 1 | one door | `action.Start(goal, caller, context)`, a member on the goal call: it reads the parameters in `caller` and runs in `context`. The three copies go. A plang test. |
| 2 | the value answers | `path` refuses what can't be normalized, as it refuses what isn't UTF-8 |
| 3 | the value answers | `path.IsLeaf` |
| 4 | a birth fact | a server told to stop before it runs never opens: `WebserverStopped`, 409 |
| 5 | a type lives with its owner | the channel moves to `module/webserver/channel/` |
| 6 | | measure the parts; remove what isn't needed, give the rest its reason |
| 7 | no runtime code for tests | the tests read the answer they were given |
| 8 | the value answers | `error.IsThrown`, set where a step throws |
| 9 | data flows as far as it can | a route takes the method and `unsigned` as plang's values |
| 10 | name it what it is | renames |
| 11 | a type per kind | a number in an address is its own segment |

The report's "For the architect" is not touched.
