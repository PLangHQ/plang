# plang.js: the architect's log

`plan.md` says only what holds now. This file keeps how it was decided.

## 2026-12-31: stage 2a built and passed

Links, forms, goals, writes, errors and history work in Chromium against the stand-in (tip `1be4044c06`); all four reviews passed on the second run. The first run stopped at 5 rounds, most of them on when an error is cleared or shown again (the plan said too little), and on a form's input names hiding the DOM members called on it. `runtime2` with `encryption` is merged in; plang accepts the browser's Ed25519 signature now, only the two P-384 tests are skipped. Gate on `b4d32e67c` (planghost): the one red is `ATeachingFileThatCantBeRead_…` (root container); plang tests 601, 0 failed. No docs run, nothing merged.

| Stage | File | Status |
|-------|------|--------|
| 1 | [The Data](stage-1-data.md) | complete |
| 2a | [On the page, stand-in](stage-2a-page.md) | complete |
| 2b | The real server | pending: `webserver` stages 3 and 5 |
| 3 | From the server | pending |
| 4 | Held open | pending |

## 2026-12-31: stage 1 built and passed

The Data in the browser (`js/plang`, `plang.js.targets`) passed code review, security, tester and auditor (tip `ea88a144d`). The gate on `d247e357f` (planghost): the C# suites green but `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red before the branch; plang tests 566 of 567, 1 skipped. The long-text fix came after it. Not run: bench against a planghost row (there is none); `tsc` on any platform but `linux-x64`. 4 tests wait on the signature branch. `browser/type/cdp/this.cs:87` is broken on `runtime2` and fixed here only.

| Stage | File | Status |
|-------|------|--------|
| 1 | [The Data](stage-1-data.md) | complete |
| 2 | On the page | pending: `webserver` stages 3 and 5 |
| 3 | From the server | pending |
| 4 | Held open | pending |

## 2026-12-30: the talk with Ingi, and the plan

Started from the `webserver` branch's notes and v0.1's client. 27 decisions with Ingi, the plan written from them. Open: what is listed last in `plan.md`. Nothing is built and no bot is started.

Found by reading (not run): plang checks a signature by writing the Data again (`type/item/signature/this.cs` `Covers` → `data/this.Output.cs` `Digest` → `module/crypto/type/hash/digest/this.cs`, a `Utf8JsonWriter` with no options), never over the bytes that arrived. Decision 15 changes that.

### Replaced decisions

| Was | Now | What changed |
|---|---|---|
| 9, in part: `data-target` | 10 | `plang-target`: other libraries use `data-target` |
| 16: Ed25519 with "a P-3xx" | 17 | P-384 named |
| 25, in part: `remove` is a way of writing | 26 | it writes nothing, so it is asked of the element |
| 26 and 36, in part: an element is asked through a `call` | 38 | `call` is for goals; an element is asked by type `element` |

### Decisions

| # | Decision | Ingi's words |
|---|---|---|
| 1 | The library is redesigned by OBP: a root `app`, context, Data. All that moves between browser and server is a signed Data. Each type is responsible for itself and knows how to render itself. What needs other information reaches it through context, which has app | "we need to redesign the library according to obp. There should be root, app, Context, Data. All data moving between browser and server is data, signed. We need types, each object is responsible for it self, each types should know how to render it self. Any method needing to access some other info should have access to context, context has app" |
| 2 | The code structure is understood together before detail questions (the signing question waits) | "before you start with a question like that, you and I need to understand the code structure" |
| 3 | The page is `app.screen`, its elements `app.screen.element["#cart"]`, as `#cart` means in plang already. The rest of the skeleton is "very close" | "Yes on screen"; "Yes very close" |
| 4 | A type renders itself as in C#: a value writes what it is into a writer (wire or screen); a type that looks different on the screen says so in its own class | "Yes" (to "Is this what you mean by each type rendering itself?") |
| 5 | `callGoal` becomes `app.goal.call(…)`; goal is an object, so more can be defined on it | "In want to change callGoal to app.goal.call(...), goal is then an object so we can define stuff on it if we like" |
| 6 | A goal is picked by name and calls itself: `app.goal["/x"].call(data)`. It has events, `on.call.before/after` | "I think first yes, and I love the events" |
| 7 | The server binds an event in the browser by sending a Data of type event; plang.js holds it as a JavaScript listener, since the web server is stateless. No JavaScript is sent | "It has to be js because it is stateless, the window app is statefull so it can hold that event"; "It should send Data, type=event, and then a)" |
| 8 | A form is its own kind of element: it answers its data and calls its action as a goal (`app.goal[action].call(data)`). Plain HTML, nothing written; `on.submit` and `submit()` as other elements | "Yes forms, how to submit it", then "Yes" |
| 9 | Every link to the own site goes through plang.js with nothing written; `rel="external"` opts one out. A link or form takes `data-target`, a CSS selector (one or many elements), and the answer is shown there | "Yes, and yes on rel external, could we also set target on the link/form, so when we click a link, the result would render to that target"; "Btw target is css selector, so it could be one or more items"; "Ok" (to `data-target`) |
| 10 | The attribute is `plang-target` (replaces `data-target` of decision 9); any later attribute is `plang-…` | "Or plang-target, pl-target?", then "Yes" |
| 11 | An error is a Data of type error that shows itself, by default next to the element that made the call (top of the page when nothing asked). This is customizable, and so is anything else the library does | "Yes, but this needs to be customizable, I think we need to give that power to use as well with anything else" |
| 12 | Everything is customized by events: code runs before, after, or in place of what the library does. No replacing a type's class | "Yes" (to "events for everything, rather than also letting a developer replace a whole type class?") |
| 13 | No external library, unlike v0.1 | "I also don't want any external library like we had in 0.1, there is no need for it" |
| 14 | TypeScript, strict | "Yes typescript, and be strict" |
| 15 | A signature covers the bytes as sent, for C# and the browser alike (locked core). A signed Data keeps its bytes (a second copy, only for signed Data); the developer never sees or thinks about it. Changing the value drops the signature, as today | "Hmmm... I would have thought bytes, but when you say we need to keep the bytes on the server makes me wonder"; "Ok, transporting is majority of the signatures do it's fine. Having double only when doing step \"- sign %order%....\", it is ok to keep double I guess, and it is not something you need to think about, am I understanding it correctly" |
| 16 (being settled) | The browser's key: Ed25519, with an elliptic-curve fallback; P-256 is not to be the choice, a P-3xx is | "Let's start with a, but p-256 is no longer recommended, I think p-3xx is now, but I feel that we should have ed25519 and the other as fallback" |
| 17 | The browser's key is Ed25519, with P-384 where the browser has no Ed25519; no P-256. plang learns to check P-384, taken by the name in the signature (closes 16) | "Sorry, should have said a), Ed with p-386 as fallback" (P-384: there is no P-386) |
| 18 | v0.1's P-256 keys are left behind (confirms the note under 17) | "Yes left behind" |
| 19 | The web server serves plang.js itself: it puts the script tag on every full page, serves the service worker at the root, and the script's address changes with the version. Nothing is copied into an app; a setting turns it off | "Yes" (to "Should the web server put plang.js on every page by itself?") |
| 20 | The server writes the script line before `</head>` in full pages only; a layout is split once, by its first asker, so there is no search per request; a whole document without a layout is searched up to `</head>`. The code is the architect's sketch, nothing built | "Ok" (to "Is this cheap enough?") |
| 21 | `subscribe to website` is a step, like `subscribe to page` but not ended by leaving a page; it opens the long poll. No webserver setting | "I think it is a setting on the webserver, or the event for that first request to the server … maybe it's rather \"- subscribe to website\", that would always keep open connection"; "Step is enough" |
| 22 | A moment `before page load`: a request that asks for html is a fresh page (first visit, new tab, reload). Belongs to `webserver` | "but I think we can"; "Yes" (to "Do you want `before page load` as a moment?") |
| 23 | `ask` has more options and shapes than we've covered and gets a branch of its own. It starts simple: a dialog unless the step names an element | "I think we need a branch around 'ask', there are all kinds of option/structure possible, let's start with simple, just as you suggested" |
| 24 | The debug bar and the on-screen notes are a later branch; the first version writes errors to the browser's console | "Branch later" |
| 25 | A write to an element replaces its content by default; also `append`, `prepend`, `before`, `after`, `remove`. Appending an element whose id is already there replaces that one where it stands. Where the way is carried on the wire waits on `encryption`'s question about `properties` | "Yes, are append and prepend enough?", then "Yes" (to the set, with the same id replacing in place) |
| 26 | `show`, `hide`, `focus`, `scroll` and `remove` are asked of an element: a Data of type call (the element and the verb), the same value an event runs. `remove` moves here from the writes of decision 25 | "Sounds great" |
| 27 | Large numbers are written as text; the number type does that when the server writes it | "Large numbers are written as text, the number type handles that on the output of the server" |
| 28 | A browser that has Ed25519 validates the server's signature; one that doesn't need not. No Ed25519 code of our own | "Yes it should validate the signature"; "I think a browser that supports ed25519 should validate, those that don't support it don't need to" |
| 29 | Validating the server's signature is skipped for now; which key to check against is parked | "Let's skip the validation, I'm not ready for the answer" |
| 30 | The server signs the call inside an event, so its values can't be changed | "Yes" (to "Should the server sign the call in an event, so its values can't be changed?") |
| 31 | An event the server bound is held by the user actor (and goes with its element) | "User" |
| 32 | In the browser a goal is an address; `*` and `**` match many, as plang's goal patterns | "Yes" (to "Use plang's `*` and `**` for this?") |
| 33 | plang.js runs the scripts in a part it brings in, as a direct load would | "Yes" (to "Should plang.js run the scripts in a part it brings in?") |
| 34 | No Node or other JavaScript runtime: plang's build runs the native `tsc`, pinned and hash-checked; source in `js/plang`; nothing built is committed; no bundler; tests in Chromium through plang's `browser` module | "Why does it need node.js? Can't we complete typescript differently, I think it's a security issues to bring in node.js or any other js runtime"; then "Yes" |
| 35 | What a call is called with stands in the Data's `property`, plang's own word, never "argument" (a write as a call on the element is shown, not yet confirmed) | "Don't use argument there in json, we use \"property\" in plang, does that work?" |
| 36 | A write is a Data of type call on the element: `value` holds element and verb, `property` what it is called with; a goal call the same | "Yes" (to "Is this the shape?") |
| 37 | Stage 2's browser half (2a) is built now against a stand-in server; the real server (2b) after `webserver` stages 3 and 5 | "A" (to the orchestrator's: a, 2a now with a stand-in; b, wait) |
| 38 | `call` calls a goal and nothing else. What is asked of an element (`show`, `hide`, `focus`, `scroll`, `remove`, the writes) is a Data of type `element` (`value`: element and verb; `property`: what it is given). Replaces 26 and 36 in that. An event holds either | "I feel like call type is covering to many different actions, could that be t he case?", then "Yes" (to the split) |
| 39 | A Data of type `event` is a binding (`element`, `on`, `when`) and a list, `action`: each entry the Data the server could send on its own (`element`, `call`), run in order. plang's `on.event` holds one action today: the plang side is measured with the builder | "This looks like 2 actions to me, first event  binding then the action, is the structure rather stay, what if plang code is '- on click...., hide #panel, show #box'", then "Yes" |
| 40 | Around what plang.js does itself, only `return false` stops what comes next; anything else lets it go on | "Yes" (to "Is that the rule?") |
| 41 | `navigate to` is a Data of its own type, `navigate`, its value the address | "I would say the type should be navigate, not element" |
| 42 | `navigate` has what the browser's history has: an address as its value, `replace` for `replaceState`, and `step` for back, forward and reload (0), as `history.go` counts | "Navigate should probably have property like you did before, because we have relpaceState and the other one"; "Isn't there nothing else a history.navigate has?", then "Yes" |
