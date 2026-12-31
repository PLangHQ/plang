# What codeanalyzer said of v44 (its v40, FAIL)

The fix of v39 holds. One finding, in `Cover` (`goal/step/this.Validate.cs`), first met by the builder (its v21): a step written in words that holds a
variable was refused when the right answer has it inside an event's path. `after insert into items in data source users/%user.id%` built as
`%!db.source["users/%user.id%"].table["items"].on.insert%` was told that `%user.id%` isn't in the answer. The other way too: a variable inside a path
that the step doesn't name passed.
