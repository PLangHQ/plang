# plang.js: what the server's plan knows about it

For whoever plans the browser's side. Written 2026-12-30 by the architect of `webserver`, from the talk with Ingi. The numbers in parentheses are decisions in `../summary.md` on the branch `webserver`, with Ingi's words beside each.

## Settled by Ingi

- **A full rework, as OBP, on a branch of its own** (66): "The plang js framework will need full rework, it doesn't follow Obp, so it's a special branch".
- **Other signing algorithms come with it** (67): "Plang needs to learn other signing algos, but this comes with Plang js". The server's branch takes Ed25519 as given.
- **What the browser sends is a Data, signed** (20, 24). A link's query is sent the same way, and a goal can't tell a visitor whose page signs from one who opens the link for the first time.
- **The address is the browser's own** (26): it knows what it asked for and shows it when the answer is a page. A part, `write out %count% to #cartCount`, leaves the address. `navigate to "/order/%id%"` puts another there, through the history, and loads nothing. `redirect` is a 302 and another thing.
- **What it asks for is answered in plang's own format, as a Data** (27). A file goes as itself, with its own type (28).
- **Each `write out` arrives at once** (47), so a page is shown piece by piece.
- **An unsigned visitor who opens a page that needs a signature** gets a small page with plang.js. It makes the key if there is none, asks the same address again signed, once, and shows the answer (62).
- **The open connection is one long request, no WebSocket** (49). To one identity, to everyone, to everyone on a page (48).
- **Subscribing** (50, 51): the server's answer holds a signed note that says which page. plang.js sends the notes of the page it shows, and they take the place of the ones it had. A page with none is the unsubscribe.
- **`ask` gives a callback** (52 to 57): small, signed whole, what the developer sends along encrypted. plang.js sends it back with the answer and never opens it.

## What the server will take (the plan for `webserver`, stage 3)

A signed request is a Data in plang's own format, `application/plang`. Its signature has a contract that says the method and the whole address with its host: `plang request POST https://plang.is/order/create` (76). Not the Data's `properties`: those go along when a value is passed on, and a server could then sign a stranger's request.

| The request | Where the signed Data is |
|---|---|
| has a body in plang's format | it is the body |
| has no body (a page load, a link) | in the header `X-Signature`, and it holds nothing |
| has another body (a file) | in `X-Signature`, its value the hash of the body and its content type |

- It covers the bytes as they were sent (71), so the client signs what it sends and nothing is written again.
- A signed body and an `X-Signature` on one request is a 400 (82).
- A body may name plain types only: text, number, bool, datetime, list, dict, binary (87, not yet said to Ingi).
- The host is signed too. v0.1 signs the path and the method alone, and a website could then send a visitor's request on to another.
- A signature lasts 5 minutes and is used once. v0.1's client corrects its clock by the server's (`clockOffsetMs`), and that is needed here too.
- plang.js says that it is the one asking in `Accept`. That decides whether the answer is a part or a whole page, never the signature: a service worker signs page loads too, and those need html.
- The exact text of the contract is settled in that stage. It will be in this file when it is.

## The key

Settled since (72): Ed25519, with P-384 where the browser has none, and v0.1's P-256 keys are left behind. What stood here before:

| | |
|---|---|
| v0.1's client | ECDSA P-256. The identity is the SHA-256 of its public key as a jwk, in hex |
| plang 2 | Ed25519 alone (`PLang/app/module/signing/code/Ed25519.cs`). The identity is the public key itself, URL-safe base64 |
| Ed25519 in a browser | Chrome 137, Firefox 129, Safari 17 and later (caniuse, looked up 2026-12-30). For Samsung Internet it was listed as not supported, or not listed |

- With Ed25519 alone, an older phone can't sign, and a visitor of a v0.1 site is a stranger when the site moves to plang 2, since the identity in the site's tables is another one.
- The architect's suggestion was that plang 2 also learns P-256. Ingi put other algorithms with this branch (67). Which ones hasn't been said.
- `ISigning` is a `[Code]` slot, and a signature names its algorithm (`PLang/app/type/item/signature/this.cs`, `Algorithm`), but its check asks for the one provider that is there (`Covers`) and never looks at that name. That is what a second algorithm changes.

## What v0.1 has

`js/plang` on `main`: about 6,200 lines of TypeScript in 34 files, last changed 2026-11-27. Its README says how it is built and put in an app. The parts that hold something learned the hard way:

| File | What it knows |
|---|---|
| `crypto/KeyStore.ts` | where each browser keeps a key: IndexedDB as a key no script can read, else localStorage |
| `sw/plang-sw.ts`, `net/NavigationSigner.ts` | the service worker that signs page loads; how an open tab gets a new version without losing what was typed |
| `net/PollRequest.ts` | the open connection: connects again after 10 s. The ping is the server's, every 20 s (`PLang/Modules/WebserverModule/Program.cs`) |
| `navigation/HistoryNavigator.ts`, `OverrideNavigator.ts` | back, forward and the address |
| `handlers/` | render, text, stream, error, ask |

The debug bar and the notes on the screen (`debug/`, `channels/log/`, `ui/DialogManager.ts`) are about 2,500 of those lines. Whether they come along hasn't been talked about.

Read first, on `main`: `Documentation/IdentityInTheBrowser.md`, `Documentation/patterns/{FirstPageLoad,PageLayout,PartialUpdate}.md`.

- A service worker isn't there on the first visit, and a hard reload goes around it. So a page load can always be unsigned.
- An image, a script or a css file the browser fetches itself is never signed.
- v0.1 has one connection for each identity, so a second tab gets nothing (by reading). Here the server keeps a list of connections, one for each tab.

## Not talked about yet

1. The key (above).
2. What a write to an element looks like in the answer: which element, and whether it takes the place of what is there or is added to it.
3. How an app gets the script: from the server itself, or as a file in the app.
4. What the browser shows by itself: errors, that the connection is gone, its languages.
5. Whether the debug bar and the notes come along.

## What waits for what

The design can start now. To run it against plang 2 needs stage 3 of `webserver` (signatures), and stage 5 (pages and the layout). The open connection and `ask` each have a server side of their own, on branches after this one, `ask` after the encryption branch too.
