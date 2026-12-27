# schema v12: stage 4, a missing field stops the step (1885bad67)

**Verdict: NEEDS WORK.** The stage does what 102 says: one place answers, and I found no step that stops that shouldn't.
But `exists` still says a misspelt field of a schema is there (1). Probes used made-up values, no key; worktrees gone.

## Whose decision is it
"Is it there" is `variable.Start`'s answer, "give it to me" is `Get`'s; `Found` puts the why on in one place. Right owner.
`variable.exists` reads only half of `Start`'s answer (1).

## Findings

### 1. `exists` answers true for a name that isn't there, when the read failed (major, run)
| `variable.exists(Name=…)` | answers | should |
|---|---|---|
| `%s.phnoe%`, `%s.nope%`, `%s[%k%]%`, `%s.who.nope%` (schema) | **true** | false |
| `%t.nope%`, `%t[0]%`, `%t.nomethod()%` (a text), `%!data.nope%` | **true** | false |

`module/variable/exists.cs:12` asks `IsInitialized`; a failed read is an initialized Data holding the failure. The file is
as on runtime2, so the text rows are old; the schema rows are this branch's (35, "a name that is no field stops"), and
the same before stage 4. So one misspelling stops `set`, and `if %form.phnoe% exists` says yes.
Fix: there when it succeeded and is initialized. Whether `exists` on `%t.nope%` should be false or the error is a choice.

### 2. A key read from data is in the error (medium, run)
`set %y% = %s[%k%]%`, `%k%` holding `made-up-key-4411`:
`%s.made-up-key-4411% isn't there: %s% (a p) has no 'made-up-key-4411'.` The same from a condition, a text and a write.
A plain dict says `%d[%k%]%`, as 102 (3) says. The schema's answer and the write build their own words from the resolved
name (`type/schema/this.cs:115`, `type/schema/make/this.cs:121`), not the step's. It also gives no ways out. Older than
stage 4. A key that is a secret is refused before this (`SecretInside`).

### 3. Three messages don't say which field (minor, run)
- `%d.nope.replace("a","b")%`: "is not set, or is not reachable", no field, no ways out.
- `variable.get(Name=%d.nope%)`: the next step's error names `%!data%`.
- `set default %s.who.nope%`: names `%who.nope%`, the root lost.

## The architect's four
1. **A road where missing reads empty:** none in conditions (all operators, `and`, `elseif`), `foreach`, a row's field,
   texts, a path to a file, a list, a dict, `return`, a query's value, order and whole query, an index, a method's
   argument. `%!event.nope%` and `%!error.nope%` with no event or error are empty, as before. Actions that ignore a failed
   read are 104's; `throw %d.nope%` and `math.add` with one still stop for another reason and don't name it.
2. **A stop that shouldn't:** none. A field a schema has that wasn't sent is empty in every case run; `exists` and
   `set default` on a dict or an unsent field go on; a filter on rows that lack a field filters.
3. **Words:** finding 2. No value was in any message.
4. **Cost,** Release, no tiered PGO, parent → commit: `set` of a variable, of a field, of a text with a field, an `if`
   on a field, `exists`: 7,344 / 7,712 / 10,312 / 7,368 / 5,344 B, **the same to the byte**.

## Gate
- C#: Modules 85 red (parent 104), Wire 1, the rest green. Nothing newly red: the three names only on the commit are time
  bounds that ran at load 37; alone, two pass and `S207a` (stage 5) is red on both.
- plang: 383, 374 pass, 3 fail (parent 372 and 5), 5 stale, 1 skipped.
- Bench not run (59).

## Mutations
6 of the stage's edits undone at once, the whole C# suite. Caught: `View.Option`'s order, `on.event`'s order, the tool
argument left out, `foreach`'s collection. **Survive:** the goal channel's `!value.Success`
(`channel/type/goal/this.cs:141`) and the window argument's (`module/window/type/window/this.cs:146`): no test hands
either a missing field.
