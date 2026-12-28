# allow-list: the log

The plan is `plan/start.md`. The next branch after `json-append`. Cut out of `from-outside` on 2026-12-28, whose other half (what a value sent by another plang app may be) is talked through together with the service actor.

**Done, 2026-12-28.** What is left over is in the backlog.

**Replaced decisions**

| Replaced | By | What changed |
|---|---|---|
| 4, that nothing is known at build | 7 | a missing list is a warning after the build |
| 6, that a variable in the list is refused at build | 10 | a warning after the build, a stop at run |
| 1, for a goal of another plang | 13, 16 | such a goal needs no list, and its name is written in the step |

| # | Decision | From |
|---|---|---|
| 1 | **A step that calls a goal by a name in a variable lists the goals it may call** | Ingi, 2026-12-28: "Yes, I think we have to define the allow list on the goal names" |
| 2 | **The list takes folders too:** every goal in one is allowed | Ingi, 2026-12-28: "allow some specific folder. So all goals in that folder would be allowed" |
| 3 | **The branch is only the list.** The types wait, since Ingi isn't sold on that part | Ingi, 2026-12-28: "I'm not sold on this yet", then "So this branch is basically only adding a allow list to call goal" |
| 4 | It's checked at run, since the builder can't know what the variable will hold | the architect, told to Ingi 2026-12-28 |
| 5 | The name picks from the list, and no other goal is looked for: whoever sends it knows nothing of our folders | the architect, told to Ingi 2026-12-28 |
| 6 | The name is read once, and no variable stands in the list | security's read of the plan; the architect, 2026-12-28 |
| 7 | **A missing list is said at build too,** as a warning to the developer, never as a refusal of the llm's answer. Replaces the part of 4 that said nothing is known at build: such a step always stops, whatever the variable holds | the architect, on the test designer's question 2, 2026-12-28; told to Ingi |
| 8 | A list is always held to, also when the name is written out. A listed name whose goal isn't there answers `GoalNotFound`. The variable is read first | the architect, on the test designer's questions 3 and 4, 2026-12-28 |
| 9 | Five tests that exist change; each is in the plan's table | the architect, 2026-12-28 |
| 10 | **A variable in the list is a warning after the build and a stop at run,** never a refusal of the llm's answer. Replaces "refused at build" in 6: asked again, the llm would make a list up | the builder's point; the architect, 2026-12-28 |
| 11 | The option is a list of names (`list<text>`), not of goals. A list of goals makes each row a goal as it's written, so the `.pr` would hold an error in place of a name whose goal isn't there | the coder's find; the architect, 2026-12-28 |
| 12 | A folder means the app's own public goals: never a private goal, never one of plang's own | the coder; the architect, 2026-12-28 |
| 13 | A parent's goal picked by a variable always stops, with an error of its own that says to write its name | the architect, 2026-12-28 |
| 14 | A goal written as `%!app.goal["/start#show"]%` is found at build as it is at run, so the build doesn't warn about one that is there. The warning would come from this branch, so it's fixed here | the coder's find; the architect, 2026-12-28 |
| 15 | **A loop that recovers from an error runs its actions once more, after it has ended.** That is older than this branch and has nothing to do with the list, so it isn't fixed here: it's in the backlog. The plan's test `EachNameInALoopHasToBeListed` stood on it, so its second loop is now in a goal of its own and the error is caught on the call to that goal; what it asserts is unchanged | the builder's find, run without a list; the architect, 2026-12-28 |
| 16 | **A goal of a plang this app started needs no list,** when its name is written in the step: `call goal Question in %container%` (`%container.goal["Question"]%`). It's none of this app's goals, it runs over there, and such a goal is only made from a live link. What stands there decides: json that was sent with the same shape stops as before. With the name in a variable it stops, as a parent's goal does (13). The build doesn't warn, since it can't know what the variable holds. Until this, such a call stopped with `AllowMissing` and no list could have let it through | the tester's full run; the architect, 2026-12-28 |
| 17 | Two older tests of a sub app's event call by a variable (`PlatformStoryProbeTests` H1 and H2) get a list. H2 used to show that an upload could steer such a call to its own goal; now that stops | the architect, 2026-12-28 |
| 18 | **A root app holds 12 KB more for a request** (3,597 to 3,609 KB; a sub app 206 to 208), flat with the number of requests. Accepted for the merge: it's once for each root app. The likely reason is the new option in the app's catalog, which is a guess and not measured by its parts; the codeanalyzer breaks it down on a quiet machine, before `db` brings new actions | the codeanalyzer's bench; the architect, 2026-12-28 |

**What follows from 1:** a goal that another plang app sent, with steps of its own, isn't run by `call` at all, since it's never one of those on the list. So of what `from-outside` was for, only a sent file is still open.
