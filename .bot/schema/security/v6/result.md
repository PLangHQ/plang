# A sensitive field and the llm's `schema` (168), by reading at e20613209, nothing run

## For stage 6, being written now

1. **168 (3) is asked of the built types, not of the node beside `"format": "sensitive"`.** The field can be sensitive by
   `$ref`, or by one option of an `anyOf`, while the value word stands elsewhere: `default`/`const`/`enum`/`examples` on
   the dict or list that holds it, or in an `if`/`then`/`allOf` part that says nothing of its format.
2. **New error paths must not carry the answer.** `OpenAi.cs:286` (truncated) and `:376` (not json) put `RawResponse` in
   the error's `Detail`; the tool limit's exit holds `lastContent` (`:474`). A "doesn't fit" or "tool limit with a
   schema" error written like these shows the secret. The retry message holds the problems only.
3. **The validator's `%response%` is the raw text** (`:362`, `:388`). Hand it the typed value.
4. **A cache restore can skip the check without saying so.** `AsText` (`:874-881`) answers null for anything that isn't
   text, and `:883-885` then takes the stored `Value`. Once stage 7 makes the raw text a secret, that is every restore.
   A raw text that can't be read means: ask anew.

## Where to draw the line (question 1)

Refuse the words that hold a **value of the field**: `default`, `const`, `enum`, `examples`, on it or on anything that
holds it. Allow `pattern`: it is the rule a secret usually has (`^sk-`). Everything else (`description`, `title`,
`$comment`, `$id`, field names, an unused `$defs`) is the developer's writing, goes out as written, and plang can't know
a secret from a sentence there. Say so in the docs: the file is sent whole. Don't scan it.

## What is wrong or missing in the ruling (question 2)

1. **Don't get the shown form by masking the text.** A code fence, a key written twice, a field the schema doesn't have,
   a `\u` escape each leave the secret in. Write the conversation's turn and debug's from the typed value in `View.Out`.
   An answer that didn't fit is `****` whole.
2. **`****` comes back as a key.** A continuing query inherits the schema (`:121`) and reads `"key":"****"`; it answers
   the same, and it passes as a secret holding four stars. A sensitive field answered `****` doesn't fit.
3. **A test's saved answers** (`Saved.cs:65-86`) write the request and the response to `X.test.llm.json`, committed to
   git. Masking there breaks the replay. Accept and document: a test's secrets are made up.
4. **The errors** in part 1 above.
5. **The input isn't covered.** A secret the model took out of a message is in that user turn as plain text, in
   `!Messages`, the store and debug's LLM USER. The ruling guards the answer's copies only.
**Point 2 is not taken (178), and I agree:** `sensitive` stops a hidden one at use. Read after the ruling: `Pour`,
`Order`, a step's send (`View.cs:752-756`), a key (`llm/setting/IKey.cs:24,32`) and a hash of the mask all refuse it.
I found no reader of `Characters` that takes a program's hidden secret past those.

6. A model can put the secret in a tool call's argument or in another field. Nothing can catch that.

Right as thought: the store keeping it whole. Make `RawResponse` a secret once, where the answer is read, so the property,
the cache entry and debug all get it.
