# file-in-text: the architect's log

## 2026-12-29: the plan, drafted while equal-and-empty is reviewed

A small branch of three parts, after `equal-and-empty` and before `no-reflection`. Found through Cut3: a text puts in an unread file as its path. The plan is `plan/start.md`, its proof `plan/start.goal`.

| Part | What | Status |
|---|---|---|
| 1 | a file in a text is its content | drafted |
| 2 | a folder is its path | drafted, Ingi's yes |
| 3 | `exists` asks the value | drafted, two additions in the core asked of Ingi |

### Decisions

**Ingi's:**

1. **`if %path% exists` asks the disk, and the type answers** (2026-12-29, through plang-orchestrator: "the [path] type should know how to answer that question. And yes, if the file exists on the drive, it should answer true").
2. **A folder always shows its path, from the app's root, also written out** (2026-12-29, through plang-orchestrator: "the output of [%dir%] would always be the path of the folder"; "Yes it should show the path (from app root, so it starts with /) on write out").

**The architect's:**

3. **A text shows what `write out` shows.** It follows from app-systems 335 (Ingi: `write out %file%` prints the content). An image in a text is then `[70 bytes]`, also before it's read; to tell Ingi.
4. **`is set` and `exists` are two questions.** Both are built as `variable.exists` today; asked of the disk, `if %path% is set` would say no for a missing file. `variable.exists` keeps "is set", and `exists` is an operator beside `isempty`.

### Checked against each other

1 to 4 hold together: 2 is an exception to nothing, since `write out %dir%` shows the path too, so 3 covers a folder.
