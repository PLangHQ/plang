# file-in-text: the architect's log

## 2026-12-29: started, on runtime2 8b03d0c29

The lighter way, two hours, one review at the end. It's a small branch: three behaviours, one addition in the core with Ingi's yes (`Exists` on `item`; two at the start, see 6), and nothing built on them that would be hard to take back.

## 2026-12-29: the plan, drafted while equal-and-empty is reviewed

A small branch of three parts, after `equal-and-empty` and before `no-reflection`. Found through Cut3: a text puts in an unread file as its path. The plan is `plan/start.md`, its proof `plan/start.goal`.

| Part | What | Status |
|---|---|---|
| 1 | a file in a text is its content | built and read, in review |
| 2 | a folder is its path | built and read, in review |
| 3 | `exists` asks the value, `is set` has its own action | built and read, in review; the teaching is going in |

### Decisions

**Ingi's:**

1. **`if %path% exists` asks the disk, and the type answers** (2026-12-29, through plang-orchestrator: "the [path] type should know how to answer that question. And yes, if the file exists on the drive, it should answer true").
2. **A folder always shows its path, from the app's root, also written out** (2026-12-29, through plang-orchestrator: "the output of [%dir%] would always be the path of the folder"; "Yes it should show the path (from app root, so it starts with /) on write out").

3. **`exists` and `is set` stay two questions** (2026-12-29: "Okay, I agree", to the architect's suggestion). He had asked if it isn't too thin a line, close to a strict syntax. Only a path, a file, a folder and a url tell them apart; the example that settled it is `if %output% is not set, set %output% = 'result.txt'`, with a path whose file isn't written yet. It brings the two additions he was shown just before: `Exists` on `item`, and the operators `exists` and `notexists` (which 6 replaced, with his yes).

**The architect's:**

4. **A text shows what `write out` shows.** It follows from app-systems 335 (Ingi: `write out %file%` prints the content). An image in a text is then `[70 bytes]`, also before it's read; to tell Ingi.
5. ~~`variable.exists` keeps "is set", and `exists` is an operator beside `isempty`.~~ Replaced by 6.
6. **`exists` stays the action `variable.exists`, and "is set" gets its own, `variable.defined`** (after the coder's trace, 2026-12-29; Ingi's yes the same day, through plang-orchestrator: asked if his "ok" meant option 1, `variable.defined`, he answered "Yes"). It replaces the operators he had said yes to. An operator never sees a variable that was never set: `Missing` stops the action first. The action takes a name, so it does. It takes no operator, no new member on an option, and nothing for an unread literal. The words a developer writes are the same, and so is decision 3.
7. **An option that takes a path takes a folder's path** (`path`'s own `Create`). The plan said `list files in %dir%` works today; it doesn't. A file there still gives its content: a file may hold a path, so what it should mean is Ingi's (backlog).
8. **A folder reads back what it writes:** a text, in `directory`'s own `Create`.
9. **`if %dir%` for a folder that's gone or refused is a no,** as for a path, where it was an error.
10. **`exists` gives a refusal whole;** a check that couldn't be made is not a no. `file.exists` and a path's own truth answer no as before (backlog).
11. **The one evaluator is `Evaluate(operator, left, right, context)`,** beside `Operands`; no operator is Left's own truth. `if`, `elseif`, `compare` and `assert.compare` ask it.

12. **An image and a value nobody has read answer `exists` themselves too:** the image asks its path while it's unread; an unread value (a path inside a `.plang` file) answers as what it reads into. Without it the same question answers yes before a read and no after. json content says yes itself, unparsed: no json stands for a place. Three overrides, no new member; Ingi is told.
13. **Row 2's `%t%` line goes from its two tests.** The plan speaks of the variable that is read. That a failed `set` leaves its own variable holding the failure is older than the branch (backlog).
14. **`MadeOfNothingTests`' row `("directory", "/")` goes:** 8 turned it around, and `FolderIsItsPathTests` claims the new answer.
15. **The core's surface is re-pinned** for `Exists` on `item` and its overrides (3, 12), for `directory` without `Listed`, `Open` and `Value` (2), and for the action `variable.defined` (6).

16. **The teaching goes in as counted fourth** (plang-builder, 1cb981c08): 17 of 18 sentences 10 of 10, `if %order% does not exist` 8 of 10; its misses are built as `defined`, the same answer for everything but a path, a file, a folder and a url. Part of the cause was the examples: `defined`'s were all on `%x%` and `exists`' all on `%report%`, so the name told them apart. With one name in both, `if %x% does not exist` went from 4 to 10 and `%order%` from 3 to 8.

17. **The review of the C# passed** (34780cc99). 1: the catch in `Data.IsEmpty` goes, since it left the variable failed. 2 and 3: the design, told to Ingi (a path built from a file variable holds its content; `throw "cannot use %c%"` with a file that's gone stops on `NotFound`, not on the developer's own error; a url in a text is fetched). 4: backlog. 5: the comments are fixed; `LoadAssemblyAsync` waits on Ingi's list. An app's own evaluator written for the old three methods won't load: accepted.

18. **The review of the teaching passed** (2003ee71d). T1 is counted before the gate, since it could be a step that built right before the branch (`if variable %total% is empty`); T2 to T4 and what is said twice are in the backlog.
19. **Two plang tests got other words:** `AValueThatIsThereExists` counts no more (an `if` whose body holds `+ 1` doesn't build; backlog), and `AFolderWrittenOut` claims what the goal got, put into a text, since a channel's goal gets the value itself and no step makes a file a channel. Write out itself is held by the C# test.

### Checked against each other

1 to 16 hold together, 5 replaced by 6. 12 follows from 3 and 10; 14 from 8. 2 is an exception to nothing, since `write out %dir%` shows the path too, so 4 covers a folder; 7 and 9 follow from 2: a folder behaves as its path. 3 holds whichever way 6 goes, and with `never-set`: asking about a variable that isn't there is no error. 10 agrees with "`assert` and `if` never judge a value they couldn't read".
