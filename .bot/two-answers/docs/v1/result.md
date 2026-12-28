# docs v1: two-answers

CHANGELOG:
- `append` adds to the end of a file (`Prefix`, `Postfix`); `save` replaces.
- `verify` reads hex, base64 and `sha256:<hex>`.
- `exists` on a url follows redirects.
- A response size limit stops the read at the limit, and holds for each line of a stream.
- A failing stream or progress goal is shown on the actor's own error channel.
- A fraction is refused where a whole number is needed; `maxlength` counts whole characters; a strict image is refused at each read; an llm answer is cached per token limit and top-p; a folder moves to another disk on Linux.

At 54bbe1310 the code matches decision 8. Added since: what a folder move leaves behind (9, 11), a broken-off answer is `IOError` (12), a secret as the hash is `SecretInside`.

Not built or run; read from the code.
