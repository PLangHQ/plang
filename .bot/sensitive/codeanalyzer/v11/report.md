# sensitive 80, 81, 83 at e7ec52ca4: PASS

## Run by me
- Sweep: 1 red of 2963 in Modules (the teaching file); the other suites green. No recorded llm answer or `.pr` changed.
- 60 sends for each of the 16 shapes: 0 had the secret out. `!Url` and `!RequestHeaders` keep `****`.
- `terminal.start` and `terminal.open` with `Parameter=%password%`: sent. A list variable holding it, or a method
  answering one: stops, "… holds a secret, name it by itself".
- A typed message list with a held content: the llm gets the text.
- `Expires`, `Allow`, `Last-Modified`, `Content-MD5`, `Content-Location`, `X-Key`, GET and POST, secret and not: on the
  first request when there is a content, a secret one left out on the other origin, a plain one sent on. No throw.
- `ftp`, `mailto`, `file` against a real socket: the 302 is the answer.
- A signer that fails on the second hop of a save (303, 307), and on the first: `SigningError: the signer broke`; the
  error written whole, in `Out` and `Debug`, holds neither the password nor the address.
- A query's clauses, `Execution="written"`, literal and from a variable: applied as written (`where` then `group`
  gives one group, the reverse keeps an empty one).
- Bench (birth, request, ptest) in band.

## Your question
**A method in `Parameter` ran twice before the branch too.** With `[[], ["hi"]]` and `%lists.random%`, "hi" comes out
in about a quarter of runs where one read would give half: 94 and 96 of 400 here, 109 of 400 at d200c5ae4. Only the
judged read is sent. Not this branch's doing, and not blocking; `Environment` asks the same two times, by reading.
