# plang.js: planning (nothing decided yet)

A talk with Ingi, started 2026-12-30. Nothing is built and no bot is started.

Ingi's words, through the orchestrator: "Yes I want to start to plan it, start a new branch on ph bot".

## Start from

| What | Where |
|---|---|
| what the server's plan knows about plang.js, with what Ingi has settled (20, 24, 26 to 28, 47 to 57, 62, 66, 67) | branch `webserver`, `.bot/webserver/architect/plan/js.md`, `start.md`, `../summary.md` |
| v0.1's client (about 6,200 lines) | `main`, `js/plang/` |
| how v0.1's browser side behaves | `main`, `Documentation/IdentityInTheBrowser.md`, `Documentation/patterns/{FirstPageLoad,PageLayout,PartialUpdate}.md` |

## The frame (the architect's, not confirmed)

plang.js is the far end of plang's `output` channel and of `%!user%`: it receives a Data and shows it, and it sends a Data, signed. It runs no goals.

## Found by reading (not run)

1. **A signature is checked by writing the Data again, never over the bytes that arrived.** `type/item/signature/this.cs` (`Covers`) → `data/this.Output.cs` (`Digest`) → `module/crypto/type/hash/digest/this.cs` (plang's writer over a `Utf8JsonWriter` with no options). So non-ASCII and `+ < > & '` are hashed escaped, and the signed metadata is rebuilt the same way (`this.Wire.cs`, `ToSigningBytes`; `created` formatted "O" again). A signer that isn't C# must write every byte as C# does. The browser would be the first one. It bears on `webserver` stage 3, which settles what a signed request is.
   - `ph-architect-webserver` read it too and agrees. It hits every request, not only odd text: `created` has `+00:00` (hashed `\u002B`), a base64 hash often has a `+`, an address has `&`.
   - Whatever the answer, it must hold: one rule for C# and browser signers; the signer's fields go the same way as the value; a Data's name stays unsigned; a signature that is kept and checked again (`Check(context)`) has no arrival bytes today, so the bytes are kept with it or that check needs its own answer (the hard part).
2. The signature names its hash kind, and `sha256` is there, so the browser needs no keccak.
3. The signature's algorithm name isn't looked at: `Covers` takes the one `ISigning`.

## To settle, one at a time

1. What the signature covers: the bytes as sent, or a re-write as today (locked core).
2. The key: P-256, Ed25519 or both.
3. What a write to an element is, on the wire.
4. What plang.js is made of, as OBP: the Data's type shows itself, in place of v0.1's kinds and action lists.
5. What the server may run in the browser (v0.1 calls any `window` function by name, `handlers/ExecuteHandler.ts`).
6. How an app gets the script.
7. What the browser shows by itself: errors, a lost connection, its languages.
8. The debug bar and the notes on the screen.
9. A v0.1 visitor's identity when a site moves.

## Decisions

| # | Decision | Ingi's words |
|---|---|---|
| 1 | The library is redesigned by OBP: a root `app`, context, Data. All that moves between browser and server is a signed Data. Each type is responsible for itself and knows how to render itself. What needs other information reaches it through context, which has app | "we need to redesign the library according to obp. There should be root, app, Context, Data. All data moving between browser and server is data, signed. We need types, each object is responsible for it self, each types should know how to render it self. Any method needing to access some other info should have access to context, context has app" |
| 2 | The code structure is understood together before detail questions (the signing question waits) | "before you start with a question like that, you and I need to understand the code structure" |

## The skeleton (proposed by the architect, not confirmed)

```
app                     the root
app/actor               user (holds the key, signs), service (the server)
app/actor/context       has app; a Data is born with one
app/channel             what goes to and comes from the server
app/screen/element      #cart: shows a Data
app/data                name, type, value, properties, signature
app/type/item/…         text, html, dict, list, number, file, signature: each writes itself
```

| # | Decision | Ingi's words |
|---|---|---|
| 3 | The page is `app.screen`, its elements `app.screen.element["#cart"]`, as `#cart` means in plang already. The rest of the skeleton is "very close" | "Yes on screen"; "Yes very close" |

Shown to Ingi, no answer yet: `app/type/item/signature` with `app/actor/identity` signing; three channels (`message`, `poll`, later `socket`) giving lines to one reader; parsing by `@schema`, then `type`, the value lazy. Parked: `JSON.parse` rounds large numbers; what a signature covers.

| # | Decision | Ingi's words |
|---|---|---|
| 4 | A type renders itself as in C#: a value writes what it is into a writer (wire or screen); a type that looks different on the screen says so in its own class | "Yes" (to "Is this what you mean by each type rendering itself?") |
| 5 | `callGoal` becomes `app.goal.call(…)`; goal is an object, so more can be defined on it | "In want to change callGoal to app.goal.call(...), goal is then an object so we can define stuff on it if we like" |

Asked, not answered yet: does an element answer for its own data (`element.data`), with no form handler?

| # | Decision | Ingi's words |
|---|---|---|
| 6 | A goal is picked by name and calls itself: `app.goal["/x"].call(data)`. It has events, `on.call.before/after` | "I think first yes, and I love the events" |

Asked: where events go in the app structure (answered: held on the actor that bound them, as plang). Ingi: "The app structure I've been calling ABP, app based pattern". Next: forms.

| # | Decision | Ingi's words |
|---|---|---|
| 7 | The server binds an event in the browser by sending a Data of type event; plang.js holds it as a JavaScript listener, since the web server is stateless. No JavaScript is sent | "It has to be js because it is stateless, the window app is statefull so it can hold that event"; "It should send Data, type=event, and then a)" |

Parked: the server signs the event's call so its values come back unchanged; which actor holds an event the server bound.

| # | Decision | Ingi's words |
|---|---|---|
| 8 | A form is its own kind of element: it answers its data and calls its action as a goal (`app.goal[action].call(data)`). Plain HTML, nothing written; `on.submit` and `submit()` as other elements | "Yes forms, how to submit it", then "Yes" |

Parked: what `app.goal[...]` takes in the browser is an address (`/product/5`), while the server's route is `/product/%id%`.

| # | Decision | Ingi's words |
|---|---|---|
| 9 | Every link to the own site goes through plang.js with nothing written; `rel="external"` opts one out. A link or form takes `data-target`, a CSS selector (one or many elements), and the answer is shown there | "Yes, and yes on rel external, could we also set target on the link/form, so when we click a link, the result would render to that target"; "Btw target is css selector, so it could be one or more items"; "Ok" (to `data-target`) |

The architect's, not confirmed: the server's own `to #x` wins over `data-target`; with a target the address bar stays.
| 10 | The attribute is `plang-target` (replaces `data-target` of decision 9); any later attribute is `plang-…` | "Or plang-target, pl-target?", then "Yes" |
| 11 | An error is a Data of type error that shows itself, by default next to the element that made the call (top of the page when nothing asked). This is customizable, and so is anything else the library does | "Yes, but this needs to be customizable, I think we need to give that power to use as well with anything else" |
| 12 | Everything is customized by events: code runs before, after, or in place of what the library does. No replacing a type's class | "Yes" (to "events for everything, rather than also letting a developer replace a whole type class?") |
| 13 | No external library, unlike v0.1 | "I also don't want any external library like we had in 0.1, there is no need for it" |
| 14 | TypeScript, strict | "Yes typescript, and be strict" |
| 15 | A signature covers the bytes as sent, for C# and the browser alike (locked core). A signed Data keeps its bytes (a second copy, only for signed Data); the developer never sees or thinks about it. Changing the value drops the signature, as today | "Hmmm... I would have thought bytes, but when you say we need to keep the bytes on the server makes me wonder"; "Ok, transporting is majority of the signatures do it's fine. Having double only when doing step \"- sign %order%....\", it is ok to keep double I guess, and it is not something you need to think about, am I understanding it correctly" |

Decision 15 is to be built in its own small branch from runtime2, after `encryption`, planned by `ph-architect-webserver`; `webserver` stage 3 and plang.js take it from runtime2. Their finding (read, not run): plang's store writes a record's name while the hash leaves it out, so for a kept file to be the signed bytes the name must stand on the signature layer beside the record.

Asked, not answered: the browser's key, a) P-256 always (suggested), b) Ed25519 only, c) Ed25519 else P-256.

From `ph-architect-webserver`: a signed request's method and address go in the signature's `contracts`, not in `properties` (`js.md` is corrected after stage 1). Whether `properties` is signed and sent at all is open with Ingi on `encryption` (question 60), so which element a server write goes to, and replace or add, must not be placed there until it is answered.
| 16 (being settled) | The browser's key: Ed25519, with an elliptic-curve fallback; P-256 is not to be the choice, a P-3xx is | "Let's start with a, but p-256 is no longer recommended, I think p-3xx is now, but I feel that we should have ed25519 and the other as fallback" |

Parked with it: v0.1 visitors hold P-256 keys; with P-384 they become new visitors unless plang also checks P-256.
| 17 | The browser's key is Ed25519, with P-384 where the browser has no Ed25519; no P-256. plang learns to check P-384, taken by the name in the signature (closes 16) | "Sorry, should have said a), Ed with p-386 as fallback" (P-384: there is no P-386) |

The architect's, not confirmed: a returning visitor keeps the key they have; v0.1's P-256 keys are left behind, so those visitors are new when a site moves.
| 18 | v0.1's P-256 keys are left behind (confirms the note under 17) | "Yes left behind" |
| 19 | The web server serves plang.js itself: it puts the script tag on every full page, serves the service worker at the root, and the script's address changes with the version. Nothing is copied into an app; a setting turns it off | "Yes" (to "Should the web server put plang.js on every page by itself?") |
| 20 | The server writes the script line before `</head>` in full pages only; a layout is split once, by its first asker, so there is no search per request; a whole document without a layout is searched up to `</head>`. The code is the architect's sketch, nothing built | "Ok" (to "Is this cheap enough?") |

Asked, not answered: the long poll. The app has a setting, and the server tells the page to open the channel with a Data of type channel.
| 21 | `subscribe to website` is a step, like `subscribe to page` but not ended by leaving a page; it opens the long poll. No webserver setting | "I think it is a setting on the webserver, or the event for that first request to the server … maybe it's rather \"- subscribe to website\", that would always keep open connection"; "Step is enough" |
| 22 | A moment `before page load`: a request that asks for html is a fresh page (first visit, new tab, reload). Belongs to `webserver` | "but I think we can"; "Yes" (to "Do you want `before page load` as a moment?") |

Where 19 to 22 are built (`ph-architect-webserver`): `before page load` in `webserver` stage 5, nothing added to the locked core (the module declares it), after `before request`, only when a page's goal runs, never for a file, not on a followed link, so it is no place for an access check. `subscribe to website` with the open connection's branch. Serving the script and its line in the server part of plang.js's branch; stage 5 gives a layout split once.

Asked, not answered: does `ask` open in a dialog unless the step names an element (suggested yes)?
| 23 | `ask` has more options and shapes than we've covered and gets a branch of its own. It starts simple: a dialog unless the step names an element | "I think we need a branch around 'ask', there are all kinds of option/structure possible, let's start with simple, just as you suggested" |
| 24 | The debug bar and the on-screen notes are a later branch; the first version writes errors to the browser's console | "Branch later" |
| 25 | A write to an element replaces its content by default; also `append`, `prepend`, `before`, `after`, `remove`. Appending an element whose id is already there replaces that one where it stands. Where the way is carried on the wire waits on `encryption`'s question about `properties` | "Yes, are append and prepend enough?", then "Yes" (to the set, with the same id replacing in place) |

Next: show, hide, focus, scroll, which are asked of an element, not ways of writing.
| 26 | `show`, `hide`, `focus`, `scroll` and `remove` are asked of an element: a Data of type call (the element and the verb), the same value an event runs. `remove` moves here from the writes of decision 25 | "Sounds great" |
