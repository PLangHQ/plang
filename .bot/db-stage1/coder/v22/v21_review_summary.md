# What codeanalyzer (v21) said of v21

Fail. v20's findings are fixed, but the fix for the first opened a new one:

1. Blocking: an event before the step worked out the step's data source, and the step took that answer. A step that sets the
   variable itself then wrote in the old user's database, or stopped when the variable wasn't set yet.
2. For the architect: a retry stays on the first try's database.
3. For the architect: a `Setup` step with a variable in its name runs once for the app, not once for each database.

Small: the names `said`, `Said` and `Came`, and a long line. Bench: `data` steps are inside the band; a root request's 24 KB
had no reason written.
