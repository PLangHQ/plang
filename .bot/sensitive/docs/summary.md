# docs on `sensitive`

**Version:** v1. **Verdict: PASS.** Not merged: the merge waits for Ingi's go.

**What this is:** a secret is used as what it is, or the step stops; only a showing gives `****`.

**What was done:** `doc/secrets.md` (program writer), `Documentation/v0.2/sensitive.md` (module writer), the type's guide with its page and golden, stale claims in `doc/keys.md`, `verify.md`, `what-plang-does-not-guarantee.md`, and pointers from the module pages. Details and what was not run: `v1/result.md`.

**CLAUDE.md:** both of the architect's proposals are applied (a sender asks `View.Send`; a real key never reaches a test or a log). The pages were re-read against `80fba9e53` and hold.

**Open:** the type's description (a decider input) still says `****` everywhere but the store.

**Code example**

    post https://x.com, body={"p": %password%}   → sent
    post https://x.com, body=%form%              → stops, names form.password
