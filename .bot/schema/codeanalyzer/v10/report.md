# schema v10: a type asked of a value nobody has read

Run through steps read as a .pr is, on schema 1fb3872c2, runtime2 a9fe0e380 and d200c5ae4 (before `sensitive`). Nothing
fixed.

## Real

| What was run | Answers | Should | runtime2 |
|---|---|---|---|
| `set %n% = 404`, `error.throw(Status={code: %n%})` | **throws with status 400, says nothing** | 404 | same (run) |
| `set %d% = {code: 1}`, `set %d.code% = 404`, throw `Status=%d%` (number written or `%n%`) | same, 400 | 404 | same |
| `http.request(Redirect={follow: %f%, max: %m%})` | `RedirectInvalid: … not follow` | taken | same |
| `llm.query(Limit={token: %m%})` | `LimitInvalid: … not token` | taken | same |
| `llm.query(Schema="")`, at build | answers `json` | no schema | same |

The first two are two faults:
- `Status.Create` peeks at `code`: `StatusInvalid: … not code` (`type/item/status/this.cs:74`), as you read it.
- `error.throw` takes `(await Status.Value())!` without asking whether it failed (`module/error/throw.cs:70`), so the
  refusal is lost and the error goes out with 400.

Redirect (`:76-77`) and Limit (`:54-56`) are the same line as status. All three behaved the same before `sensitive`, so
it is not that merge's.

## Fine
- A literal `{code: 404}` in a step, in `throw`; the same dict from a variable or a json file; `text: %t%`.
- `dict` made of `%n%` (`set %d% = {code: %n%}`, then `Status=%d%`): 404.
- Sort keys: a field and `{field, desc}`, written, from a json file and from variables.
- `Redirect`, `Limit` and `Conversation` written with literals.

## Seen on the way
- **`llm.query(Message="")` is not refused**, on all three. Not this road: the build's `Parse` makes it a list of one
  before `Validate`, so `Validate`'s empty-text test can't be reached. A plain text is taken, rightly.
- `Conversation={continue: %f%}` with `%f%` false is taken, where a written `true` is refused. By reading the query then
  says it is no llm answer; not run.
- **`set … as status` (also `redirect`, `permission`) from a dict** is refused on schema, "cannot make a 'status' from a
  dict value", even from a C# dictionary, so not this road. On runtime2 and before, the step passed and the variable
  stayed a plain dict: it was never a status. `set.cs`'s new refusal of a structure the type made nothing of. `Status.Create`
  takes such a dict, and an action's `Status` slot gets one: is the refusal meant?

## Not run
`module/start.cs:91,99` (command line), `permission/this.cs:74,83` (a stored grant), `event/list/this.cs:375-389` (saved
events), `schema/serializer/Reader.cs:280`, `llm/code/OpenAi.cs:904` (a tool's declared parameters), `on.error(Status=…)`.
