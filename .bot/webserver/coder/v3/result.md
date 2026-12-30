# webserver, stage 2, run 1

The code is `a268af77d`, and `5d6c8113a` with what the gate found.

## What runs

```
GET /product/5
  code/Kestrel.cs            the only file that knows ASP.NET: hands on the method and the raw target
  type/webserver  Answer     one request, held until all it started has ended
  type/request    Respond    path → route → 400, 404, 405 and Allow, 401; no app is made for any of these
  type/path                  the address, decoded once and settled: the route and %!user.path% ask this one
  type/route/goal            the values the address gives, then the goal call as the step wrote it
  origin/request             the request's app: who asks, where output goes, whose cache checks a signature
  app/channel/type/request   output is the answer: a dict or list as json, else text; ask is refused
```

- **Life.** The server is a task of the actor that started it. Its app and its requests live by the server's own token, so a Ctrl+C, a SIGTERM or `stop webserver` lets what runs finish for `stop.wait`, then cuts it.
- **Errors.** A thrown error answers with its own status, any other with 500. The answer holds nothing else, and the whole error is on the `error` channel.

## Settled here, to be said no to if wrong

- **An error nobody threw is a 500, not its own status.** The brief says "its status", but a missing goal is a 404 to plang, and `OnlyANumber` in run 2 expects a 500.
- **A certificate is refused as `NotBuiltYet`** (https is stage 6), never served as plain http.
- **A value stands alone between two slashes** (`/a/%x%`, never `/a-%x%`), and is a text, a number, a bool or a datetime. `*`, `?`, `#`, `\` and a lone `%` in an address are refused.
- `/x/../order/5` is `/order/5`; above the root is a 400.
- A route's call parameters are read at each request; those of `on start call` when the server starts.
- `stop webserver` in a page's own goal answers at once: it can't wait for itself.
- With no `host` and `port 0` it listens on 127.0.0.1 only; another port also on `::1`. A host that is a name listens on all the machine's addresses.
- `max` and `timeout` on a route are taken and do nothing yet.
- Removing a route removes every method's at that address.
- A key with no certificate is refused, `CertificateMissing`, 400.

## For the architect

1. **`AListOfAddresses_TakesOneFromAVariable` is red and stays so until files are served.** Its comment says both addresses answer, and the brief keeps `route.static` at `NotBuiltYet`. I wrote the body as the comment says. What the brief asks of the list is tested by `OutTests.AStaticRoutesList_TakesAVariable`, green.
2. **plang now needs the ASP.NET runtime on the machine**, not only .NET's: `PLang.csproj` has the framework reference the brief asks for, and it is in the console's runtime config.
3. **A connection whose body never comes** is held by Kestrel for some seconds after the 401 is sent. For security.
4. `os/` can't be built as an app here: `SettingSignatureInvalid` on `os/.data`. `user.pr` was built at the same path in a throwaway app and copied unchanged.
5. In the backlog: two apps on one folder that both ask first for the app's identity make one each.

## What an app's birth costs

Measured on planghost (i5-11300H, 8 cpus) under a load of 60 to 70, so the times are rough.

| | Root app | Sub app |
|---|---|---|
| before (`daa6c732f`) | 2,039 KB, 24.5 to 28.5 ms | 35 KB, about 0.17 ms |
| before, with only the ASP.NET reference added | 2,039 to 2,042 KB | |
| after (`a268af77d`) | 2,085 KB, 24.6 to 27.2 ms | 35 KB, about 0.17 ms |

ASP.NET costs a birth nothing; the 46 KB is this run's own code. Most likely it is the new classes in the type list a root reads, but I did not break it down.

## Tests

- The bodies of run 1's rows are written, on a real port except where a row needs none (`ServerFixture.cs`). New: `OutTests` (what a goal writes, what an error says, 405, the static list), and one in `CalledGoalChangedTests` for a sub app that lives on.
- `LoaderAsksTests` and `SubAppSettingTests` changed: a held goal asks nothing right after a load, as the brief says; and the second read its setting by a path through the variable store, which takes root names only.
- The signal test starts plang with SIGINT's default: a program a script starts in the background ignores it, and the test then waited for ever.
- The first run with the keys went as the instructions say: `MissingLlmKey`, then a saved build.
- Existing tests changed because the surface or the rule did:
  - `CallCostSecurityProbeTests` S2: a setting a sub app hasn't got is now its maker's (68), so its last read expects the maker's. It is renamed to say so. **For security to look at.**
  - `NavigableFactsTests`, `AllowListTests`, `EveryTypeTests`: the new members and types are named.
  - The surface golden is re-pinned (68).

## The gate

`heavy ./dev.sh full` on `5d6c8113a`. After it, only reports.

| Suite | Total | Red |
|---|---|---|
| Modules | 7379 | 70 (baseline: 127 of 7365) |
| Types, Wire, Data, Generator, Runtime | 1311, 714, 990, 207, 1681 | 0 |
| plang --test | 597 | 0 (566 pass, 1 skipped, 30 stale: no `.pr` yet, the builder's) |

The first gate, on `a268af77d`, had seven reds of mine; `5d6c8113a` fixes them.

**Not run 2's (2):**

- `AListOfAddresses_TakesOneFromAVariable`: point 1 for the architect.
- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: red in the baseline too, the container runs as root.

**Run 2's stubs, still red (68):**

| Test | Rows |
|---|---|
| `ACachedStepInAPage_RunsForEachRequest` | 1 |
| `ACookieIsSafeUnlessTheStepSaysOtherwise` | 2 |
| `AFailingErrorChannel_DoesNotStopTheServer` | 1 |
| `AFormsNames_AreNames_NeverAPath` | 3 |
| `ALineBreak_IsRefused` | 5 |
| `APatternCoversTheFolderItNames_WhateverTheCase` | 4 |
| `ARoutesOwnSize_ReplacesTheSetting` | 2 |
| `ASecretWrittenOut_IsMasked` | 1 |
| `AfterTheFirstWriteOut_TheHeadOfTheAnswerIsRefused` | 4 |
| `AnAddressUnderAGuardedFolder_RunsTheEvent_OrIsA400` | 6 |
| `AnErrorAfterAWrite_EndsTheAnswer_AndIsOnTheChannel` | 1 |
| `AnErrorInARequestEvent…` | 2 |
| `AskInAPage_IsRefused_NoSnapshotLeaves` | 1 |
| `Head_IsTheHeadersAlone` | 1 |
| `JsonThatDoesNotRead_IsA400` | 2 |
| `Options_IsA405_SayingTheMethods` | 1 |
| `TheSizeIsCountedAsItComes_AndAsItUnpacks` | 4 |
| `TheTimeHoldsTheWholeRequest` | 4 |
| `TheVisitorSeesTheThrown_ElseOnlyANumber` | 4 |
| `TwoRequestsAtOnce_EachHasItsOwn` | 4 |
| `WhatIsWritten_IsSentAsWhatItIs` | 6 |
| `WhatNeedsAPersonsYes_IsRefused_NobodyIsAsked` | 2 |
| `WhatOneRequestSets_TheNextDoesNotSee` (what `LoadUser` set) | 1 |
| `WhatWasSent_IsReadByWhatItIs` | 6 |
