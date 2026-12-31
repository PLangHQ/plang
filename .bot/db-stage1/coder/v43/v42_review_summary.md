# What codeanalyzer said of v42 (its v38, FAIL)

1. A saved event on a table of one data source came back on that table of every one.
2. `%!db.table["items"].on.start%` and the like bound with success and never ran; the same on a column.
3. `on.event`'s build refused an event on a goal that isn't built yet, as on a first build.
4. No test for a table that is changed after a step was looked at.
5. `db/event/this.cs` asked one question in seven places, with four overloads of `Is`.
6. One open database holds 1.3 KB more. Say which part, and drop it or give the reason.
