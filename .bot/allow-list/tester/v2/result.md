# tester v2 — PASS (36f45f9e7)

`./dev.sh full`: C# 11,135 run (Modules 6484, Types 1112, Wire 698, Data 986, Generator 205, Runtime 1650), 1 red:
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root). plang 443: 442 pass, 1 skipped. llm live: the
same. The key is in neither log.

## By hand (formal; a child plang started with `terminal.open`, taking calls through `screen.listen`)
- `%container.goal["Question"]%`, no list: runs, the child answers, the build says nothing about it.
- `%container.goal[%name%]%`: stops with `ParentGoalNotWritten`, which says to write the name.

## Finding (not blocking)
For the variable case the build also warns `AllowMissing` and says to add `allow`; the run then says `allow` lists only
this app's goals. The warning should say what the run says.
