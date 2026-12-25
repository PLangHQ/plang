# sensitive 1c (decisions 11, 13, 14): NEEDS WORK, one test missing

`git diff 1da7ae01b 6e70d8b01 -- PLang PLang.Tests`: seven production files and the changed tests. The code does
what it says. One line is unpinned, and one consequence lasts until stage 2.

## Findings

### 1. Medium, until stage 2: a program's own request now carries `****`
Run at 97a98453b with a made-up key in `%!llm.setting.key%` and an in-memory server:

| step | sent |
|---|---|
| `http.request` header `{"X-Key": %!llm.setting.key%}` | `X-Key: ****` |
| header `"Bearer %!llm.setting.key%"` (also through a variable) | `Authorization: Bearer ****` |
| body `{"api_key": %!llm.setting.key%}` | `"api_key": "****"` |

No error at any of them; the server is what refuses. Before 1c the key was a text and went out whole. Decision 30
names plang's own two requests; stage 2's `SensitiveSentTests` cover the header. So: the branch must not merge
between 1c and stage 2, and stage 2 has to cover the body too.

### 2. Low: the check on the asked answer is unpinned
`module/llm/setting/IKey.cs:32`. Mutation: accept any sensitive answer (drop `IsHidden: false` and
`!key.IsTruthy()`). `MissingKeyTests` and `SensitiveKeyTests` stay green. An empty answer or a pasted `****` would
then be saved as the key. Needs one test for each. (`MissingDeciderKeyTests` went red in the same run; the other
two mutations in it explain that.)

### 3. Nits
- `module/identity/type/identity.cs:19`: a missing space after `secret,`.
- `set %!llm.setting.key% = 4711` now fails (it was taken as text), with a message about "Clr projection" that a
  plang developer can't use.

## The questions

**Changed tests (decision 14):** each still compares `Characters`, so two keys stay told apart. A search found no
`Secret`/`Key` `ToString()` and no `****` compared with `****`. `TheKey_DefaultsToTheEnvironment` is vacuous when
the variable is unset, as before the branch.

**`IKey.Asked`:** a held key that is empty or hidden is asked for (pinned by `AKeyOfTheMask…`); the answer's check
is finding 2.

**Where a key's characters are taken out:** `identity.cs` (signer), `Live.cs`, `TypeSafe.cs`, and `Ed25519.Sign`
reading the text it is handed. Into an error: a 401 shows the response, not the request (run); a bad private key
fails in `Convert.FromBase64String`, whose message doesn't carry the input (by reading). `identity.export` refuses.
The header dictionary still holds plain text for whatever shows a request's options (`--debug`, trace): decision
30, by reading, not run.

**The bare type at a setting's birth:** both settings build a type from the class, though the `type` handed in is
the app's. The string-to-text operator it replaces did the same, and bytes did not move. Env-given key checked:
shows `****`, `!type` is `sensitive`, a template over it renders masked.

**A key from a file, a json field, two parts, a copied variable:** each is sent whole (run).

**Bench:** the run at 97a98453b (in the 1a+1d report) includes 1c. Bytes in band.

## Mutations (all reverted)
| mutation | result |
|---|---|
| `TypeSafe` header takes `key.Value()` | `TypeSafe_AsksWhereTheSettingSays_WithItsKey` red |
| the decider's env default → `""` (with the variable set) | `MissingDeciderKeyTests` red |
| the asked answer's check removed | nothing (finding 2) |
