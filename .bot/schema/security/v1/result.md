# A `sensitive` value is used as `****` (runtime2 d200c5ae4)

**The architect's reading is right, and it goes further than hashing.** FAIL: two High findings, both older than the `schema` branch.

Branch `schema` differs from runtime2 d200c5ae4 only in notes and a build record, so these are runtime2's answers. All values are made up. "Run" means formal steps built and run with plang, HTTP against a logger on 127.0.0.1.

## Your questions

### 1–3. Hash and verify (run)

| Case | Result |
|---|---|
| `ask … secretly` twice, two different answers, `crypto.hash` | the same digest |
| Is it the digest of `"****"`? | Of `****` with its quotes (its json text): `5Q96wkKd2ylpaEyqAw++SoX0KpbdB0Hf+GXG4+RHR3c=` (keccak256). The text `****` without quotes gives another |
| `verify` the second answer against the first's hash | **true** |
| `set %c% = "one" as sensitive`, `"two"`, verify one against the other | **true**; sha256 is constant too |
| A dict holding a sensitive, two different secrets | the same digest |

### 4. The other uses

| Use | What it used | Run/read |
|---|---|---|
| `==` two sensitive values, same characters | **false** (`!=` true); one with itself is true | run |
| `ask` twice with the same answer, `!=` | **true**: a "confirm your password" never matches | run |
| `==` with a text | stops: `'sensitive' and 'text' values cannot be compared` | run |
| `is empty` | right (`""` true, `"one"` false) | run |
| `contains`, `startswith` | **false**, quietly | run |
| `list.contains` | true for the same instance, **false** for an equal one | run |
| `list.join` | **`****,****`** | run |
| a text `"key=%c%"` | **`key=****`** is the text's content | run |
| `set … as text` | stops: "it has no textual form" | run |
| http header | **`****`**, and `Bearer ****` | run |
| http body (the value, a dict holding it, a text built from it) | **`****`** | run |
| http query | **`?q=****`** | run |
| `file.save`, then read back | the file holds **`****`**; the secret is gone | run |
| sign | the signature covers **`****`**: two secrets give the same signed hash (`+xo8nYtah+w…`) | run |
| encrypt | stops: plang can't encrypt | read |
| plang's own store | keeps the characters (`View.Store`) | read |
| `%!llm%`'s key (`module/llm/setting/IKey.cs:37`) | the characters. It is the only caller of `Characters` on a sensitive value | read (grep) |

`output.write`, debug and errors showing `****` is right.

## Findings (by pattern)

The one question behind all of them: **showing and using are asked of one view.** `View.Out` answers both "what may another see" and "what are this value's bytes", and a sensitive value has no member of its own for the second.

1. **High — the value answers: `hash`/`verify` accept any secret.** `item.Pour` (`type/item/this.cs:802`) writes in `View.Out`; `sensitive` has no `Pour`. An untrusted input passes a password check. Critical once a form's field can be sensitive.
2. **High — the value answers: a signature doesn't bind a sensitive value.** `data.Digest` in `View.Out`. A signed value holding one can have it replaced and still verify; over the wire it arrives as `****` anyway.
3. **Medium — one question, one answer: equality, `contains` and `startswith` answer wrong, quietly.** A check built on `!=` or "does not contain" lets through what it should stop.
4. **Medium — the value answers: http, file, join and text send the mask as if it were the value.** A request authenticates with `****`; a saved secret is destroyed.

## What I'd want the fix to be

**Rule: a use gets the characters, or stops with an error. Only a showing gets `****`.**

1. **Now.** `sensitive` overrides `Pour` with its characters, so its digest matches the same text's. A container holding one must pour them too, or refuse; refuse if that needs a new view (the serializer is locked core, so a new view is Ingi's call).
2. **Now.** Equality by characters, **ordinal** (text compares ignoring case, which a password must not) and in constant time, against a sensitive or a text. `contains`/`startswith`: the same, or an error.
3. **Sign:** refuse a value holding a sensitive for anything that crosses. Signing the characters while the wire shows the mask would never verify.
4. **Sends** (http header, body, query; `file.save`; join; a template): my wish is the characters in a request, and a text built from a secret staying sensitive, so it is used whole and shown masked. That is a design call for Ingi. Until it is made, an error, never the mask.

**Stored hashes.** A hash already made from a sensitive value is the constant above (or its sha256). After the fix it stops verifying, so those passwords have to be set again. A program can find them by comparing with that constant.

## Not run

- Signed and stored: by reading, sign digests in `Out` and a store read checks in `Store`, so a stored signed value holding a sensitive may refuse to read back. Check it with the fix.
- The `secretly` answer through plang's store and back.
- Sinks I didn't try: a tool's arguments, a callback or snapshot, a template file, the llm message body. Each writes through a view, so test them with the fix.
- No C# tests, no `plang --test`, no semgrep (not installed).
