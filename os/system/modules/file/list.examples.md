Step text: `list files in docs/ recursive, write to %files%`
Formal: `file.list(Path="docs/", Recursive=true)`

Step text: `list files in %folder%`
Formal: `file.list(Path=%folder%)` — `Recursive` is absent because the step does not ask for it.

Step text: `list files in photos/ recursive, write to %files%, then write out which folders were skipped`
Formal: `file.list(Path="photos/", Recursive=true); variable.set(Name=%files%, Value=%!data%); output.write(Data=%files!skipped%)` — the folders it didn't look in are on the answer itself, `%files!skipped%`, so no second search for them.
