# Encryption, stage 1 read in the code (security v8)

Code at d39f7147b on `encryption`; read, and one probe run (a test file I wrote, run, and removed; nothing of it is committed, no production file touched). Pattern first: **saved data maps by a view and its tags**, **one door**, **a value that arrives is named by its receiver**.

Verdict: **pass**, no critical or high open. Two mediums (S1, S2) and the row's contents (S3) are cheap now and impossible once an app has a saved row, so they belong in before stage 1 reaches anybody.

## What I read

`module/crypto/type/encryption/key/{this.cs,pair/this.cs,serializer/Reader.cs}`, `module/key/{code/Default.cs,code/IEncryption.cs,setting/this.cs,get.cs,create.cs,…}`, `module/setting/named/{this.cs,code/this.cs}`, `module/crypto/code/{ILock,None}.cs`, `module/crypto/setting/this.cs`, the registry's `Choose` and `Find` (`module/code/this.cs`), `identity`'s reader, the tests `KeyTests`, `KeyFromOutsideTests`, `LockTests`, and the libsodium that ships (`nm -D`: `crypto_kem_xwing_seed_keypair` is there).

## Where a secret can be seen (the first ask)

From the machine's bytes to the row: `RandomNumberGenerator.GetBytes(32)` and libsodium's `crypto_kem_xwing_keypair` write into managed arrays, the lock closes each, `Written` makes a base64 text, a `Sensitive`, the row.

| Where | Answer |
|---|---|
| the row | the two secrets are `[Store, Sensitive]`; the row is signed by the identity. With lock `none` the closed bytes are the secret, so the sqlite file holds them (the same as the identity's secret beside it; that is what `none` says) |
| out, send, a snapshot, a dump | not shown: `Secret` and `PrivateKey` have no `[Out]`, the snapshot leaves `[Sensitive]` out, a dump gives `****`; the tests pin each view. `Id` and `Name` are `[Store]` only: not sent |
| `get` | answers `key.Public`: algorithm and public half, plus the id inside (not `[Out]`, so not sent; it does reach a `Store` write) |
| an error | no message holds a secret or a closed byte. A name is echoed unescaped (S4) |
| the row written by a step | refused (`Own`), the tests pin `variable.set` of both lists |
| a sub app | has its own system actor and its own row, so it holds none of its maker's. Not a finding |
| memory | S5 below |

## Findings

**S1 (medium): the asker chooses the lock the default key is closed by.** `Make(asker, …)` reads `context.Setting.Get<crypto.setting>()` on the asker's context, and `crypto.setting` is not `Own`, so a goal, an event handler or the user's layer can say `set %!crypto.setting.lock% = …` and the row, which is the System's and serves every actor, is closed by that lock for good (a key's lock can't change). Probe: the system's setting said `none`, the user's said `mine`, `key.get()` as the user made the default; its row holds `mine` and not `none`. The other way is the weak one: a goal that sets `none` while the app says a real lock makes the default, the one every `encrypt` with no key will use, readable from the sqlite file. The first ask can come from anything that encrypts with no key named, not only a step the developer thinks of as "making a key".
Fix: the *first-ask default* reads the lock from the System actor's context, as the store is read (`Default` already takes `asker.App.actor.list.System.Context`). An explicit `create encryption key 'x'` may take the step's own, because the step says it. And a lock that needs a person (a password) can't close a key made by a first ask nobody is watching: it stops with its own error ("make the key once with `create encryption key`"), never waits (S7).

**S2 (medium, before the first row): the public half is not tied to the secret it opens, and nothing says which form a row is.** `Bound` holds the lock name, the id and the part, but not the algorithm or the public half; and the row has no version, though the bound text starts `plang encryption.key 1`, so a form 2 can't be told from a form 1 when its rows are read. Whoever can write the store (and the identity that signs the row is in the same store) changes `PublicKey` to their own: `get my encryption key` then hands out their half, a friend closes to them, and the lock never notices, because the lock holds the secrets and not the half. A real lock is there for the store-read case, so this is the write case; but it is the one thing in the row a friend takes on trust.
Fix, three small things, all before the row exists: (a) a `Version` member in the row (plain number, kept), and the bound text says it; (b) both `Bound` texts also hold the algorithm and `SHA-256(PublicKey)`, so a half or algorithm swapped under a real lock fails at the open; (c) at the first open of a key in a run, derive the half from the secret with `crypto_kem_xwing_seed_keypair` and compare (constant time) with `PublicKey`; this catches a swap under `none` too, and a lock that ignored `bound` (None does, a badly written one could; nothing in `ILock` makes a lock use it). The check at `get` costs an open, which a password lock turns into a prompt: so `get` hands the half it has, and the check is made when a secret is used, and also once when the key is made.

**S3 (what the row must hold before the first one is saved).** Decided from S2: `Version`; the lock's name (there); algorithm (there, `xwing-11`); id (there); created (there). Not needed: a key's own part kind (a 32-byte key for the value's own algorithm, said in each value's layer by rule), the lock's parameters (the lock puts what it needs, a salt or a cost, inside the bytes it returns, and binds them; say so in `ILock`'s summary). Do not add a second public field to `[Out]`.

**S4 (low): a text given as `Key` is the name of an own key, and what that allows when the text came from outside (stage 2).**
1. It finds an *archived* key too (`Get(name)` searches both lists); an archived key closes nothing new, so closing must ask `IsInUse`; an archived one opens only.
2. Which key closes is then chosen by whoever the text came from; the other direction fails safe (a friend's half given as text is a name no key has: `NotFound`). The mix-up that matters: a program means "for my friend" and the text is an own key's name, so the value is closed for the app itself and nothing says so. The path (own part, or the friend's pair) must come from what the step says (`for me`, `for <friend>`), never from whether the `Key` found is in the row; and a friend's key is a record or a value of type `encryption.key`, never a bare text.
3. A name taken from outside is refused as a key name (it is an allow-list matter, the same as a table name in a variable stops at the run): stage 2's `encrypt`/`decrypt`/`key.*` take a name only from a literal in the step, or from the app's own variable. At least, the answer for a name the app has and a name it hasn't must not tell them apart for an asker that is from outside (`NotFound` for both when not allowed).
4. `Missing(name)` and `Duplicate(name)` write the name into the error unescaped (N4).
5. A record from outside is accepted whatever it holds: `KeyFromOutsideTests` reads `"publicKey": "AAAA"` and `"algorithm": "xwing-11"` as a key. Nothing checks that the algorithm is one plang knows, that the text is URL-safe base64, that it is 1,216 bytes, or caps the text's length. A key is a type: refuse at its birth from a record (known algorithm, charset, exact length) so no later step ever holds a bad half. `Equals` and `GetHashCode` hash the whole text.
6. Equal keys are equal by half, so a "friend's" record that holds the app's own half equals the app's own key. Harmless if (2) holds, a trap if a later change decides "own" by equality.

**S5 (low): secrets in memory.** The 32 random bytes, the pair's 32-byte secret and the 1,216-byte half are plain arrays that are never zeroed (`CryptographicOperations.ZeroMemory` after `Close`), and `Pair` keeps them as properties; with a real lock the plain secret lives only in `Make`, so zero it there. With lock `none` the secret is an immutable base64 text, copied by every `Copy()` of the setting and held for the app's life (that is what `none` says, and the same as the identity). For stage 2: each open lives for one use and is zeroed, never kept in a field of the key.

**S6 (low): the draft is pinned by a name only.** The row says `xwing-11`; libsodium 1.0.22's functions are draft-11's (I ran the first test vector), but a later libsodium keeps the function names and may follow another draft, and a key made with it would still say `xwing-11`. Add a start-up check, once per process, before the first pair use: `seed_keypair` of the vector's seed gives the vector's half, and `enc_deterministic` the vector's secret; if not, `xwing-11` is refused with its own error. And a `DllNotFoundException`/`EntryPointNotFoundException` from `new Pair()` is a plain exception thrown inside the change gate: make it an `Error` (`EncryptionUnavailable`) so the first ask answers rather than breaks.

**S7 (low, for a real lock later): what a lock binds, and whether the contract is right.**
- The bound bytes are right: each field after its length, so no two sets are the same bytes; lock, id, part. With S2's additions they are enough.
- `Close`/`Open` take bytes, answer data, and take the context: a password lock fits. What is missing: an error that says "needs a person" or "not now" apart from "wrong", and an `Open` that is not inside the change gate. The first ask makes its key inside the gate (`_make`), and its comment says nothing in it waits on a person; a password lock's `Close` would hold every key change and every other first ask behind a prompt. S1's rule (the first ask uses only a lock that needs no one) answers it for stage 1.
- `Choose` stops a lock from becoming a default, so a lock is only ever asked by name; no `Get<ILock>()` answer can quietly be `none`. Good. A sub app finds a lock its maker loaded, by name, and may not register a name its maker holds (`Register` line 239), so `none` can't be shadowed. Not a finding.

## What I accept

Rule 18 out: Ingi settled on 2026-12-22 (`identity` 199) that the question names the app by its folder, never by its key, the path quoted. That takes away my N2's name half, and I withdraw it. Two small things for that question when it is written: the quoted path must escape the quote and control characters (a newline in a folder name reads as a second line of the sentence), and a path that could forge the question (one holding the question's own words) is refused before it is asked, as the architect says.

## Conditions

- **K-C1** (S1) the first-ask default reads the lock from the System actor; a lock that needs a person never serves a first ask.
- **K-C2** (S2, S3) `Version` in the row; algorithm and the half's hash in both bound texts; the half derived and compared at the first open in a run, and when a key is made.
- **K-C3** (S4) archived keys open, never close; the path comes from the step; a name from outside is refused; a key from a record is checked at its birth.
- **K-C4** (S5, S6) zero the plain bytes; the start-up vector check; a missing libsodium is an `Error`.
- K-C1 and K-C2 before any app saves a key row. K-C3 before stage 2 takes a key from anywhere. K-C4 any time before stage 2 closes anything.

## Not done

- Not run: a real lock (none exists), the pool under many first asks (`FirstAsksAtOnce_MakeOneDefault` covers eight at once), a store written below plang with a re-signed row (S2 is read from the code, not run).
- Stage 2 and later diffs not read.

## Afterword (the architect's message, 2026-12-30)

Not taken, each read against the reason given; none is medium, so no reply was sent.

- **S1 stays the asker's.** A step of the app's own that says `none` is the user's prerogative, and a silent `none` after `set … = 'mylock'` is the worse surprise. I withdraw medium and rate it low. One cheap thing left: when the asker's lock differs from the System's at a first ask, stop with an error rather than choose either quietly.
- **No version in the row.** A row with no `Version` is read as form 1, and a later form writes the field, so nothing is lost by waiting. The algorithm and the half's hash in the bound texts (taken) already tell a changed kind.
- **No re-derive of the half.** The hash in both bound texts catches a swap under a real lock; under `none` whoever writes the store also holds the identity, so it is the store's own trust.
- **No refusal of a name from outside.** With "archived opens only" and "a text is an own key, a friend's is a key", a name from outside closes for the app itself and fails safe. The existence difference (found or not) is low.
- **No check at each start.** A C# test of the draft's vectors against the libsodium that ships covers it, since the library next to the binary is the one loaded.
