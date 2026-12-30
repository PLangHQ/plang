Step text: `after %count% is set, call Log`
Formal: `on.event(Event=%!app.variable["count"].on.set%, When="after", Action=goal.call(Name="Log"))` — a variable the step names is `%!app.variable["count"]%`: its own moments, not its value's (`%count.on…%`).

Step text: `before each goal call LogBefore`
Formal: `on.event(Event=%!app.type.goal.on.start%, When="before", Action=goal.call(Name="LogBefore"))`

Step text: `before each goal, call Audit, not in sub apps`
Formal: `on.event(Event=%!app.type.goal.on.start%, When="before", Sub="none", Action=goal.call(Name="Audit"))` — the event stays in this app; its sub apps don't take it in.

Step text: `before each goal in api/*, call Count`
Formal: `on.event(Event=%!app.goal["api/*"].on.start%, When="before", Action=goal.call(Name="Count"))` — the goals under the `api/` folder beside the goal this step is in; `/api/*` would be from the app's root.

Step text: `before goal Process, call Prepare`
Formal: `on.event(Event=%!app.goal["Process"].on.start%, When="before", Action=goal.call(Name="Prepare"))` — a goal the step names is `%!app.goal["Name"]%` (its bare name), not `%!app.type.goal%`, which is every goal.

Step text: `before request, call CheckVisitor`
Formal: `on.event(Event=%!webserver.request.on.start%, When="before", Action=goal.call(Name="CheckVisitor"))` — every request the web server answers; `after request` is the same event with `When="after"`.

Step text: `after request to /api/**, /feed/**, call Count`
Formal: `on.event(Event=%!webserver.request["/api/**"].on.start%, When="after", Action=goal.call(Name="Count")); on.event(Event=%!webserver.request["/feed/**"].on.start%, When="after", Action=goal.call(Name="Count"))` — two addresses, two events.

Step text: `before request to /account/**, require signature`
Formal: `on.event(Event=%!webserver.request["/account/**"].on.start%, When="before", Action=goal.call(Name="/system/webserver/RequireSignature"))` — an event runs a goal, and this goal requires the signature; `require signature` alone in a step is `webserver.require`.

Step text: `before the app starts, call Say`
Formal: `on.event(Event=%!app.on.start%, When="before", Action=goal.call(Name="Say"))` — the app itself is `%!app%`; its start is `%!app.on.start%`.

Step text: `after action llm.query, call ShowCost`
Formal: `on.event(Event=%!app.module.llm.query.on.start%, When="after", Action=goal.call(Name="ShowCost"))` — an action the step names as module.action is `%!app.module.<module>.<action>%`, not `%!app.type.action%`, which is every action.

Step text: `after step call TrackAfterStep`
Formal: `on.event(Event=%!app.type.step.on.start%, When="after", Action=goal.call(Name="TrackAfterStep"))`

Step text: `before each llm.query, cache for 1 hour`
Formal: `on.event(Event=%!app.module.llm.query.on.start%, When="before", Action=on.cache(Duration="1h"))` — said of every run of an action, a cache (or a deadline) is bound to its start; it isn't a clause of this step, which does no work of its own.

Step text: `before each file action, call Count`
Formal: `on.event(Event=%!app.module.file.on.start%, When="before", Action=goal.call(Name="Count"))` — each action of a module the step names is that module's start, `%!app.module.<module>.on.start%`; not each step.

Step text: `after each http action, call Meter`
Formal: `on.event(Event=%!app.module.http.on.start%, When="after", Action=goal.call(Name="Meter"))`

Step text: `before action file.read call OverrideFileRead`
Formal: `on.event(Event=%!app.module.file.read.on.start%, When="before", Action=goal.call(Name="OverrideFileRead"))`

Step text: `after action output.write call CaptureWrite`
Formal: `on.event(Event=%!app.module.output.write.on.start%, When="after", Action=goal.call(Name="CaptureWrite"))`

Step text: `after each goal call LogAfter, level="info"`
Formal: `on.event(Event=%!app.type.goal.on.start%, When="after", Action=goal.call(Name="LogAfter", Parameter=[{level: "info"}]))`

Step text: `before write on "audit" channel call ApprovalGoal`
Formal: `on.event(Event=%!channel.audit.on.write%, When="before", Action=goal.call(Name="ApprovalGoal"))`

Step text: `on ask on "input" channel call CaptchaGoal, write to %event%`
Formal: `on.event(Event=%!channel.input.on.ask%, When="before", Action=goal.call(Name="CaptchaGoal"))` — the trailing `write to %event%` is its own action.

Step text: `on error 404 in any action, write out "missing"`
Formal: `on.event(Event=%!app.type.action.on.error%, When="before", Action=on.error(Status=404, Recovery=[output.write(Data="missing")]))` — an `on error …` that leads the step and says where it holds ("in any action") binds the clause on every action's error: an event, not a clause of an action in the step (the step has no action of its own).

Step text: `on error key 'PermissionDenied' in action permission.check, request permission for %!error%, then retry`
Formal: `on.event(Event=%!app.module.permission.check.on.error%, When="before", Action=on.error(Key="PermissionDenied", RetryCount=1, Order="GoalFirst", Recovery=[permission.request(Error=%!error%)]))` — "in action <module>.<action>" binds that one action's error, `%!app.module.<module>.<action>.on.error%`; "in any action" is `%!app.type.action.on.error%`.

Step text: `on click on #window.bot, call ShowClaude`
Formal: `on.event(Event=%!screen.element["#window.bot"].on.click%, When="after", Action=goal.call(Name="ShowClaude"))` — `#…` in a step is an element of the screen in play, `%!screen.element["#…"]%`: a window's own part (`#window.bot` is its ☰, `#window.save` its save tool) or a page's id. The call reads `%!event!item%` (the element) and `%!event!data%` (the click: its window, where).
