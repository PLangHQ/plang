# auditor v1: schema, the whole branch

**FAIL, on two things to settle before the merge. Neither is a wrong behaviour. Next: the architect.** With Ingi's yes on
finding 1 and the docs list of finding 3, it passes with no code change.

Audited 586520cdc against runtime2 a9fe0e380.

## Previous reviews assessed

- **codeanalyzer (v1 to v32): partial.** The behaviour holds where I tried it. Nobody counted the internal and private
  protected members on locked classes (finding 1).
- **security (v1 to v15): agree.** Its open high is the permission gate, which has its own branch.
- **tester: no report on the branch.** Its round and gate are told in decisions 239 to 242.

## What I ran

- The plan's plang tests, `--test.list=plan/schema`, after `./dev.sh build`: 46 of 46.
- `./dev.sh test SurfaceTests`: 3 of 3.
- A temporary C# probe over the real actions (removed, never committed): a set with a schema, both problems at once, a
  later write, `list of` with `add`, a filter, `foreach`, a copy, a form inside a list and a dict, `exists`,
  `set default`, a misspelt field, the short form, a sensitive field, and a form kept in the store and in a snapshot.
- All with the container's keys unset. Not run: the C# sweep, the bench, a live llm, http.

## 1. Does the code hold the plan?

Yes, for every line I followed: fields made their types, the unnamed one left out, plain data when written out or saved,
an unsent field empty, `exists` false, `set default` writing, a misspelt field stopping with its name, a refused write
leaving the value as it was, rows checked on `add` and in a `foreach`, a kept form still a `createUser`. One difference
is finding 2.

## 2. "Goes away"

The type-name switch is gone, a missing field no longer answers false (a filter still does, run), the old tests are
moved. One item is only half gone: finding 6.

## Findings

### 1. Additions to the locked core with no recorded yes from Ingi (major, architectural, pre-merge)

The golden sees public and protected members only, and decision 110 says the lock covers the code's own members too. The
yes'es I count are decisions 16, 47, 52, 60, 61, 75, 110/115, 157 and 193. Not among them, and not on runtime2:

| Member | Where | What |
|---|---|---|
| `base64.Takes(type)`, public static | `type/item/base64/this.cs` | In the golden, re-pinned by decision 36 (fab9cf265), the architect's. Ingi's words there approve `as base64`, not a member |
| `variable.Known(...)`, internal | `type/item/variable/this.cs:185` | 216 says "nothing is added", since it took `Unknown`'s place. `Unknown` was this branch's and was never asked either |
| `json.IsRow(item)`, internal | `type/item/serializer/json.cs:95` | New in 0869c5200. 157 asked for `IsRow(JsonElement)` only |
| `Hop.Field`, `Hop.Put`, private protected | `type/item/variable/code/Hop.cs:62`, `:106` | New |
| `Hop.Place`, private protected **virtual** | `Hop.cs:126`, overridden in `Index.cs` and `Property.cs` | A new virtual on variable memory |

Found by `git diff` of the locked folders for added members, then `git grep` on a9fe0e380. missed_by: codeanalyzer.
Suggestion: one question to Ingi with the five rows. The three `Hop` ones are arguably private refactors; that is his or
the architect's to say.

### 2. The error doesn't name the variable (minor, contract, to rule)

`start.md`, "What the developer sees": `%form% isn't a createUser: email is required; age must be at least 18`. Run:
`it isn't a createUser: age must be at least 18; email is required` (`error/ValidationError.cs:21`). A list says
`it isn't a list<createUser>: [2].email is required`. A step with two variables doesn't say which was refused. No
decision changes the plan's words. missed_by: codeanalyzer, tester.

### 3. There is no list of what the docs must say (major, review-gap, before the docs bot)

238 says "docs, with the notes kept for them". I found no such file under `.bot/schema` and no backlog section. The items
are sentences inside decisions: 58 (a `uri` may end up in a link), 150 (d) (an object kept by itself), 139 and 154 (an
option that fits after the field that ruled it out is gone), 169 (the schema file is sent whole; a test's saved answers
hold what was sent), 178 (5) (a secret in a tool's argument), 198, 203 (when `%!data%` changes), 205 (a goal that only
logs ends with `throw`). Suggestion: gather them in one file for the docs bot.

### 4. Three things for Ingi are only in this branch's log (minor, review-gap)

Not in `.bot/architect/backlog.md`: a slow, salted hash for passwords (summary, "Open"); `%!error.list%` to
`%!error.cause.list%` ("Open"); loading what a value names when it is opened, 150 (C), "Ingi's to say".

### 5. Review findings that fell between (minor, review-gap, deferred)

About 300 were checked by a helper, by reading; no "mended" claim turned out false. Not mended, ruled or in the backlog:

- `list.add` puts `"nope"` into a choice list, and a kept one reads back `list<choice>` (`codeanalyzer/v28:44`, older).
  Confirmed absent from the backlog.
- `sensitive` promised the docs would say that hashes made from a secret stop verifying (`security/v1:61`, that branch's
  plan). `Documentation/v0.2/sensitive.md` doesn't.
- Relayed from the helper and not tried by me: formal writes a secret as `****`, so since 98 two actions that differ only
  in a secret literal count as the same (`action/this.Build.cs:127`, `formal/writer.cs:89`; `codeanalyzer/v9:21`; I read
  both lines and they agree); `Conversation={continue: %f%}` with false is taken (`v10:33`); a `path` written `a.txt`
  passes the signature only as `/a.txt` (`security/v4:72`); `keep.Know` and a typed hint (`v32:104`); the name `By`
  (`v22:80`).

### 6. The two hand comparisons in `variable.set` are still there (minor, architectural, deferred)

"Goes away" lists them. `module/variable/set.cs:221-222` and `:266-268` still compare a type's name and kind by hand,
now behind `!type.IsShaped`, so a plain dict is not taken for a createUser. The guard is what holds it, not the type's
answer.

### 7. Text the branch made untrue (minor, cross-file, deferred to docs or coder)

A reference to nothing no longer reads as null. Still saying so: `module/condition/code/Default.cs:49`,
`data/this.code.md:73-74` and `:97-98`, `Documentation/v0.2/data-internals.md:362`.

### 8. Two things written twice (nit, deferred)

`type/schema/whole/this.cs:518` has a private `Element(type)` with the body of `type.Element` (`type/this.cs:208`).
`schema/make/this.cs:666` and `schema/whole/this.cs:484` are two private `Typed(type, schema)`.

## 6 of the architect's list: decisions that say two things

None found that leaves it open which holds: each later one says what it replaces, or it is in "Replaced decisions". By
reading once through; I did not compare every pair. `plan/start.md`'s status line ("Stage 6 is next") is stale.

## Seen, not chased

In a C# test, capturing the output channel makes a sub app read nothing back from the store. It happens with a plain
dict and no schema too, so it is not the schema's; it may be the test's own set-up.
