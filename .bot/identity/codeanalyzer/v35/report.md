# codeanalyzer v35 — stage 6, 09a48f9a0 (merged e664025af): a signature holds its signer

Verdict: **PASS**, two notes. Sweep: Modules baseline red only; `plang --test` 324/323/0/1. Finding 4 (test node `"list"` literal) parked by the architect (bbdba55fd), not mine to re-raise.

## Probe (announced throwaway test in VerifyActionTests.cs, reverted; `git status` clean)
Signed a value as the app's own identity (it holds a private key), then wrote in out/store/debug through `application/plang`: (a) a dict holding the signed Data and the signer Identity (the shape a snapshot of a goal/variables holds), (b) the signer Identity itself, (c) the Identity read through `signed!signature.identity`. **No view contains the secret** (9 of 9 `leaks=False`). Paths through the step door: `signed!signature.identity.secret` → null, `.type` → null, `.publickey`/`.name`/`.created` answer. Secret has no `[LlmBuilder]`, so it is unreachable from a step; reachable members are Name, PublicKey, Created (nothing that shouldn't be). The coder's pins cover the signature's own three views; the probe covers what holds one. (An error carrying a signed Data goes through the same value write: `Error.Data` is a list held by the Store/Out walk; not probed separately.)

## Checks
- **Wire read:** `schema/signature.cs:55` `Identity.Create(text)` makes a fresh `Identity` holding the key only: no lookup of the local identity, so a wire field can't come back with a local Secret (pin: `ASignedValue_ReadBack…`, `Secret` null, not the same reference).
- **Signed bytes / verify:** write is `Identity.Key(...)` (public key text); verify reads `signature.Identity.PublicKey` at the NSec boundary (`Ed25519.cs:212`); the string equals the former one. Old rows verify; a standard-alphabet key is normalised to url-safe by the identity (83), so its string differs: expected.
- **The three readers** (snapshot resume, setting IsOwn, identity setting IsOwn) all ask `Contains(signature.Identity)`: by key, one answer; the three local `Create(...)` lines are gone.
- **Golden:** three lines (Identity's type + `[LlmBuilder]`, the ctor's parameter, `.identity : identity`): matches 66/83/34, nothing else.
- Deletion: the `[LlmBuilder]` tag is pinned by the `TheSignersIdentity_…` read test.

## Notes
1. `schema/signature.cs:32` builds `new Identity(identityType)` as a default, then overwrites it if the wire names an identity: the default is the empty-key answer when the field is absent; fine, but `Create("")` would be one construction.
2. The just-signed signature holds the signer whole (with its Secret) in memory, by decision 34: only the views keep it off; any new view or a C# reader of `signature.Identity.Secret` is the way it leaks. No such reader exists now.
