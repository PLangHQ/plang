# webserver stage 4, round 2 (v12)

All four findings of the codeanalyzer's v10 are fixed, and its three smaller ones. Code: `fa6d3453f`.

## What was fixed

1. **A `:` in a name.** `IsGoal` judges every part of a name between `:`, each trimmed. `/a:b.goal`, `/a:b.goal:c` and `/x:y.pr` are in `NeverSentTests`, seen red (200) first.
2. **The request's time** is `type/request/time`. It runs from its birth; `Stand()` is a hold that gives back what was left, however the send ends. The time of what runs after a request is one too.
   `WhatTheGuardStarted_HasWhatIsLeftOfTheTime_HoweverTheSendingEnds` holds it, both seen red first. A guard uses 2 of 3 seconds and leaves work running:

   | The sending | Work cut at | Before |
   |---|---|---|
   | throws | 3 s | never (it ended by itself at 6 s) |
   | takes 2 s | 5 s, and what it does at 4 s is done | not yet at 6 s |

3. **Two kinds of file.** `type/file` is what both share, and what a goal writes out. `type/route/static/file` is the static route's: which of the app's files it may be, `Cache-Control`, `Vary`, the tag, the time, 304, `If-Range`, that it is all of the answer, and that the time stands for it. Nothing asks whether a cache is null, and `isTimed` is gone.
4. **One place makes a file ready.** `file.Found()` asks the gate and the disk once, whoever asks first. `request.Send(file, context)` asks it before the answer is held. The channel and the route hand over a file and nothing else.
5. **Smaller:** the headers of a message and of an answer are `type/header/list`, asked by name (`Message.Header["Range"]`), so nobody else looks one up. `says`, `said` and `found` are gone from `type/file`. `IsSent` asks the path whether it is under the root, and measures no lengths.

## Small things I settled

- **A file the disk can't tell of** (an I/O error, a link changed since it was judged) is on the `error` channel now. Before, a static route answered 404 and told nobody. One that isn't there, or is never sent, still says nothing.
- **A guard that uses nearly all the time** leaves nearly none for after the file. If it runs out as the file ends, the visitor has the whole file, and the `error` channel says `RequestTimeout`.
- **`message.Header` is a `header.list`** where it was a plain sequence. `message` is the module's own class, which a web server's provider derives from; Kestrel is the only one.

## OBP

Patterns: a type per kind, decided at birth (`route/static/file`); the first asker loads it (`file.Found`); one door (`request.Send`); one question, one answer, on the element (`header.list`).

Smells checked against the diff: glued name, creative name, naked collection, middleman, stored twice, split lifecycle, flat copy, stray helper, broken seal, opened box, late stamp, envelope, fork, second answer, eager placement, verb+noun. One to name: `file.Stat` is set when the file is found, by the file itself.

New names, all in the module: `type/header/list`, `type/request/time` (`Stand`, `Source`, `Token`), `type/route/static/file`, `file.Found`, `file.IsTimed`, `file.IsWhole`, `file.HasPart`, `file.Fits`, `request.Message`.

**Locked core:** nothing added or changed.

## The gate

`./dev.sh full` on `fa6d3453f`; what follows it is only reports.

| Suite | Total | Red |
|---|---|---|
| Modules | 8319 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (red in the baseline too) |
| Types, Wire, Data, Generator, Runtime | 1452, 721, 987, 207, 1691 | 0 |
| plang --test | 640 | 0 (639 pass, 1 skipped, 0 stale) |

The Modules suite took 2 m 06 s where `dev.sh` expects about 43 s. I haven't looked into why; the new time test is about 7 s of it.
