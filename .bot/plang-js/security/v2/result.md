# security v2: plang.js stage 2a, PASS with one medium, next: coder

Judged `ef1ab1f7d`.

## Finding 3 (medium): a `data:` address is taken as an answer, and its scripts run

`Message.#send` (`js/plang/app/channel/type/message/this.ts:92`) relies on `mode: 'same-origin'` for "never another
site: its html would run as this one's own, beside the user's key". The browser lets a `data:` URL through that mode.
Nothing else looks at the goal's URL.

**Reproduced** in Chromium (a temporary test, removed). `app.goal[address].call()` with
`'data:application/plang,' + encodeURIComponent(line)`:

| Address | Result |
|---|---|
| `data:`, a `call` line (`append` to `body`, html) | script ran in the site's origin, answer `ok` |
| the same, `call({a:1})` | ran |
| `data:`, a plain html line | ran (the error is shown as html by `call`; `pushState` then refused the address) |
| another origin | nothing ran, `ConnectionFailed` |

**Precondition:** the address holds text from outside, e.g. a page that routes itself:
`app.goal[location.hash.slice(1)].call()`. Then a crafted link to the site runs the attacker's script, which can sign
as the user (the key can't be read, but can be used). A server's goal call can name one too, but the server is trusted.

Links and forms are not affected: a `data:` URL's origin is `null`, so they stay the browser's (by reading).

**Fix** (small, in the one door, before anything is signed):

```ts
// data: passes fetch's same-origin mode, and blob: has this site's origin
if (url.protocol !== location.protocol || url.origin !== location.origin)
    throw new AppException(new Error(`${url.protocol}//${url.host} is not this site`, 'NotThisSite', 403));
```

It also stops signing a request for another site before the browser refuses it. Test: the first row of the table
answers an error and `window.pwned` stays unset.

## v1's findings
- **2 (a signed Data that changed is sent as signed): fixed.** Each send signs `data.copy()` (`message/this.ts:111`).
- **1 (a received signature is unchecked and unmarked): unchanged, accepted.** Nothing in 2a reads one as proof.

## Checked, no finding
- Links and forms: own origin only, on the address that is then asked for; `formaction` counted; file inputs stay the
  browser's.
- A redirect to another origin is refused.
- Text and error messages go in as text nodes and `textContent`. Only `code` of kind `html` is html (decision 33).
- The 16 MiB cap is checked before a line is put together. The reader's depth limit is unchanged.
- A send's contract has the method and whole address; the nonce is new at each send.
- Semgrep: 28 findings, none in `js/plang`.

## For stage 2b and `webserver` 3 (notes, not findings)
- Any same-origin link in page content, a user's comment too, becomes a GET **signed by the person who clicks**. The
  server must not take a signed GET as consent to change something.
- A contract has no expiry, and nothing verifies yet: replay (nonce, time) is the server's to settle.
- A goal call in an answer has no depth limit: a goal whose answer calls itself asks forever.

Run by security: only the probe. Not the branch's tests.
