# auditor v8: plang.js stage 2a — FAIL, next: coder

Judged `eeace9131` (code unchanged since `e730b8d13`). Scope: `ea88a144d..HEAD`, `js/plang` and its tests.

## Previous reviews
- **codeanalyzer v7 (PASS): partial.** The error list and askers hold together. Nobody read the DOM as something a form's own input names can overwrite.
- **security v2 (PASS, one medium): agree.** Finding 3 is still open; no code changed after it. I reproduced it.
- **tester v8 (PASS): partial.** The two holes it names are real. The rows "a form submitted sends ... signed" and "an appended element whose id is there replaces it" are only tested with harmless input names.

## Findings

### A1 — major, contract, pre-merge — a form's input names overwrite the DOM members plang.js calls on it
A `<form>` answers `form.x` with its input named `x`, over its own methods. `form/this.ts:36-38,59,79`, `element/this.ts:22-44,78,79,83,103`, `selector/this.ts:18`.
The coder's comment (`form/this.ts:58`) handles `action`, `method` and `target` by `getAttribute`, which can be overwritten too.

Probed in Chromium, a POST form answered with an error:

| Input name | What happens |
|---|---|
| `q` (control) | signed Data sent, error shown |
| `matches` | `form.takes` throws before `preventDefault`: the **browser sends it itself, urlencoded and unsigned** |
| `getAttribute` | the same |
| `elements` | `preventDefault` runs, then `submit` throws: nothing sent, nothing shown |
| `after` | signed Data sent, the answered error is **never shown** |
| `before` | shown (`after` is the verb used) |

`after`, `before` (date filters) and `matches` are ordinary field names. By reading, `append`, `replaceChildren`, `querySelector` and `isConnected` are the same when a form is a write's place or an asker.

Missed by: codeanalyzer, tester, security.
Suggestion: one place (the element) reads and writes its node through the prototypes (`Element.prototype.matches.call(node, …)`, `Reflect.get(HTMLFormElement.prototype, 'elements', node)`). Tests with inputs named `matches`, `elements`, `after`.

### A2 — major, contract, pre-merge — an appended form with `<input name="id">` doesn't replace the one with its id
`element/this.ts:8-10`: `child.id` is the input, not the form's id. `CSS.escape` makes text of it, nothing matches, and the form is appended again.
Probe: `<form id="row1"><input type="hidden" name="id">` appended into the list that holds it: **2 forms**; with `name="key"`: 1. Breaks decision 25 for the most common hidden field there is.
Missed by: codeanalyzer, tester, security. Same fix: `child.getAttribute('id')` through the prototype.

### A3 — major (security: medium), cross-file, pre-merge — a `data:` goal address runs its scripts in the site's origin
Security's finding 3, `channel/type/message/this.ts:82-98`. Reproduced: `app.goal['data:application/plang,…'].call({})` with a `call` line set `window.pwned`. Security's fix is right: refuse another protocol or origin before signing.

### A4 — minor, review-gap, pre-merge — two guards nothing tests
Tester's 1 and 2: the page's own `preventDefault()` stopping the send (`screen/this.ts:40,47`), and a last line with no newline being shown (`message/this.ts:144`). The first is what keeps a "No" on a confirm from sending a signed request. The coder is here anyway; add both.

### A5 — minor, contract, deferred (architect, stage 3) — a goal call from the server with no inputs is a POST
`type/item/call/goal/this.ts:11` always makes a Dict, so the call has a body. The page's own `call()` with nothing is a GET. Probed: `POST /cart`. Which method a server's call takes is not said in the plan; `webserver` routing will care.

## Checked, no finding
- `*` / `**` in `goal/pattern` match C#'s `path.Glob` (`?` can't stand in a browser path).
- No C# production file changed; no locked-core surface.
- `Site.cs` writes values with plang's serializer; the `call` record is hand-made, as the plan says.

## Run
- plang.js tests (`PLang.Tests.Js`, 145): 141 passed, 4 skipped (wait on the signature branch), 0 failed, planghost.
- Full gate not rerun: only `Tools/Bench/record.md` changed since the coder's on `e730b8d13`.
- Probes were a temporary test file, removed. No source changed.
- Not checked: whether C# verifies a form's signed body from this stage (no server until 2b).
