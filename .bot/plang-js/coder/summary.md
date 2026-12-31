# coder, plang-js

**Version:** v4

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

**Code example:** a value lands and shows itself; nothing asks what kind it is.

```ts
// a call lands on the element it names; any other value where the asker's answers go
override async land(data: Data, message: Message): Promise<void> { … element.get(selector).write(verb, …) }
```

**Before (stage 1, v1 to v3):** built, and passed after a round each from codeanalyzer and the auditor (`v2/result.md`, `v3/result.md`). `StoreUnavailable` stays; a large number written as text is stage 3's.

**Next:** codeanalyzer on stage 2a. Open: `on.click` (not built), one rule for what a `before` answers (stage 3), the bench's `build` part, and four tests skipped until the signature branch.
