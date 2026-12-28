# docs v1: two-answers

CHANGELOG:
- `append` adds to the end of a file (`Prefix`, `Postfix`); `save` replaces.
- `verify` reads hex, base64 and `sha256:<hex>`.
- `exists` on a url follows redirects.
- A response size limit stops the read at the limit, and holds for each line of a stream.
- A failing stream or progress goal is shown on the actor's own error channel.
- A fraction is refused where a whole number is needed; `maxlength` counts whole characters; a strict image is refused at each read; an llm answer is cached per token limit and top-p; a folder moves to another disk on Linux.

Open: `bans.md` and `docs/modules/http.md` say a plain request has no lowest speed (decision 8). At 324167ba5 `ReadLimitedBytes` still has the 1 KB/s rule, so this holds once the coder takes it out.

Not built or run; read from the code.
