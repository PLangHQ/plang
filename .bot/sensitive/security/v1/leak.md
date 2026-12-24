# The unread-bytes leak, the keys, and decisions 8 and 10

Run on runtime2's code (d200c5ae4; `sensitive` has no code yet), in throwaway apps with made-up secrets. No production code changed.

## Where a stored secret comes out (High)

The only values I found a program can keep in plang's store are settings (`save %!x.setting%`). A `sensitive` value fits in `%!terminal.setting.environment%` and `%!http.request.setting.defaultheaders%`. Saved, then read in the next run and written before anything opened it:

| Sink | Shows | |
|---|---|---|
| `file.save` `.json`, `.plang` (the dict itself, or inside another) | **the characters** | run |
| http body, `application/json` and `application/plang` (another app; signed) | **the characters** | run |
| `snapshot` saved to a file | **the characters**, where a snapshot writes a secret as null | run |
| `--debug` | **the characters** | run |
| a `file.save` after the value was read by a key | **the characters** still | run |
| `write out` (console; also with `--channel.setting.format=json`/`plang`) | `****` | run |
| a text built from it (`"headers %env%"`) | `****` | run |
| the request's own default header | `****` | run |
| a callback (it travels as a snapshot) | not probed | read |

**Severity High:** the secret leaves the app, or lands in a file or a dump, by an ordinary step, though the program never opened it. It needs a program that saved a secret in one of those settings.

## The keys

| | Comes out | Severity | |
|---|---|---|---|
| llm key | **`%!llm.setting.key%` prints it**, saved or not. The settings written whole don't show it | Medium (the program names it). Ruled: decision 11 | run |
| decider's key | the same shape (`llm/decider.setting.cs:23`) | Medium | read |
| identity private key | **no route found** | — | run |

Private key, tried: `%MyIdentity%`, `.secret`, `!secret`, as `dict` and `text`, `%!identity%`, `%!identity.identity%`, `%!app.module.identity.setting%`, `identity.get`/`list`/`create`, file.save, snapshot, `--debug`. `identity.export` refuses (read).

**Order for decision 11:** once the keys are `sensitive` values, the settings rows that keep them hold secrets this leak can reach. Stage 0 has to be in first.

## Decision 8 (paste only for the view the bytes were written for)

I found no way past it by reading, with two things to hold in the code:

- **Compare views by identity.** `View.Snapshot` derives from the store view's class (`View.cs`, `snapshot : store`). A test by type (`is store`) would paste stored bytes into a snapshot, the sink above.
- **The slice's `_view` must be who wrote the bytes.** It is what the reader was asked with. Stored rows are read as `Store`, a message as `Out`, which is right today. Pin both: a stored secret into each sink above, and a signed message relayed byte for byte.

## Decision 10: three doors it doesn't close

1. **High — a hash made before the fix still verifies, for a typed text.** Every old hash of a secret is the digest of `"****"` with its quotes. A text of those six characters pours to the same bytes: `verify` says **true** (run). The plan says such hashes stop verifying; they don't, for an ordinary text input (a form field not typed `sensitive`), and the value to type is the same for every account.
   **Fix:** `verify` stops when the hash it is given is the digest of the mask (sha256 and keccak256, with and without the quotes): "this hash was made from a hidden secret, set the password again".
2. **High — a secret inside a built text.** `"salt-%c%"` is the text `salt-****`, whatever the secret. Hash one password's, verify another's: **true** (run). `hash "%salt%%password%"` is a common way to hash a password, and 1a doesn't touch it (the text rule is stage 2).
   **Fix:** before anything else ships, building a text from a secret stops, or makes a secret (decision 7). Either way not `****` in a text.
3. **Medium — a sender that hides sends a plain text.** A json body from plang holds `"****"` as text (run, earlier probe), and a secret kept as a property is written `"****"` with no type (run). The receiver has no `sensitive` value, so decision 10 doesn't see it: two such passwords hash and compare the same.
   **Fix:** fix 1 covers `verify` against a stored digest of the mask. For a login built on a hash of such a text, the sender has to stop the step (stage 2); decision 10 alone should not be described as closing this.

Also by reading: a saved user row whose password came from a `sensitive` field of a message keeps the characters `****`, so it is recognized and stops. That door is closed.
