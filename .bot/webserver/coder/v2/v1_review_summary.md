# What the codeanalyzer said of v1 (FAIL)

1. **Blocking.** `Find` handed back `GoalNotBuilt` for good when a held goal's `.pr` was gone, also when a built goal of the name stood elsewhere: a goal moved to another file, or an app's copy of a `/system/` goal removed.
2. `route.static`'s `Path` was `list<text>`, so `%name%` was a variable there and not in `route.add` and `route.remove`.
3. Small: `goal`, `held` and `there` in `Find` don't say what they are. The two numbers for one goal call's cost disagreed.
