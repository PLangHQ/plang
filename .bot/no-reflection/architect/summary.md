# no-reflection: the log

The plan is `plan/start.md`.

## 2026-12-29, evening: it goes on, with the plan written again

It was stopped in the morning ("Stop all work") and goes on after `equal-and-empty` and `file-in-text`. What Ingi and the architect settled in between is in the plan now, and so are the codeanalyzer's numbers: 93 of the 101 KB a root request spends on options is .NET's answer to whether each has a `?`.

| # | Decision | From |
|---|---|---|
| 10 | The structure, six owners: the class says its options, an option says what it is, the list only holds and finds, the module's action asks its class at the first need, the step's action holds what the step wrote, the module finds an action | listed for Ingi, 2026-12-29, after "is this following the correct structure? … OBP"; he went on to its two open points |
| 11 | The member answers a `property.list`, and reaches the type list through its own `Context`; nothing is handed to it | the architect, from Ingi's question, 2026-12-29 |
| 12 | `property` gets `Records` | Ingi, 2026-12-29: "Yes, on the records, I'm okay with this" |
| 13 | No new constructor on `property`, and a type doesn't wait for its own ask: it would save about 1 KB of 101 | the architect, 2026-12-29, from the numbers |
| 14 | ~~Whoever makes a step's action gives it an empty list of its own (`Program`, the composed action's constructor)~~ (16), and a test walks every action for it | the architect, by reading, 2026-12-29 |
| 15 | `file-in-text`'s plang tests move into the concept tree here, first and alone | the architect, 2026-12-29: missed before that branch's gate |
| 16 | The action says itself whether it asks a class: only the module's is born holding its `Class`. No maker has anything to remember | the coder's proposal, 2026-12-29, after 14 turned 33 tests red; the architect checked that nothing else sets `Class` |
| 17 | The branch goes on: the cold start isn't up (576 ms both) and a root request is 140 KB smaller. Listing every action's options costs 54 ms more, once in a process, and is accepted: only the builder's templates walk the whole catalog, and each such prompt then waits for the llm. A program never does | the architect, 2026-12-29, from the codeanalyzer's numbers |
| 18 | A test's handler that has options is a real action, never written by hand: the generator is what says its options. Production has no handler written by hand | the coder's proposal, 2026-12-29 |
| 19 | An action's notes are kept once, as its options are. Today two apps asking at once can each make one, and the one that read its own then gets the other's, unread: none of the action's options is asked about in that build. Older than the branch, but in a file it touches, and it turned a test red now and then | the architect, 2026-12-29, by reading, from the coder's count of a flaky test |
| 20 | An option typed `clr` is shown like any other. No action in plang has one, and a hidden one couldn't be written by any step: it was refused as an option the action doesn't have | the architect, 2026-12-29, on the review's finding 1; the plan's "What goes" already said it |
| 21 | The module's action makes its handler from the `Class` it holds, not by searching its module for its own name | the codeanalyzer's finding 4, 2026-12-29 |
| 22 | Two tests that found an option's C# member through the option read it off the action's class instead. What they ask is unchanged | the coder's question, the architect's yes, 2026-12-29 |

### The gate, on 0cde3bb75

C# 12,071: 2 red, the known one (`ATeachingFileThatCantBeRead_…`, tests run as root) and the one decision 22 answers. Plang 562: 561 pass, 1 skipped. Live llm 13 of 13. After it only two test files and `.bot/`.

### Checked against each other before the merge

1 to 22 hold together, with 3, 6, 7 and 14 replaced as the table says. 20 is the plan's "What goes"; 21 is 10's fourth owner, down to how the handler is made. Left for later, in the backlog: `Fingerprint`'s one reflection (8), and the other reflection in production.

### Replaced decisions

| Replaced | By | What changed |
|---|---|---|
| 3: a type is looked up when somebody asks for it | 13 | it's looked up when the list is made, as before the branch |
| 6: a constructor from a name, a class and the type list | 13 | none; the rows are written with `init`. Ingi was told not to answer that question |
| 7: waits for Ingi | 12 | his yes |
| 14: each maker gives the empty list | 16 | the action answers it from its birth; the test stays |

### Checked against each other

1, 2, 4, 5, 8 and 9 hold with 10 to 15. 2 (the first ask) is 10's fourth owner. 5 and 8 are untouched: `Fingerprint` changed in `option-read`, but it reads the seed's value the same way.

## 2026-12-29: planned

It came from the codeanalyzer's measurement of `allow-list`: one new option on `goal.call` costs every root app about 18 KB. Ingi asked why, and then "Using reflection???".

| # | Decision | From |
|---|---|---|
| 1 | The generator writes what an action's options are into the action. No app reflects the class for it | Ingi, 2026-12-29: "Yes", to a small branch, after seeing the constructor and the loop |
| 2 | It's loaded at its first ask, as today, never at start | the architect; the October table of all the types cost 39 to 43 ms at start |
| 3 | ~~An option's type is looked up when somebody asks for it, and a run asks only for the options the step wrote~~ (13) | the architect, 2026-12-29 |
| 4 | The naming of a C# class as a plang type stays in the type list, its one owner | the architect, 2026-12-29 |
| 5 | A cache key covers an option's real value, never its `******` | the architect, by reading, 2026-12-29 |
| 6 | ~~An option is made from its name, its class and the type list, in one constructor that takes the old one's place~~ (13) | the coder's proposal, 2026-12-29 |
| 7 | An option says that its elements are records (12) | the architect, 2026-12-29 |
| 8 | `Fingerprint` reads the value C# gave from the seed's class with reflection, there only. A second member on `ICodeGenerated` for one rare asker is more locked surface than it's worth | the coder's proposal, the architect's ruling, 2026-12-29 |
| 9 | The cold start is measured by the codeanalyzer, on the coder's first working state | Ingi's rule of 2025-10-25; the architect had it wrong in the brief |
