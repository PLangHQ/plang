# equal-and-empty: the architect's log

**Merged into runtime2 2026-12-29, 19:27: 8b03d0c29.** Last gate on cc116707f: C# 11,912 with the 1 known red, plang 541 of 542 (1 skipped), live llm 13 of 13.

## 2026-12-29: the plan, from the talk with Ingi

One branch in three parts (Ingi: "Can we do 1, 2, and 3 all in one?"): `\%`, equal and empty, and tests for the modules that have none. The plan is `plan/start.md`, its proof `plan/start.goal`. Ingi had stopped all work on this machine the same day; he said yes to starting part 1 ("Yes, do that"). `no-reflection` stays stopped.

| Part | What | Status |
|---|---|---|
| 1 | `\%` is a plain `%` | green on fdd4e5da4: C# 11,598 with the 1 known red, plang 492 of 493 (1 skipped), live llm 13 of 13 |
| 2A | equal and empty, on the values | green, with decision 38 in (table, code and image say themselves whether they're empty) |
| 2B | one `assert.compare` | done: every goal is built with it (1,151 asserts), the ten are out. The review of the whole branch passed (64). Left: its five small things, the tests' move, docs, the last gate, the merge |
| 3 | tests for eight modules | 20 tests, green; not tested: decisions 43 and 45 |

### Replaced decisions

| Was | Now | What changed |
|---|---|---|
| app-systems 463: `is empty` is "not truthy" | 2, 3 | 0 and false are not empty. A bare `if %x%` is as it was |
| `schema` 66: an image not read yet equals only itself | 6 | only for .NET's `Equals`. A step's `equals` reads it |
| 12: the text is kept as written, also in the `.pr` | 25 | only a text that also holds a variable |
| 31: the Data asks its value twice | 39, 41 | once, of what it opens to; a file has no answer of its own |
| the plan: an image's `Equals` and hash go by its bytes | 33 | only `Order`; a step's `equals` is as Ingi decided (6) |
| 13: formal keeps the `\` as the step has them | 25 | a plain text writes itself so that it reads back |
| 19: `IsTemplate` on the parser and on `item` | 25 | Ingi: "No, it's not okay to add this" |
| 21: a value from outside keeps its `\` | 26 | its `\%` is a `%`; still no variable is filled in |
| 44: `module.add` gets a DLL of its own | 45 | no module built outside plang compiles; it has no plang test |
| backlog: `assert.isEmpty` or `equals ""` for "is empty" | 9 | one `assert.compare` with `isempty` |

### Decisions

**Ingi's:**

1. **`\%` is a plain `%` in any text of plang**, as in v0.1. His yes covers the parser, which is in the locked core.
2. **0 and false are not empty** (2026-12-29: "0 is not empty and false is not empty").
3. **The Data answers whether it's empty, by asking its value** ("data asks each type if it's empty, and each type should know how to actually answer that question"; "The table looks right").
4. **A file is read to know** ("0 bytes is not gonna work. So I guess we have to read the file to find out").
5. **A path equals a text that names the same place, and the path compares** ("paths should know how to compare those two different looking paths, even though they are the same").
6. **Two images with the same bytes are equal** ("Yes, it should be the same since the bytes are equal").
7. **`AreEqual` goes** ("Yes, let's remove our equal").
8. **`Order` and `Equals` ask one place that compares** ("equals should just call order and check if it's 0"; it can't call `Order`, which may wait and needs a context; shown to him with `datetime`: "Yes, let's do this").
9. **One `assert.compare` with `if`'s operators, in place of the ten** (2026-12-26), with every test that asserts built anew.
10. **Plang tests for the eight modules** (2026-12-26, "Yes").

**The architect's:**

11. **A `\` counts only right before a `%`;** `\\%` is a `\` and then the `%` as usual. Otherwise `C:\` before a variable couldn't be written.
12. **The text is kept as the step wrote it, and the `\` goes where its variables are filled in.** Taking it away at the build would leave a `.pr` that says `%apple%`, which formal and `Cover` read as a variable.
13. **Formal keeps the `\` right before a `%` as the step has them,** neither doubled nor halved. As JSON, `\%` can't be read, and `\\%name%` becomes `\%name%`, the same as a plain `%`. So `"C:\\%name%"` says what it says today.
14. **A file of 0 bytes is empty whatever its format,** so a `.json` of 0 bytes doesn't fail.
15. **`is null` is taught as `is empty`.** It follows from Ingi's "the intent of that is both null and \"\"" (2026-12-24) and "say empty, never null"; he hasn't said yes to this one itself, and is told. Measured by the builder (10 first answers each): `is null` builds `==` null 10 of 10 today, and `isempty` 10 of 10 when it stands in the empty row; `is empty` stays right. It goes in after the coder's part 2A. Built goals aren't rebuilt for it.
16. **`contains` on a path and a guid asks the letters,** as `starts with` does. Told to Ingi.
17. **2B waits for `option-read`,** and its price is told to Ingi before all 495 goals are built.
18. **The lighter way: one review and one merge, at the end** (Ingi, 2026-12-29: "Why not just do that in the end?"). The architect had planned a review and a merge for each part. Each part still ends with its own tests green.

**From the coder's trace of part 1** (2026-12-29, by reading):

19. **"Must be filled in" is asked by `IsTemplate`,** on the parser and on the value, not by `HasVariable`. Two internal members on the locked core: open, asked of Ingi.
20. **`\%` neither opens nor closes a variable.** It's a plain `%` wherever it stands, outside a variable's own quotes.
21. **A value from outside is never a template here,** even when it arrives marked: it keeps its `\`.
22. **json's own source counts a `\` as json writes it,** two for one, when a `.json` file is filled in.
23. **`Cover` cuts a text by position,** as `Rendered` does, never by the variable's letters.
24. **An answer that doubles a `\` at the start of a text** (`"\\% off"` for `"\% off"`) passes `Cover` today. Fixed here: the builder counted 2 doubled of 50 first answers. No sentence is added to the kernel, since 48 were right without one.

**After Ingi turned `IsTemplate` down** (2026-12-29: "each type is responsible for itself"):

25. **`\%` is an escape, as `\n` is, read in formal's quoted text.** A text without a variable is plain from then on; one that holds a variable stays as written, and takes the `\` away as it fills itself in. Nothing is added to the core. That it's an escape is the architect's; that no value is asked about it from outside is Ingi's.
26. **A template from outside is a template:** its `\%` is a `%`, and no variable is filled in.

27. **A file read with its variables filled in is written out filled in** (the coder's find, older than this branch). Fixed here, in the file's own write: `kept-values` had decided the same for a kept or a sent one, and test 6 stands on it.

28. **A text writes itself in formal its own way:** an override on `text`, which the surface golden counts. `item` has that `Write` already, and an action overrides it too; text's own `Write` for every other format doesn't change. The architect had told Ingi that nothing new went into the core, which was wrong. Asked of him, he said: "Yes, okay, you can do this." (2026-12-29)
29. **A `.csv` or `.html` file read with its variables filled in is not fixed here;** it goes in the backlog. It never worked: as a value it failed, and written out it came out unfilled with no word. Since decision 27 it stops with its error when it holds a `%`. The coder built a fix that read what the text is filled in to as the type reads its own characters; dict and path can't take that, so it came out again (89615154d, cb891da27).
30. **Formal's reader asks the text how many `\` are left before a `%`,** in place of halving them itself. The other places can't ask each other without a new member, and stay.

**From the coder's trace of part 2A** (2026-12-29, by reading; the architect read the same places too):

31. **The Data asks its value twice: as it is, and what it opens to.** A `.json` of 0 bytes is empty by its bytes and never decoded. A file that can't be read gives its own error. It ends in `Held`, not in a copy of it, since `option-read` changes `Held`.
32. **`IsEmpty` stands beside `ToBooleanAsync`,** though `option-read` changes that file elsewhere. The right place is worth a small merge.
33. **An image has an `Order` by its bytes and no `Equals`.** Its hash would change when it's read.
34. **`item`'s own `Order` says equal for the same object, or when `Equals` says so.** That covers path, C# objects, variables and the others with only an `Equals`.
35. **`kind` keeps its own `IsEmpty`** (it names nothing), marked `new`. A step never meets an empty one: `%x!type.kind%` answers nothing when there is no kind.
36. **Only the places where both sides are plang values are changed here.** Those that compare a value with a C# string go to the backlog, for there is no door for it but `text.AreEqual`, which goes.
37. **To the backlog:** a whole number past 2^53 equals the float it rounds to but has another hash; two NaN are equal in a step and not in .NET; an identity with no key doesn't equal itself in .NET.
38. **A table with no rows is empty, with or without headers, and the table answers it** (Ingi, 2026-12-29: "since table knows what empty is, table can answer that. So if there are headers in the table with no rows, yes, that's empty"). **Code with no characters and an image with no bytes too:** that follows from his "a file of 0 bytes is empty", since that is what such a file opens to; he was told so. An archive and a thing's own properties have no answer of their own, so they are never empty, though they were when they held nothing; no built goal asks it of them.
39. **Decision 31 may fall: ask once, of what the value opens to.** The architect had written that a `.json` of 0 bytes can't be decoded. It reads as nothing, and so does a `.plang` (the test designer's find). With yes to 38 a table, code and an image answer for themselves too, and then the file needs no answer of its own and the Data asks only once. A test over every file format with 0 bytes says whether one is left that fails; the simple way is built first.
40. **A choice is its name.** Two of the same set with the same name are equal, and its hash is the name's, whatever case. Today it asks the C# value behind it, and two of the same operator aren't equal, since that class has no `Equals` (the test designer's find).
41. **The simple way holds: 39 stands and 31 is gone.** Of 150 extensions only a `.pr` of 0 bytes fails, and that is right: a broken program says so. While 38 is open, `.html` and an image of 0 bytes, which answer yes today, have no row and would answer no.

**Part 3, from what the test designer found by reading** (2026-12-29; the rows are in the test designer's `v2/part3.md`):

42. **http is answered by a small script beside the tests,** which the test starts with the terminal module, as a developer would. No server is added to plang or to its test runner: that would be runtime code for tests. One test is tried first; if a script can't be used, http stays with its C# tests and that is written down.
43. **Not tested here, and written down so:** `screen.listen` (it reads plang's own input), all of window, and all of browser: plang's goals name a Chromium that isn't in this container. That goes to the backlog.
44. **`module.add` gets a DLL of its own with one action,** made in the test fixtures.
45. **`module.add` gets no plang test here.** No module built outside plang compiles, and hasn't since June: the generated code calls members only plang can reach (`As`, `Option`, `Variable`). It's in the backlog already ("No module DLL outside PLang compiles"), and its fix needs one public door in the core, which is Ingi's. The architect first wrote that it came with `schema` and could be fixed here with nothing public; both were wrong. The fixture's source is kept in the test designer's folder for that fix.
46. **The teaching for `as list of path` was wrong, not the code:** it showed the type as the text `list<path>`, which isn't read as a type. It's written `{name, kind}` as in the examples beside it.
47. **`option-read` is in runtime2** (c8e643a0e). This branch takes it in now; `text.AreEqual` goes with its last asker, and 2B can start.
48. **An assert with no variable on either side is refused by the build,** whatever its operator: it gives the same answer every run. Today only `isTrue`, `isFalse`, `isNull` and `isNotNull` are refused, and `equals(5, 5)` goes through. Of 1,064 built asserts five have no variable: four in assert's own tests and one in a test made to fail; each gets a variable. Told to Ingi.
49. **Part 3's tests found three faults, fixed here since the tests need them:** `code.list` with no type never listed anything (it asks whether the option is null, and an option left out never is); a screen's view refuses a frame just read from a file, because it doesn't open it; the decider takes `wait for %program%` as waiting for a task, which terminal's description settles.
50. **An image not yet read is read to know whether it's empty,** as a file is (Ingi's rule for files), through the same read its comparison uses.
51. **`!=` between two kinds of value is an error in `assert.compare`, as in an `if`.** The old `notEquals` said yes. The builder looks for it in the goals built anew.
52. **`assert %x% exists` asks whether the variable is there, as in an `if`.** A path's own truth is `assert %path%`. The first 20 goals: 17 right at the first answer, 131 of 134 steps, no claim changed but "is null" as decided. All of them (496 goals, 1,037 asserts) cost about $0.55 for the writer and 1.5 hours; the decider's price isn't known. **Ingi, 2026-12-29: "Yes, you can rebuild them all."**
53. **An assert leaves a variable as an `if` with the same words leaves it.** `compare` first opened a copy, so a file just read stayed a file after the assert. Found by the builder on 14 rebuilt goals; the architect had read the code and missed it. No special case for a computed value: nothing in plang makes one.
54. **The 57 goals that wrote an old assert in formal are moved to `assert.compare` in formal,** claim for claim. The ten old actions, their tests and their teaching go in one push when every goal is built.
55. **`IsNullValue` on the core's `null` goes, if nobody calls it once the ten are gone** (Ingi, 2026-12-29, through plang-orchestrator: "If it's a question about deleting a method that nobody uses, yes, it can be deleted"). Only the old `isNull` and `isNotNull` call it today.
56. **541 goals are built with `assert.compare`, with nothing red; nine were left, and are ruled one by one.** Built again as they come: Audit (on.error after the loop is what is taught), AnEmptyFolder, LlmSchema (its answer recorded anew). Teaching: two `on error` lines with one filter are one clause. Words: addonask says "after", ProviderSwap names its provider. Code, with the coder: a written `Right=null` refused in `compare`, a duration that loses its standard when the `.pr` holds it as a duration, `%dir% is directory` that fails for a folder.
57. **`"PT5M"` is written down as `duration<iso>` where it's recognised as one,** in the formal reader. Before, it was known by its iso form and only "duration" was kept, so `!type.kind` was empty (since 27 October). The coder's first fix read the value when `!type` was asked; it came out, since what `!type` says of a value nobody has read is Ingi's open question.
58. **The build keeps a written `null` for whatever has an `Operator`,** `assert.compare` as well as `if`; it named the condition module before.
59. **`read 'x'` is file.read also when x is a folder;** `list files in x` is file.list. The decider took a name with no extension for a folder and chose the list 8 times of 10. Said in file.read's description, and counted.
60. **Cut3 proves its claim by saving the folder,** not by putting it into a text. "Write out %dir% is a listing" is decided (335) and a save opens a value the same way. A folder inside a text (`"listing: %dir%"`) gives its path today, so the old test passed only because its assert was a truth check. What a folder is inside a text is Ingi's question, in the backlog; `read all the files in 'x'` stays file.read, 10 of 10.
61. **An unread file inside a text gives its path, and that isn't fixed here:** older than the branch (at least since 1 October) and not in its plan. It goes in the next small branch, with `exists`.
62. **A folder always shows its path, also written out** (Ingi, 2026-12-29). Not built here: it goes in the next small branch, and Cut3's claim (60) turns around there.
63. **A type that can hold nothing says so itself, also a parent, a snapshot, an archive and a thing's own properties.** `%!app.parent%` with no parent was empty before this branch and stopped being it (the review's finding 2). Each answers what its truth already says. No new member, so the architect's, by Ingi's "each type should know how to actually answer that question"; told to him. It takes back the last sentence of 38.
64. **The review passed, nothing blocks** (b192716b1; every mutation turned a test red, 2,219 texts read back as themselves). In here: 2 (63), 7 (`image.Read` asks `Open`), 9 (`Sort`, and a summary with no member). 6 stays as it was: `Plain` doesn't answer alike for an image and for text that isn't valid UTF-8 (the coder asked both of 27 files). In `file-in-text`: 1, `assert` and `if` ask one evaluator. Stays: 3 and 4 (20, 25, 30), and 8 (a path and `""`: read as a path it's the goal's folder, as everywhere in plang). Backlog: 5, and image's verb+noun names.

### Checked against each other

Read together on 2026-12-29: 1, 11, 20, 22, 23, 25 and 26 hold at once: one rule for what a `\` before a `%` means, and each value reads its own. 2 to 4 and 14 hold with `never-set` (a variable never set is an error before anybody asks if it's empty). 5 and 6 hold with 8: a path's and an image's `Order` may wait, their `Equals` doesn't. 7 waits for `option-read` at one line, `module/on/error.cs`.

Read together again the same evening, before the review, 1 to 61. Four things don't stand as they were written, and are in the table above: 21 (now 26), 31 (39, 41), 33 against the plan, 44 (45). 17 is done: `option-read` is in, and Ingi knew the price. 48, 51 and 53 are one rule, an assert is an `if` that stops, except that one with no variable is refused; an `if` with none is allowed. 50 follows 4. 57 changes the kind of one literal and nothing of what `!type` answers. 58 and 9 hold together: `Right=null` stays for whoever writes formal. 59 and 60 agree with 335 of app-systems (write out shows the names).
