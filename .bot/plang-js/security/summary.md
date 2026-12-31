# security, plang-js

**Version:** v2. **Verdict: PASS** on `ef1ab1f7d`, with one medium: next is the coder.

**What this is:** review of plang.js stage 2a: links and forms sent as signed Data, answers shown on the page (html,
with scripts run), goals, events and errors. The server is a stand-in in the tests.

**What was done:** semgrep, read of the message, screen, goal, call and type code, one Chromium probe (removed after).
v1's finding 2 is fixed. Details: `v2/result.md`, `../security-report.json`. The branch's tests were not run.

**Open:**
- Medium (finding 3): a `data:` goal address is taken as an answer and its scripts run in the site's origin. Fix in
  `Message.#send`: refuse what isn't the page's own protocol and origin, before signing.
- For `webserver` 3 / 2b: a signed GET is no consent; replay is unsettled (`v2/result.md`).

**Code example** (the guard that isn't enough):

```ts
// data: passes this mode, so it is not "this site only"
const request: RequestInit = { method, cache: 'no-store', mode: 'same-origin' };
```
