# security v3: plang.js stage 2a after the auditor, PASS, next: auditor

Judged `051cee727`.

## Finding 3 (medium, a `data:` address runs script): fixed
`Message.#send` asks `goal.isThisSites` (protocol and origin) before `#signed`, so `data:`, `blob:` and another origin are
refused unsigned. It is the only `fetch` in plang.js, links and forms ask the same member, and a redirect is still refused by
`mode: 'same-origin'`. The test covers the three rows and counts the signatures made (read, not run by me).

## Checked, no finding
- **A form's input names:** every DOM member plang.js calls on a node that can be a form is read off the prototype; `node` is
  protected. What is left calls members on inputs, buttons, the error `div` and fragments.
- **Signed bytes' escaping:** `\\` stays, `\"` becomes `\u0022`, so two different claims don't give the same bytes. A lone
  surrogate would differ from C#, which fails a verification, never passes one.
- **A signature over another:** the recursion is bounded. The outer reader goes through the whole `value` with its 64 levels
  before any inner reader starts again at 0.
- **A signature over two values:** refused.
- **A goal call with no input is a GET:** still signed with method and whole address. No more authority than the POST had.
- **C# against `runtime2`:** the browser module's catches take the `AppException` the cdp pipe now throws; `long` and `decimal`
  read from text as judged in v1.
- **Semgrep:** no finding in a file the branch changed.

## Note, not a finding
`document` has A1's trait (the coder says so too): page content with `<img name="baseURI">` or `<form name="addEventListener">`
would stop plang.js taking links and forms, which the browser then sends itself, unsigned. It takes markup on the page with
chosen names, and whoever writes the page's html is already trusted to run scripts. A server that shows others' html has to
strip `name` as well as scripts. By reading, not probed.

## For stage 2b and `webserver` 3 (from v2, unchanged)
A signed GET is no consent; a contract has no expiry and replay is the server's to settle; goal calls in answers have no depth
limit.

Not run: the tests and the gate (the coder's, on `b4d32e67c`).
