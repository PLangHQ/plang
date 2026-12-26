Step text: `system: analyze sentiment, user: %comment%, schema: {sentiment: text, score: number}, write to %result%`
Properties: `{"Message": [{"Role": "system", "Content": "analyze sentiment"}, {"Role": "user", "Content": "%comment%"}], "Schema": {"name": "dict", "schema": {"sentiment": "text", "score": "number"}}}` — the fields name types, so they are written fields.

Step text: `system: judge it, user: %comment%, schema: {score: "1 to 10", why: "one sentence"}, write to %result%`
Properties: `{"Message": [{"Role": "system", "Content": "judge it"}, {"Role": "user", "Content": "%comment%"}], "Schema": {"score": "1 to 10", "why": "one sentence"}}` — the fields are described in words, so they are free words, as written.

Step text: `ask llm, user: %text%, write to %reviews% as list of review.schema.json`
Properties: `{"Message": [{"Role": "user", "Content": "%text%"}], "Schema": {"name": "list", "kind": "review.schema.json"}}` — said of what is written, it is still the llm's schema; the set that writes `%reviews%` has no `Type`.

Step text: `ask the llm "summarise %text%", write to %summary%`
Properties: `{"Message": [{"Role": "user", "Content": "summarise %text%"}]}` — a step with no system part is one user message.
