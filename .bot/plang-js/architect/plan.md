# plang.js

The browser side of plang 2, written anew by OBP. It receives a Data and shows it, and it sends a signed Data. It runs no goals. Numbers in parentheses are decisions in `summary.md`.

**Status:** planned with Ingi, nothing built. Plang words the builder has not been measured on are listed under "Open".

**Sources:** branch `webserver`, `.bot/webserver/architect/plan/js.md`, `start.md`, `../summary.md` ("webserver 26" below is its decision 26). v0.1: `main`, `js/plang/`, `Documentation/IdentityInTheBrowser.md`.

## Why

v0.1's client (about 6,200 lines) picks a handler by a message's kind, switches over action names, runs `window` functions by name and is patched for three CSS frameworks. None of that is OBP, and plang 2's server speaks Data, which it does not. So it is written anew (1), in strict TypeScript (14), with no external library in the browser (13).

## What the developer sees

Plain HTML works with nothing written: the web server puts plang.js on every full page (19).

```html
<a href="/product?page=2" plang-target="#list">Next</a>
<a href="/terms.pdf" rel="external">Terms</a>
<form action="/order/create" method="post" plang-target=".cart, #total"> … </form>
```

```plang
- write out %total% to #cart
- append %message% to #chat
- hide #spinner
- scroll to #reviews
- on click on #buy, call /cart/Add, id=%product.id%
- throw "The basket is empty", status 400
- ask "Delete the order?", write to %answer%
- subscribe to website
- before page load, call CountVisitor
```

```js
await app.goal["/product/list"].call({ category: "chairs" })
app.goal["/order/create"].on.call.before(() => spinner.show())
app.screen.element["#order"].on.submit.before(() => app.screen.element["#order"].data.qty > 0)
app.type.error.on.show.before((error, element) => { toast(error.message); return true })   // in place of plang's
```

## The structure

The same names and folders as plang's C#, so a thing is found at the same path in both.

```
app                      the root
app/actor                user (holds the key, signs), service (the server)
app/actor/context        has app; every Data is born with one
app/data                 name, type, value, properties, signature
app/type/item/…          text, html, number, dict, list, file, signature, error, event, call, element, channel, ask, navigate
app/event                a moment, before or after, and what runs
app/goal                 app.goal[address], an object with call and its events
app/screen/element       an element of the page, and the kinds form and link
app/channel/type/…       message (a request and its answer), poll (held open), later socket
```

**The laws it keeps** (1, 4): what needs something else reaches it through context, which has app. A type is one folder, read, written and shown by itself. Nothing asks what kind a message is.

## One load, one submit

1. The browser asks for `/product/5`. The server writes the page with plang.js's script line before `</head>` (19, 20).
2. plang.js makes `app`, and its user takes or makes a key: Ed25519, or P-384 where the browser has none (17). It is kept for good.
3. A form is submitted. The form element answers its data, each input a Data of its type; `app.goal["/order/create"].call(data)` signs it; `app.channel` sends it (8).
4. The answer is one Data per line. `@schema` says who reads the layer, `type` reads its own `value` when asked for.
5. The type shows itself: a value writes what it is into a writer, the wire's or the screen's; a type that looks different on the screen says so in its own class (4).

## What a Data does in the browser

| `type` | What it does |
|---|---|
| a value (text, number, html, …) | an answer that names no element: shown in `plang-target`, else as the page. A step that names one sends an `element` |
| `error` | shown next to the element that made the call; at the top of the page when nothing asked; a lost connection is one of these (11) |
| `event` | bound on an element; on the moment, it calls a goal or asks a verb of an element. It lives in the browser, since the server is stateless (7). The server signs the call inside it, so its values come back unchanged or are refused (30). The user holds it, and it goes with its element (31) |
| `element` | asks something of an element: `show`, `hide`, `focus`, `scroll`, `remove`, and the writes `replace`, `append`, `prepend`, `before`, `after`. Its `value` says which element and verb; what it is given is its `property`, so nothing stands in `properties` (38) |
| `call` | calls a goal, and nothing else: its `value` says which, its `property` with what (36, 38). The code built in 2a has both under `call`, and splits in stage 3 |
| `channel` | opens the long poll (21) |
| `ask` | a dialog, unless the step names an element; the callback goes back untouched. Starts this simple (23) |

**A write lands** (25) in place of the content, or by `append`, `prepend`, `before`, `after`. An appended element whose id is already there replaces that one where it stands. A written part leaves the address bar as it is (webserver 26). A large number is written as text by the number type (27).

**Checking the server's signature is left out for now** (29): the server signs, and https covers what arrives. It is meant to be checked where the browser has Ed25519 (28), once it is settled which key to check against.

**Links and forms** (8, 9, 10): every link and form of the own site goes through plang.js. `rel="external"` opts a link out. Ctrl-click, `target="_blank"`, `download`, `#section` and other websites stay the browser's. `plang-target` is a CSS selector, one element or many. Any later attribute is `plang-…`.

**Building** (34): the source is in `js/plang`, with the folders of `PLang/app`. plang's build runs `tsc`, TypeScript's native program, at a pinned version whose hash is checked. No Node, npm or other JavaScript runtime, no bundler, nothing built is committed: the browser loads the modules itself. Tests run in Chromium through plang's `browser` module.

**Scripts in a part run** (33), as they would on a direct load of the page. They are the app's own template; a template escapes values.

**Goals are addresses** (32): `app.goal["/product/5"]` is one, `app.goal["/product/*"]` and `**` cover many, as plang's goal patterns do. The query is not part of the match, and the browser knows no route.

**Events and customizing** (6, 12): events are held on the actor that bound them, as in plang; every item has `.on`. Code runs before, after, or in place of what the library does. No class is replaced.

## What it needs from plang

| Change | Where |
|---|---|
| a signature covers the bytes as sent, for C# and browser alike; a signed Data keeps its bytes (15). Locked core. The name moves beside the signed record, so plang's store can follow the same rule | its own branch after `encryption`, planned by `ph-architect-webserver` |
| plang checks P-384, taken by the name in the signature (17) | with the branch above, to be agreed |
| a large number written as text (27) | this branch |
| the server serves the script and the service worker, and writes the script line; the layout is split once, by its first asker (19, 20) | this branch, on `webserver` stage 5 |
| a write, a verb, an event sent to the browser | this branch |
| `before page load` (22): a request that asks for html; never for a file, and not on a followed link, so no access check there | `webserver` stage 5 |
| `subscribe to website` (21) | the open connection's branch |
| method and address as a contract on the signature | `webserver` stage 3 |

The patterns (`obp-patterns.md`): a type per kind, decided at birth (2) is each `type/item` folder; one question, one member on the element (12) is an element answering its data and showing a Data; the first asker loads it (11) is a goal object, its events and the split layout; one door (7) is the channel in and out.

## Stages

The heavier way, a review after each stage: it signs, and it takes what comes from outside.

| | Stage | The developer gets |
|---|---|---|
| 1 | **The Data.** app, context, data, types, the reader and writer, keys, signing. Tested against plang's own signing | nothing seen yet |
| 2 | **On the page.** The server serves plang.js; links, forms, goals, writes to elements, errors, history, the service worker that signs page loads | a website that works |
| 3 | **From the server.** Verbs and events sent, customizing, `ask` in its simple form | a page plang steers |
| 4 | **Held open.** `subscribe to website` and `to page` | pushed messages |

Stage 1 is carved: `stage-1-data.md`, its tests in `plan/`. Ingi: "Yes, start", test designer first.

Stage 2 is in two (37): **2a**, the browser against a stand-in server (`stage-2a-page.md`), now; **2b**, the real server, the service worker, file inputs and the plang tests, after `webserver` 3 and 5.

Stage 3 is in two as well: **3a**, the browser against the stand-in (`stage-3a-server.md`); **3b**, plang writing these. `ask` leaves stage 3 for `webserver`'s `ask` branch.

For stage 2: bot containers run as root, so their Chromium needs `--no-sandbox`, which `os/system/browser/Headless.goal` doesn't pass; the image's link alone won't make `browser.start` run there.

Waits on: stage 1 can be written now, and only its proof against plang (and P-384 there) waits on the signature branch; stage 2b (the real server) on `webserver` 3 and 5; stage 4 and `ask` on their `webserver` branches, `ask` on `encryption` too.

**Later, each its own branch:** the whole of `ask` (23), the debug bar and the on-screen notes (24), a WebSocket channel.

**Left behind:** all of v0.1's client. Its P-256 keys, so its visitors are new when a site moves (18). Framework adapters, action lists, `execute`.

## Open

| # | Question |
|---|---|
| 4 | Parked (29): against which key would the browser check the server's signature? |
| 8 | Plang words to measure with the builder: `append … to #x`, `hide #x`, `scroll to`, `focus on`, `on click on #x`, `navigate to`, `subscribe to website`, `before page load` |

## Carried forward from stage 1's build

| To | What |
|---|---|
| Stage 2 | The send signs a copy of the Data each time: `encode` writes the record kept at signing, so a Data changed afterwards is sent as signed (security, finding 2) |
| Stage 2 | The channel caps the size of what it reads; a publish must carry `js/plang` |
| Stage 2 | A browser that refuses site data signs with a key that lasts as long as the page; a silent database fails the signing (`StoreUnavailable`) |
| Stage 3 | Large numbers written as text by the number type (27): one line on the surface golden, and `properties` needs the number's record so it doesn't come back as text (`coder/v1/result.md`) |
| Stage 3 | A `signature` on a Data is not proof: nothing checks it until 28 is built (security, finding 1) |
| Stage 2b, `webserver` 3 | A same-origin link in page content, a user's comment too, is a GET signed by whoever clicks: a signed GET is never consent to change something. Replay (nonce, time) is the server's to check (security v2) |
| Stage 3 | A goal call in an answer has no depth limit: a goal whose answer calls itself asks forever (security v2) |
| Stage 2b | A Data the page signs again sends the page's signature alone, where plang signs over the author's: sign over, or drop them on purpose (auditor v10, B1) |
| Stage 2b | Pin that plang accepts a signed dict, and the four unpinned node reads (auditor v10, B2, B3) |
