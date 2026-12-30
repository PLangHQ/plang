# coder, plang-js

**Version:** v1

**What this is:** stage 1 of plang.js, the browser side of plang 2. It reads, holds, writes and signs a Data in plang's own format, so a page and plang can speak the same values. Nothing is seen on a page yet; that is stage 2.

**What was done:**
- `js/plang/`: strict TypeScript in the folders of `PLang/app`, no library. `app`, its actors, context, `data`, the types (`text`, `number`, `bool`, `null`, `dict`, `list`, `signature`, `error`), plang's format, the user's identity and key, the store.
- `plang.js.targets`: compiles it to `<OutDir>/js/plang` with TypeScript's native compiler, pinned by version and hash. No Node, no npm.
- `cdp/this.cs`: DevTools' messages are born with a context, so `browser.start` can speak to its page again.
- `number/kind/long` and `decimal` read a number written as text.
- `dev.sh`: a change in `js/plang` runs the Wire suite.
- Tests: `PLang.Tests/Wire/js/plang/` to C#'s names, and new ones for what nothing guarded.

**Open:** writing a large number as text changes the pinned surface by one line, so it waits on the architect. The code and what comes with it: `v1/result.md`.

**Next:** the architect's answer; then the review. Four tests stay skipped until the signature branch.

**Code example:** a type is one folder that reads, makes and writes itself.

```ts
export default class Bool extends Item {
    static readonly type = 'bool';
    static read(reader: Reader, type: Type): Bool { return new Bool(reader.bool(), type); }
    static create(raw: unknown, type: Type): Bool | null { return typeof raw === 'boolean' ? new Bool(raw, type) : null; }
    async letters(): Promise<string> { return this.#is ? 'true' : 'false'; }
    async output(writer: Writer): Promise<void> { writer.bool(this.#is); }
}
```

```js
const data = app.type.plang.decode(text, app.actor.service.context);        // a Data, never an exception
const signed = await app.actor.user.identity.sign(app.actor.user.context.ok({ qty: 2 }));
```
