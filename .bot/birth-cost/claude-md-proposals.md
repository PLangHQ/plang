## architect — v1 — 2026-12-30
**Target:** /CLAUDE.md
**Why:** Ingi, 2026-12-30: "accept any name from external, it should only be the public key, if we ever start to accept name, somebody can start to call him self "Ingi" ... now we have 2 Ingi with different public keys. Get me? So it's important to remember." An identity's name is sent and read back today, which nobody had stopped at.
**Proposed change:** under "Runtime2 Conventions", after the point on the plang format:

```markdown
- **No name is accepted from outside.** Who somebody is, is their public key and nothing else: a name somebody gives themselves (an identity's, a key's) is never sent, and never taken from what arrives, since anyone can call themselves "Ingi" and a person would believe it. A name is given here, by this app's own people, to a public key they know. Where a person is asked to trust somebody, they are shown the public key. A value that crosses is likewise named by its receiver, never by the wire (`plang`'s Decode).
```
