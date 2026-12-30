# Stage 1: The Data

**Goal:** plang.js can read, hold, write and sign a Data, shaped as plang's C#. Everything later stands on this.

**Scope:** `js/plang` and its build; `app`, `app/actor` (user, service), `app/actor/context`, `app/data`, `app/type` with `text`, `number`, `bool`, `null`, `dict`, `list`, `signature`, `error`; the wire reader and writer; the user's key and signing.
**Not here:** elements, links, forms, goals, events, channels, the screen writer, `html`, the server's part.

**Dependencies:** none to write it. Proving a signature against plang (and P-384 in plang) waits on the signature branch.

## Design

Decision numbers are in `summary.md`.

- **Source** (34): TypeScript, strict (14), in `js/plang/`, folders as `PLang/app`. Built by plang's build with the native `tsc`, pinned, its hash checked before it runs. No Node, npm, other JavaScript runtime or bundler; nothing built is committed. No external library in the browser (13).
- **The build** (the architect's, 2026-12-30): a root `plang.js.targets`, imported where `os.targets` is. It downloads `tsc` (`DownloadFile`), checks it (`VerifyFileHash`), unpacks and caches it under `obj/`; version and hashes are its properties. Output is `$(OutDir)js/plang/`, never under `$(OutDir)os`, which is a link into the source.
- **Tests in stage 1** (the architect's): C# (TUnit) serves the built js and a test page on 127.0.0.1 and asks Chromium through plang's browser classes. A headless browser can't hear its page yet, and `file://` blocks module imports. plang tests come with stage 2.
- **OBP** (1, 4): a type is one folder that reads, writes and shows itself. The reader picks a type by its name from `app.type` and asks it to read; nothing asks what kind a thing is. What needs something else reaches it through context, which has app. A Data is born with its context.
- **The wire** (read `PLang/app/data/reader/this.cs`, `data/schema/signature.cs`, `type/item/wire/kind/plang/writer.cs`): `@schema` says who reads a layer (`data`, `signature`); `type` is an object `{name, kind?}`; `value` is read by its type when first asked for; `property` is beside `value`; `properties` is skipped (neither signed nor sent).
- **Numbers** (27): a large number arrives as text; the number type reads it without losing digits (`JSON.parse` rounds).
- **The key** (17): Ed25519, or P-384 where the browser has none. Made at first need, kept (IndexedDB, the private key not extractable; v0.1's `js/plang/src/crypto/KeyStore.ts` on `main` says what browsers refuse). The identity is the public key.
- **Signing** (15): the signature covers the bytes as sent. The signature's exact layout (where the name stands) is the signature branch's: keep it inside the `signature` type, so a change there is one place.
- **Not built:** checking the server's signature (29).
