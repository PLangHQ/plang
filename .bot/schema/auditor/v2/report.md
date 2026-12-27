# auditor v2 — schema, at a93207460

**FAIL, on one sentence in the new docs page.** No code change. Next: the docs bot (one line), then merge.
By reading only; nothing was built or run.

## Finding

**1. (major, contract, pre-merge) The page promises what another app's answer doesn't keep.**
`Documentation/v0.2/schema.md:154`: "Data from somebody else never says its own type: json that looks like plang's
form is plain data."

- The second half holds. The first doesn't. An answer in `application/plang` to a **signed** request is taken
  (`module/http/code/Default.cs:488-492` refuses only an unsigned one, and the store's formats), and it brings its
  types.
- The backlog says so (`backlog.md:164`, the `from-outside` branch, security, run): a goal in such an answer runs here
  on `call %answer.next%`, and a `file` in it sends this app's file.
- A developer who believes the sentence treats a signed answer as plain data.
- What does hold, by reading: such an answer brings no kept schema (`type/serializer/Reader.cs:61-64`, only a Store
  read takes one).
- Suggested: "Data from somebody else never brings a schema, and json that looks like plang's form is plain data. An
  answer in plang's own format does say its types."
- missed_by: nobody was asked (the docs commit `fdb380134`).

## Nits (not blocking)

- `plan/docs.md` point 4 asks for the errors with their keys. The page names `ValidationError`, `SchemaInvalid`,
  `UnknownType` and `SchemaUnread`, not the key of a missing schema file (`NotFound`, `type/schema/list/this.cs:61`)
  nor of a field the value doesn't have (`VariableNotFound`, which `variables.md` does name). Line 128's "no such file
  is an `UnknownType` error" is right for a word (`is createUser`), not for `as createUser.schema.json`.
- Two small items from v1 finding 5 are not in the backlog's list: `keep.Know` with a typed hint, and the name `By`.

## v1 findings

| v1 | Now |
|---|---|
| 1 five core additions with no yes | settled: Ingi, "Yes" (245) |
| 2 the error's wording | settled: stays (243); the plan's line says what is; naming the variable is in the backlog |
| 3 no list of what docs say | settled: `plan/docs.md`, 18 points, and the docs written from it |
| 4 Ingi's items only in the log | settled: backlog (529-531) |
| 5 fell between | settled but the two nits above; `sensitive.md` has the hash line |
| 6 comparisons in `variable.set` | settled: backlog |
| 7 "a reference to nothing is null" | settled: `Default.cs`, `this.code.md`, `data-internals.md` |
| 8 private `Element` | settled: gone; the two `Typed` differ and stay |

## New since c9769c8cc

- Production C#: `type/schema/whole/this.cs` and a comment in `condition/code/Default.cs` (9abfbebed). Read; it is
  what 243 says. `Element(type)` to `type.Element` is the same expression.
- Nothing under `PLang`, `PLang.Tests` or `test` changed after 16d6702a6 except `data/this.code.md`, so the tester's
  gate covers the code and tests at the tip.
- Docs: the older pages' changes were read and agree with the code where I followed them (a missing field stops, a
  filter still matches, a secret's field, `%!data%`, the throw after logging). Not followed: the line numbers in
  `this.code.md`, and `list.md`'s line about adding to an empty text.
- `CLAUDE.md`: the plan-test rule and the bench's comparison. Not this branch's subject.

## Previous reviews

- **tester: agree.** Its report says what was and wasn't run; 6 to 9 each went red with the fault back.
- **codeanalyzer: agree** on 9abfbebed.
- **security: not re-run since its pass;** the only production change since is the two files above, neither a surface it
  judged.
