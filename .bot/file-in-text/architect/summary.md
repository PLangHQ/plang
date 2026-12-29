# file-in-text: the architect's log

## 2026-12-29: started, on runtime2 8b03d0c29

The lighter way, two hours, one review at the end. It's a small branch: three behaviours, two additions in the core with Ingi's yes, and nothing built on them that would be hard to take back.

## 2026-12-29: the plan, drafted while equal-and-empty is reviewed

A small branch of three parts, after `equal-and-empty` and before `no-reflection`. Found through Cut3: a text puts in an unread file as its path. The plan is `plan/start.md`, its proof `plan/start.goal`.

| Part | What | Status |
|---|---|---|
| 1 | a file in a text is its content | drafted |
| 2 | a folder is its path | drafted, Ingi's yes |
| 3 | `exists` asks the value | drafted, Ingi's yes |

### Decisions

**Ingi's:**

1. **`if %path% exists` asks the disk, and the type answers** (2026-12-29, through plang-orchestrator: "the [path] type should know how to answer that question. And yes, if the file exists on the drive, it should answer true").
2. **A folder always shows its path, from the app's root, also written out** (2026-12-29, through plang-orchestrator: "the output of [%dir%] would always be the path of the folder"; "Yes it should show the path (from app root, so it starts with /) on write out").

3. **`exists` and `is set` stay two questions** (2026-12-29: "Okay, I agree", to the architect's suggestion). He had asked if it isn't too thin a line, close to a strict syntax. Only a path, a file, a folder and a url tell them apart; the example that settled it is `if %output% is not set, set %output% = 'result.txt'`, with a path whose file isn't written yet. It brings the two additions he was shown just before: `Exists` on `item`, and the operators `exists` and `notexists`.

**The architect's:**

4. **A text shows what `write out` shows.** It follows from app-systems 335 (Ingi: `write out %file%` prints the content). An image in a text is then `[70 bytes]`, also before it's read; to tell Ingi.
5. **`variable.exists` keeps "is set", and `exists` is an operator beside `isempty`,** so an `if` and an `assert` ask it alike. Both are built as `variable.exists` today.

### Checked against each other

1 to 5 hold together: 2 is an exception to nothing, since `write out %dir%` shows the path too, so 4 covers a folder. 3 and 5 hold with `never-set`: asking about a variable that isn't there is no error.
