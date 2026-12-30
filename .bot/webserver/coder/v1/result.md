# webserver, stage 1: what the seven doubts showed

Each was run: in a throwaway plang app with a sub app over the same folder (`run app`) as the request's app, or in a throwaway C# test. What stayed is named under each. Times and bytes are from the coder's container.

| | Doubt | Answer |
|---|---|---|
| 1 | `%user%` set by an event's goal is there in the page | holds |
| 2 | a called goal stays old | was true; fixed |
| 3 | `%!webserver%` is the server, and the module where there is none | holds, with two things the server has to do |
| 4 | a property on the user isn't hidden by a member | `identity` can't be a property: it has to be a member |
| 5 | `%id%(number)` is kept as written | failed with a `text`; holds with a type of the module's own |
| 6 | the app stays up, and a stop lets requests finish | stays up: holds. Finishing: only when a request's life is the server's |
| 7 | `RequireSignature.goal` | holds |

## 1. The event's variable

- **Ran:** an event bound in the maker's app (`before goal …`), its goal sets `%user%`, then `run app` with the page's goal. Also in two levels, as the plan has it: the starting app, the server's app that binds, the request's app.
- **Happened:** the page wrote the name in both. The app that bound the event didn't see the variable.
- **Means:** as the plan says. Not tried: a request's own moment, which doesn't exist yet.

## 2. A called goal

- **Ran:** `CalledGoalChangedTests`: a goal calls another, whose `.pr` changes between two calls.
- **Happened:** the old goal was found, by name, by address, and in a sub app made after the change (3 of 4 red; the fourth is the unchanged goal, which was right).
- **Fixed** in `goal/list/this.cs`, `Find`: a goal it holds goes through `Load`, the door that already asks whether the `.pr` is as it was read. No member added.
- **Costs:** one stat for each call of a held goal and no read, the same as a load of a held goal (`LoaderAsksTests.AHeldGoalCalledByItsName_AsksOneStatAndReadsNothing`). It asked the disk nothing before. One call's lookup of a held goal was 2.2 KB and about 4 µs, and is now 9.3 KB and about 23 µs (measured with and without the load). It is for every goal call, not only a server's: a `foreach` over 1,000 rows pays about 20 ms and 7 MB more. (`BirthTests` shows only +1.7 KB because its goals were never read from a file, so no stat is asked.)
- **Goes with it:** a held goal whose `.pr` is deleted is let go at the next call, which then finds the next goal of the name: one moved to another file, or the os's behind the app's own copy. With none, the call is refused; before, the deleted one still ran. A goal's own children, in its own file, are answered without a stat and stay those of the goal that is running.
- `BirthTests.AGoalFoundAgain_ReadsTheKeptGoals` got a new bound: 2,864 bytes with the lists kept, 8,576 with them made at every find (measured), so 5,700.

## 3. `%!webserver%`

- **Ran:** a stand-in for a server as a property of the app, its `setting` answering the module's; then read and written, and read again in a sub app.
- **Happened:** `%!webserver%` is the server where it is set, and the module elsewhere. `%!webserver.setting.port%` and `%!app.module.webserver.setting.port%` are one setting, read and written either way. In a sub app `%!webserver%` is the module again, and the setting isn't there.
- **Means:**
  - The server's `setting` answers the module's settings. That is an override of a virtual that is there (`item.Setting`). Without it, `%!webserver.setting.…%` breaks wherever a server is.
  - The server puts itself on each request's app; it isn't taken from the maker.
  - The setting in a request's app needs the sixth addition (a setting a sub app lacks is its maker's), as planned.
- `set %!webserver.setting.request.size% = 16 kb` builds, and stops at run with `SettingUnknown`: the module has no setting class yet. Left to stage 2, where the limits are used.

## 4. A property and a member

- **Ran:** `set %!user.identity% = "evil"`, and the same on a member the actor has (`name`). Both with a `shortcut/user.goal` of the throwaway app's own, so `%!user%` was the User actor. Without that shortcut `%!user%` is nothing yet, and the first set only makes a plain variable `!user`.
- **Happened:**
  - `%!user.identity%` isn't there today. A program can set it, and it then says `evil`.
  - `%Identity%` isn't touched by that. A program can also `set %Identity% = "evil"`: its own variable then stands before the system's, in that app only.
  - On a real member the write is refused: `ReadOnly 'actor.name' is read-only`. A member always wins over a property of the same name.
- **Means:** `identity` has to be a member of the actor, read only. As a property, any goal could change who is asking. The actor's members today are `property, name, context, channel, task`, so `data`, `ip`, `cookie`, `header` and `path` are free as properties. A program can write over those too.
- **For the architect:** decision 68 says a user's identity is who signed, and doesn't say that `%!user.identity%` becomes a member. And should `set %Identity%` be refused?

## 5. `"/product/%id%(number)"`

- **Ran:** `add route "/product/%id%(number)", call /product/Show`, built and run.
- **Happened:** with `Path` a `text`, the step stopped with `VariableNotFound: id` before the action began. With `%id%` set by the program, a `text` would have been filled in.
- **Now:** `Path` is `route.address`, a type of the module's own that is a name, as a variable is (`IName`), so the step reads nothing in it. It is kept as written with no `%id%` and with `%id% = 7`. Nothing was added to the core. Tests: `AddressTests`.
- `add static route` holds a list of them, so `"/img/%id%/**"` is kept as written there too.
- **Means:** an address can't come from a variable: `add route %page.url%, …` takes the words `%page.url%` as the address. Stage 2 should refuse an address that doesn't start with `/`. The one exception is `add static route %files%`, where the variable is the whole list.
- The first name I gave the type, `address`, took that word from every app with an `address.schema.json`. The tests caught it.

## 6. Staying up, and stopping

- **Ran:** `call Serve in parallel` in an app whose goal then ends. A page of one second in a sub app, with every actor cancelled as Ctrl+C does, the page's app made in two ways. Ctrl+C and SIGTERM sent to a running plang.
- **Happened:**

| | |
|---|---|
| the goal has ended, a task runs | the app stays up until the task ends |
| the request's app made from the starting actor, stopped | the page is cut at once |
| the request's app with a life of its own, stopped | the page ends whole, then the app settles |
| the same, past the wait | cut when the wait is over |
| Ctrl+C | the run ends in order |
| SIGTERM (what systemd and docker send) | the process dies at once |

- **I'd make the server one of the starting actor's tasks.** `Settle` waits for it already, `stop webserver` and Ctrl+C both arrive as its cancel, and what it does when cancelled (takes no more, waits `stop.wait`, then cuts) is awaited to its end. Nothing new in the core.
- **A request's app takes its life from the server,** never from the actor that started it. The third origin, a request (68), answers that in `Shutdown()`.
- **SIGTERM** has to be taken in `PlangConsole/Program.cs`, as Ctrl+C is, or every restart of a server cuts its requests. It isn't in the plan.

## 7. `require signature` in an event

- **Ran:** `before goal /seven/order/*, call /system/webserver/RequireSignature`, with the goal that ships in `os/`.
- **Happened:** the run ended with the goal's own error (`NotBuiltYet`, 501) and the page never ran.
- **Means:** as the plan says.

## The words, built once each

The builder measures them. I built each step of the brief's table once, to see that none is impossible. 20 of 24 came as the table says, and one more after a fix:

| Step | Came | |
|---|---|---|
| `add route … to webserver plang.is` | the server was dropped, with no error | fixed: a server is selected by its host, as a goal is by its name. Right in `route.add`, `route.static`, `route.remove` and `webserver.stop` |
| `set layout "/ui/layout.html"` | `%!webserver.setting.layout%`, should be `%!ui.setting.layout%` | the builder's |
| `before request to /order/**, /admin/**, require signature` | `webserver.require(…, Path=[…])`, refused | the builder's |
| `set user as developer` | refused: `%user% isn't in the step` | the builder's; there is no `%!user%` before stage 3 |

## Which tests stayed

`CalledGoalChangedTests`, one test in `LoaderAsksTests`, `AddressTests`, `NamedByHostTests`. The plang app and the C# probes for 1, 3, 4, 6 and 7 are gone.

## The keys

Both keys were saved in the throwaway app; the first command ended in the expected `MissingLlmKey`, and the second only went through with `--app.setting.create=true` given again. The app `os/` can't be built here: `SettingSignatureInvalid`, the identity row in `os/.data` doesn't verify. I left it alone. `RequireSignature.pr` was therefore built in the throwaway app, at the same path, and copied unedited.
