# allow-list: the log

The plan is `plan/start.md`. The next branch after `json-append`. Cut out of `from-outside` on 2026-12-28, whose other half (what a value sent by another plang app may be) is talked through together with the service actor.

| # | Decision | From |
|---|---|---|
| 1 | **A step that calls a goal by a name in a variable lists the goals it may call** | Ingi, 2026-12-28: "Yes, I think we have to define the allow list on the goal names" |
| 2 | **The list takes folders too:** every goal in one is allowed | Ingi, 2026-12-28: "allow some specific folder. So all goals in that folder would be allowed" |
| 3 | **The branch is only the list.** The types wait, since Ingi isn't sold on that part | Ingi, 2026-12-28: "I'm not sold on this yet", then "So this branch is basically only adding a allow list to call goal" |
| 4 | It's checked at run, since the builder can't know what the variable will hold | the architect, told to Ingi 2026-12-28 |
| 5 | The name picks from the list, and no other goal is looked for: whoever sends it knows nothing of our folders | the architect, told to Ingi 2026-12-28 |
| 6 | The name is read once, and no variable stands in the list | security's read of the plan; the architect, 2026-12-28 |
