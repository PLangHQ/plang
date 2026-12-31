# Brief: coder, plang.js stage 2a, after the auditor (v8)

Read `.bot/plang-js/auditor/v8/report.md`.

## Do, each with a test seen red first
- **A1, A2:** an element reads and writes its node so that no input's name can stand in the way, in one place (the element). Tests with inputs named `matches`, `elements`, `after`, and an appended form with `<input name="id">`.
- **A3:** an address of another protocol or origin is refused before anything is signed (`security/v2/result.md`, finding 3). Test: the `data:` row runs nothing.
- **A4:** the two tests.
- **A5** (decided): a goal call with no inputs is a GET, from the server as from the page's `call()`.
- **Then merge `origin/runtime2`** (encryption, `d5846d1e7` or later) and follow its wire: a signature's field is `contract`, not `contracts`, in the layer and in what is signed; read `data/schema/signature.cs` and `type/item/signature/this.cs`. A number keeps its kind; a record between apps says no name; `properties` is neither sent nor read. Keep `browser/type/cdp/this.cs:87`'s fix if runtime2 still lacks it.

Not this run: the signature over the bytes as sent (branch `signature-bytes`), P-384.

## Gate
`./dev.sh full` on the last commit, counts and reds by name. No `.pr` by hand.

## For the reviewers
Judge this round's change and what it touches. Break code only where a silent failure would really hurt; a step that runs long says why.
