# db-stage1 v36, auditor: PASS

**Verdict: PASS.** **Next bot: docs.** Code read: `28e1a7f83`. origin/runtime2 is still c37cb067b, which is merged in.

Stage 1 does what "What the developer sees" says, as far as C# and the built plang tests can say. No critical or major.
No finding here needs production code before the merge.

## Previous reviews

- **codeanalyzer (v36): agree.** I took the merge, 188 and the closed values as settled.
- **tester (v36): agree.** It was asked for one check only, and did that.
- **security (v18): agree.** Its 22 (a name that is a piece of the step's words) stays low and in the backlog.

## What I ran

On a fresh build, `plang --test --test.list=plan/db`: 45 of 45, 0 stale. Throwaway C# probes (deleted):

| Seam | What happened |
|---|---|
| rows in a template: `for`, `map`, `where`, `[1]`, `.first`, `.size` | right, and escaped |
| saved to `.json` and `.plang`, encrypted and decrypted, interpolated, inside a dict | right; `.plang` and `decrypt` give a `table` back |
| a row from a one-column select, in `foreach` | a row, not the bare value |
| stored text `%pw%`, read back from an untyped, `text`, `list`, `dict` and `json` column | stays those characters, never resolved |
| `begin`, `begin transaction`, `savepoint` as SQL under `execute` and `query` | `SqlRefused` |
| a row from `return 1` that isn't there | `%u%` empty; `%u.name%` errors and says how to ask |
| saved to `.csv`; a template on a table's column | findings 2 and 3 |

## Findings

**1. minor, review-gap. `create index on users, email` has no plang test.** `plan/start.md:15`; missed_by: tester, codeanalyzer
(builder v13 said it in one line).
It is the third line of "What the developer sees", and CLAUDE.md asks a plang test for each, built by the builder. C# holds
the SQL (`SetupRunTests`, `BuildStepTests`), and the teaching has other words ("create an index on email in users",
`os/system/modules/db/create.examples.md`). So nobody has seen these words built.
Suggestion: the builder adds the step to a `Setup.goal` under `test/plan/db/`. It changes no production code, so it doesn't
hold the pass. Before the merge is the cheap time. Disposition: the architect's.

**2. minor, contract. In a template, a column on a table is silently empty.** `PLang/app/module/ui/code/Fluid.cs:381`;
missed_by: all.
`{{ rows.name }}` renders nothing, while `%rows.name%` is the first row's (`start.md`: "a dot is always a column"). So
`select * from users where id=%id%, write to %user%` without `return 1`, then `Hello {{ user.name }}`, gives "Hello " and no
error. A table reaches Liquid as an array, which is how any list does, so I don't call it the branch's fault.
Suggestion: docs show `return 1` for one row (or `rows.first.name`), and a backlog line. Disposition: deferred.

**3. minor, cross-file, older than the branch. Rows saved to `.csv` are written as json, and read back as an empty table with
no error.** `PLang/app/type/table/this.cs:28`; backlog `.bot/architect/backlog.md:218` has the missing writer.
The new part is the silence: `read a.csv` on that file gave a table with no rows. A database makes
`save %orders% to orders.csv` far more likely. Suggestion: docs show no save to `.csv`, and the writer moves up in the
backlog. Disposition: deferred.

## For docs

- A `list` or a `dict` stored in a column reads back as its json **text**, not as a list or a dict.
- Show neither `begin transaction` (stage 3) nor `get columns` (stage 2), though both stand in `start.md`'s first examples.
- Findings 2 and 3.

## Not verified

- **I built nothing with the llm.** I have no grant for the keys, and `secret-request` could not post the question
  (`/shared/me/botstatus/ask-ingi.sh` is missing; plang-me should know). So what the words build as rests on the builder.
- **What `begin transaction` builds as today.** The runtime refuses the SQL, but builder v16 note 2 says a lone
  `write to %x%` passes the build checks, so a step with no action for it might build as something that does nothing. A
  developer would then think writes are atomic. Worth one builder measurement before or soon after the merge.
- The full run: the coder's gate on 058e502de stands.
- `--test.setting.llm=live`, the brief's gate, did not run as written (builder v16, 4). The 13 tests passed live as ordinary
  goals. The architect's to accept.
