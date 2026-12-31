# Stage 3a: From the server, against the stand-in

**Goal:** an answer can steer the page: ask something of an element, bind an event, change the address; and a page's own code can change what plang.js does.

**Scope:** types `element` (with all its verbs), `call` (goals only), `event`, `navigate`; `on.click`; `before`/`after` around what plang.js does itself.
**Not here:** the server side (plang writing these, 3b); `ask` (its callback comes with `webserver`'s `ask` branch); `channel` and the poll (stage 4).

## Design

Decision numbers are in `summary.md`. The stand-in writes each record; plang has no C# type for them yet.

- **Split `call`** (38): what 2a has as `call` of an element becomes type `element`: `value {element, verb}`, `property` what it is given. Verbs: `replace` (default), `append`, `prepend`, `before`, `after`, `show`, `hide`, `focus`, `scroll`, `remove` (26). `call` is a goal only: `value {goal}`, each input a property under its name.
- **`event`** (39): `value {element, on, when, action}`; `action` is a list, each entry a Data the server could send on its own (`element`, `call`), run in order; the first that fails stops the rest and shows as an error. plang.js binds it as a listener (7). The user actor holds it, and it goes with its element (31). The signature the server puts on it isn't checked (29).
- **`navigate`** (41, 42): `value` is the address: `pushState`, or `replaceState` with the property `replace` (false by default). With no value, the property `step` moves in history as `history.go` counts: -1 back, 1 forward, 0 reloads. Nothing is loaded for a new address. This site's only, as a goal's address is. `history`'s `state` isn't used: back asks the server again.
- **Before and after** (6, 12, 40): only `return false` stops what comes next; anything else, nothing returned too, lets it go on. So a `before` returning false in place of plang's own: `app.type.error.on.show.before(error => { toast(error.message); return false })`. The same rule for `goal.on.call` and an element's `on.submit` / `on.click`.
- **A goal call in an answer has a depth limit** (security v2): a goal whose answer calls itself stops with an error.
- **OBP:** a type is one folder; nothing asks what kind a Data is.
