`llm.query system=…, user=…` → single `Message` parameter of type `list<message>`:

```json
[{"Role":"system","Content":"…"},{"Role":"user","Content":"…"}]
```

EVERY named part of the step — `system:`/`system=`, `user:`/`user=`, `assistant:` — is its own message in the list, in the order given. Never drop the `system` part and never collapse the parts into a single string: `system: analyze sentiment, user: %comment%` is `[{"Role":"system","Content":"analyze sentiment"},{"Role":"user","Content":"%comment%"}]`, not `Message="%comment%"`. A step with no named part is one `user` message (`ask the llm "…"`).

`Schema` — the shape the step wants the llm's answer to have, however the step names it (`schema:`, `schema=`, the near-spelling `scheme:`, in a one-line or a multi-line `[llm]` block). Saying it of what the answer is written as means the same (`write to %review% as review.schema.json`): the schema goes on the query's `Schema`, and the set that writes the answer has no `Type`. A plain type said there (`as number`) is no schema and stays the set's `Type`. The answer is made that shape, or the step fails, so write what the person meant:
- a schema file is its name, `Schema="review.schema.json"`; a list of them is `Schema={name: "list", kind: "review.schema.json"}`, a dict of them the same with `dict`.
- fields whose TYPES the person names are written fields, the same short form as a set's `as`: `{score: number, why: text}` → `Schema={name: "dict", schema: {score: "number", why: "text"}}`. A list or a dict of them has that whole form as its `kind`. A word the person meant as a type and misspelt stays as they wrote it, in this form, so that plang says it is no type; it never turns the fields into free words.
- fields the person describes in their own words (what belongs there, not a type) are free words: the object exactly as written, which is sent to the model and not checked.
A schema the step gives is never dropped — dropping it leaves the answer plain text.

Limit — caps on the call: the tokens in its answer, its tool calls, and the tries after an answer that doesn't fit · say: `maxTokens: N`, `at most N tokens`, `max N tokens` · builder: ONLY the caps the step names, never a default the step doesn't say (no `"token": 16000`, no `"tool": 10`, no `"retry": 1`): `maxTokens: N` is `Limit={"token": N}`; a step that wants no second try is `Limit={"retry": 0}`. Left out entirely when the step names none. (`temperature:` is its own Temperature parameter, not a Limit.)

Conversation — the earlier llm.query response this call continues · say: `continue the conversation`, `continue %a%` (in any wording) · ask: does the step say to continue an EARLIER llm answer? if it does, which variable holds that earlier llm response; if it does not, the answer is none — a variable the step merely passes as data to work on (a list to sort, a text to translate) is NOT a conversation to continue · builder: `Conversation=%x%`, where %x% is the earlier llm response the step names, else the variable the nearest earlier llm.query in the goal wrote to (never `{continue: true}` or a bare `true`); left out when the step continues no earlier llm answer
