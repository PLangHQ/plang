# docs v1 — cleanup-errors

## CHANGELOG

- `encrypt` and `decrypt` fail (`EncryptNotSupported`, `DecryptNotSupported`) where they answered their input unchanged.
- `channel.set` fails when a step names `encryption` or `signing`.
- A step cached with no key is kept by who runs it, where it stands and what it runs with. An empty named key fails.
- An `on error` filter that can't be read or is empty takes no error.
- `if` and `assert` answer the read's own error for a value that can't be read. `%!error%`, `%!event%` and `%!test%` with none current are null to them, and `set` refuses them.
- `llm.query` with `OnStream` fails (`StreamNotSupported`).
- A saved setting of a type plang no longer has doesn't stop the start.

## Checked

Against the code, the coder's summary and the tests' diff. Nothing was built or run: the docs pass touches no code and no teaching markdown, so no pin moves.

## Also fixed on `docs/modules/error.md`

The parameter table and the `goal first` order did not match `module/on/error.cs`.
