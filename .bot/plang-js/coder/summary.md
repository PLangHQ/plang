# coder, plang-js

**Version:** v18

**What this is:** plang.js, the browser side of plang 2. Stage 1 reads, holds, writes and signs a Data in plang's own format. Stage 2a puts it on the page: links and forms are sent as signed Data, and the answers are shown. The server is still a stand-in, in the tests.

**What was done (v4, stage 2a):**
- `js/plang/app/start.ts`: the script a page loads. It sets `window.app` and takes the page's links, forms, back and forward.
- `goal/`: `app.goal[address].call(data)`, `on.call.before/after`, patterns with `*` and `**`.
- `channel/type/message`: one request and its answer, a Data per line. The contract and the 16 MiB cap stand here.
- `screen/`: the elements (form, link, page), what a CSS selector names, and the screen's writer.
- `event/`: events, held by the user actor.
- `type/code` (html its kind) and `type/item/call` (an element's verb, or a goal).
- Tests: `PLang.Tests/Wire/js/plang/{Send,Show,Goal,Failure}Tests.cs`.

No C# production code changed. Details, choices, and what in the plan didn't hold: `v4/result.md`.

**What the reviewer flagged, and what changed (v5):** `href="#"` replaced the page, a bad selector binding broke every form, scripts ran out of order, a server's goal call wiped the error before it, two kinds of input were lost silently, a link with a `*` was refused; and six smaller shape findings. All fixed. Details: `v5/result.md`.

**The second and third rounds (v6, v7):** an answer's errors could still be lost, come back, or pile up, each time at another place. The screen now holds its errors in one list, `app.screen.error`: each with what it is shown as, who asked, and the answer it is part of. Details: `v7/result.md`.

**The fourth round (v8):** an error a script of the answer took away was not put back, and back was taken for the page's own code. Errors stand again after each whole line, and the page's own code is an asker of its own (`app.screen.script`). Details: `v8/result.md`.

**After the auditor (v9):** an input's name can no longer stand in for a form's own member, an address that isn't this site's is refused before anything is signed, and a goal call with no input is a GET. Then runtime2 (encryption) was merged and its wire followed: `contract`, a signature over another, and the signed bytes escaped as plang's. plang accepts the browser's Ed25519 signature. Left: P-384 in plang, and the signature over the bytes as sent (`signature-bytes`). Details: `v9/result.md`.

**codeanalyzer's round on v9 (v10):** whether an address is this site's was answered in two places that differed, so a link to a file the page's own code made was taken and then refused. The goal answers it now (`goal.isThisSites`). `Signature.under`, read by a test alone, is gone. Details: `v10/result.md`.

**Stage 3a (v11):** an answer steers the page. `element` asks a verb of an element, `event` binds a list of actions, `navigate` moves the address or the history, and `call` calls a goal only, 16 deep at most. A page's own code runs before and after a click, a submit, a goal call and an error shown (`app.type.error.on.show`); only `return false` stops. Everything that comes back to an asker is an `Answer`; `Message` is one with a request. Left: 3b (plang writes these), and two questions for the architect. Details: `v11/result.md`.

**codeanalyzer's round on stage 3a (v12):** an event's run wiped the errors of the submit or click it belonged to, and a late `navigate` moved the address under another page. Errors now go once, at the person's click or submit, and the page answers `isPast` for content, address and history alike. `submit` is a form's moment only, `Data.item()` says an entry or why it can't, and a value says its truth (`isTruthy`). Findings, gate and what is open: `v12/result.md`.

**The second round on stage 3a (v13):** with a real mouse or Enter, the submit still took away the error of the click that caused it, and an error of `<body>` stood outside the page for good. A `Click` now holds the errors that were there when it came, and only those go. An asker that isn't in the page (`isInPage`) has its error on the page. Tests press the browser's real mouse and keys (`Page.Press`, `Page.Enter`): `v13/result.md`.

**The tester on stage 3a (v14):** no wrong behaviour, but seven guards could be taken away with every test green. Each has a test now, seen red on its own break. The errors a clear takes are named `error`. `v14/result.md`.

**The auditor on stage 3a (v15):** the rest of a slow answer wrote and bound on the page the person had moved to. An answer is about the page it was asked on or the one it brought (`Page.shows`, `Answer.isGone`); when that is gone, its writes, bindings and moves do nothing. `v15/result.md`.

**After five rounds on stage 3a (v16, `architect/plan/brief-coder-3a-fix.md`):** a click with a before that waits is held (`Click.hold`), and done when all have passed. The server's events are their own kind (`ServerEvent`): bound once, and gone with the page that brought them, on `body` too. A link's or form's answer the person has gone on from writes nothing. `v16/result.md`, with the limits.

**codeanalyzer on that (v17):** a held click is of the button, not of the node that was hit in it, which a `before` may redraw. A signed entry of a list or dict is its value, holding its signature; C# reads none yet, which 3b needs. `v17/result.md`.

**The second round on that (v18):** a button a `before` disabled is sent with its name and value, in a post, a get, and a form the browser sends itself. A click on a control inside a label asked without end when its `before` waited; it is the control's click now. `v18/result.md`.

**Code example:** who asks is said, never read from what is missing.

```ts
// before: back and the page's own code looked the same
call(raw?: unknown, asker?: Element, …) { if (!asker) page.clear(); … }
// after: each asker starts the goal itself
link.follow()   →  this.clear(); new Goal(address, app).start(this)
page.follow()   →  this.clear(); new Goal(location.href, app).start(this)     // back and forward
goal.call(raw)  →  script.clear(); this.start(script, raw)                    // the page's own code
```

**Before (stage 1, v1 to v3):** built, and passed after a round each from codeanalyzer and the auditor (`v2/result.md`, `v3/result.md`). `StoreUnavailable` stays; a large number written as text is stage 3's.

**Next:** codeanalyzer, on this round's change. Open for the architect: whether a page's own script's call is "the next ask" (now it clears only its own errors), parts that land out of order in one `plang-target`, a page's `<body>` attributes. Four tests stay skipped until the signature branch. From stage 3a: the lists in `v16/result.md` and `v17/result.md` (v18 adds none).
