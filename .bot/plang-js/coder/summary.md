# coder, plang-js

**Version:** v7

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

**Code example:** an ask clears by the list, not by what stands beside it on the page.

```ts
// before: the next siblings, as long as nothing was written between
for (let e = this.neighbor; e?.classList.contains(Error.shown); e = e.nextElementSibling) …
// after: ErrorList.clear
this.#error = this.#error.filter(error => !asker.covers(error.asker));
```

**Before (stage 1, v1 to v3):** built, and passed after a round each from codeanalyzer and the auditor (`v2/result.md`, `v3/result.md`). `StoreUnavailable` stays; a large number written as text is stage 3's.

**Next:** codeanalyzer again. Open for the architect: whether a page's own script's call is "the next ask" (now it clears only its own errors), `on.click` (not built), one rule for what a `before` answers (stage 3), parts that land out of order in one `plang-target`, a page's `<body>` attributes. Four tests stay skipped until the signature branch.
