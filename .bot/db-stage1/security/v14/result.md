# security v14: run 8 (298c996c8)

**Verdict: pass (no critical or high). One medium, 15, goes to the coder.**

## Findings (by pattern)

**15, medium. One question, one answer, on the element: what is asked about isn't what is deleted.**
`create data source users/%user.id%` with a `path` is accepted (`source/list/this.cs`, `Add`). The folder takes the path and
ignores the name's parts (`sqlite/folder/this.cs`), so all users are one file. `delete data source users/5` asks about
`users/5` and deletes everybody's. Probe: rows of 5 and 6 in `shared.db`; after `y` the file is gone.
It takes a developer writing that source, and then users already share rows (from run 7, which I passed without seeing it).
**Fix:** in `Add`, a name with a variable takes no path.

**16, low. Upsert and a taken row id.** `on conflict do update` with no column also fires on the primary key, so the
collision the id's summary calls "about once in two million" overwrites a row where an insert stops with `ValueExists`.
The example in `allow/upsert.cs` is written that way. **Fix:** name the column there and in run 9's teaching.

## The brief's points

**Deleting with no question.** Found no way but 15's wrong question.
- A step, a variable or an event can't answer: `Permission.Ask` reads the actor's own input channel. The coder's tests hold
  `%!ask.answer%`, an event on `ask`, no input, a secret and a null answer.
- A name that changes while the question waits: the parts are taken once, and the same source is handed on.
- A link at a file, or a folder swapped for a link: each file's place is checked again, `DatabaseLinked`. What is left is
  the microseconds between that check and the unlink, and it takes someone who can write in `.data`.
- Another program puts a new regular file there while the question waits: the new one is deleted. It is what the name says
  at the yes; no change asked.

**Who can delete another user's.** Whoever chooses the name's value, as for a write. The yes is from whoever is at the
actor's input (the operator, or the goal set as input), not from the user named. A program that takes requests and answers
`y` with a goal must check whose database it is itself. I wouldn't have plang ask more.
- The question shows other than plain text in quotes, by code where unseen (probed: quote, newline, U+202E, `/`). A letter
  from another alphabet that looks the same (Cyrillic `і`) stands as it is. Informational.
- Input that is piped data answers with its next line, `y` included. It is the program's input by design.

**One user making others wait, or filling memory.** Who waits is who asks for the one being closed or deleted; a delete
waits 5 seconds at most before `DatabaseBusy`. With little memory each open sorts all open ones under the lock (the
codeanalyzer measured the count). Memory, by reading, not measured: the numbers are those of the last collection, so
between two of them SQLite's limit is set from an old "free"; and with little memory the count of open databases stops
growing but doesn't shrink, as the plan says.

**Row ids.** Nothing takes one for a secret.

## Checks

`./dev.sh test 'Database*'`: 193, 0 failed. Semgrep: findings only in files this run didn't change. The probe
(`ZzSecurityProbe.cs`) is removed. No full run: the coder's is the gate. Not run: Windows, a container with a memory limit.
