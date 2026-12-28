# own-names — the architect's log

The plan is `plan/start.md`.

| # | Decision | Who |
|---|---|---|
| 1 | A small branch before `option-read`: a sender's properties never answer for plang, and a property written on a text or a number is kept | Ingi, 2026-12-28: "Ok" |
| 2 | What plang says comes first, and the properties answer only where it has no answer. No list of names, and no key refused when it arrives: `size` is a fact on a file and an ordinary property elsewhere | the architect, 2026-12-28 |
| 3 | A `set` on a name plang answers is refused | the architect, 2026-12-28 |
| 4 | A `!` property counts as a change, so it drops the signature | the architect, 2026-12-28, on the codeanalyzer's question |
| 5 | A write opens the variable's own value first, as any use does | shown to Ingi 2026-12-28, in the branch he said "Ok" to |
| 6 | The class's own properties are read first, then the dict. So a member of Data that holds nothing leaves the name to `properties`, and `%result!error%` goes on being what a program wrote as an error; it isn't renamed. `!signature` alone is never read from `properties` | Ingi, 2026-12-28: "I think it should read the class properties first then the dict", on the architect's question whether a class name should never be read from the dict |
| 7 | A member write keeps the bag the variable carries, shared with the binding it replaces only when that binding is the one held where the write lands. One read from the caller's memory (a task's run) is copied, so a task's note never reaches its caller | the reviewer's finding 2; the condition is the architect's, by reading, 2026-12-28 |
| 8 | A use that opens a file beside a first write on it can still put back what the write changed (a note lost 33 of 3,000, a dropped signature back 16; 53 and 53 before the branch). Not in this branch: it is older, and the way out touches how `on.set` is asked. In the backlog | the architect, 2026-12-28 |
| 9 | A property write (`set %x!note%`) starts, as a member write does, from the binding where it lands, so a task's note on its caller's variable is the task's. Older than the branch; the test for 7 showed it, and it was one line in a method the branch already changes | the coder, read by the architect, 2026-12-28 |
| 10 | A value's history is replaced by an add, never changed where it stands: the value a file parses to is shared, and since this branch every `!` write reads the history, so an add beside a read could stop a step | the coder, read by the architect, 2026-12-28 |
