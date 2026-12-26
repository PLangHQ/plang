# Stages 6, 7 and the event on a type, at 316063c7a — PASS, one medium

Run in the built binary against a local fake model server, made-up values only. Probes were generated in the session's
scratch folder.

## Medium: `%!data%` holds the model's reply, secrets and all

`Live.Ask` sends the request as a composed `http.request` in the asker's context, and a successful action sets `%!data%`
(`goal/step/action/this.cs:222`). When the query then fails, or before its own answer is set, `%!data%` is the provider's
whole reply, the secret in clear.

Seen in:
- **an `on error` recovery** of a refused answer (no json, a bare string, a list, a wrong type, a missing field, a cut
  off answer: every failing case);
- **an event after `llm.query`**, also when the answer is good: `write out %!data%` shows the raw reply, not the masked
  answer. This is the likely way to meet it, a program logging its answers;
- **a handler of an event on `dict`'s `create`** during the answer.

```
- llm.query(Message=[…], Schema="s.schema.json"); variable.set(Name=%x%, Value=%!data%); on.error(Recovery=[output.write(Data="%!data%")])
→ {"id":"x",…"content":"the password is ZQMARKprose"…}
```

It doesn't flow into the variable after the query (ignore, or a recovery, then `write to %x%`: empty), into a snapshot,
into `OnValidateResponse`, or into the unhandled error's text.

**Fix:** a composed action leaves `%!data%` as it was. Its own class says "nothing is left once it has run". The line is
in `action.Start`; other composed callers should be checked for one that reads it. Not run as a change.

The composed action setting `%!data%` is older than this branch. What is new is the promise it breaks (50bfde3ac: the
answer to a schema with a secret is a secret).

## Held: the secret everywhere else

About 45 cases: a secret as a field, a row, the whole answer, under `additionalProperties`, `anyOf`, `oneOf`, `if`/`then`/
`else`, `allOf`, `$ref`, nested, nullable, recursive; an answer in a fence with words around it, a key twice, `\u` letters,
a second key in capitals, prose, broken json, the wrong shape. Looked at: the value, `!RawResponse`, `!Messages`, the
properties, a kept answer from the cache, a query that continues it, `--debug` with every llm flag, the error and its
detail, a snapshot. Outside `%!data%`, the value never showed. The store keeps it whole, as said.

## The schema file (your 2)

Refused: `examples`, `const`, `enum` at the field, under `then`, `not`, `anyOf`, at the top (also in capitals), in an unused
`$defs` entry, and in a plain `$defs` text a secret field takes by `allOf`.

**Low, the 18th:** a value written as a `pattern` (`"^hunter2$"`) is sent, and a refusal prints it: "pw must match
^hunter2$". `enum` and `const` already say "isn't what the file allows"; a secret's `pattern` could say the same.
`description`, `title` and `$comment` are prose, sent as written; nothing to tell apart there.

## The model as the attacker (your 3)

No. An image field given a file name, an absolute path, a URL or `%!llm.setting.key%` is refused as not base64: nothing
read, nothing asked. `%var%` text stays text. `pattern` runs non-backtracking. Not run: a path or goal field written in the
step itself, which the developer asks for.

## The event on a type (your 4)

The handler sees nothing the step couldn't, apart from `%!data%` above. Two things for you, neither a security finding:
- An event on `sensitive` or `text` `create` did not run for the fields of the schema's answer, only `dict`'s ran for the
  answer. So it is not a gate for what is inside a value.
- A handler of an event on `item`'s `create` that writes `%!data%` ends `ValueTooDeep`. Not looked into.

## Note

With `additionalProperties: false`, a key the model made up is named in the error and on the debug retry line. A secret
would have to arrive as a key. No change asked.
