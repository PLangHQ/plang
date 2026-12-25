# sensitive docs, v1: result

## CHANGELOG

- A `sensitive` value shows as `****` and is sent or saved with its characters when the step names it; inside something bigger the step stops and names the field.
- `archive.pack`, a window's page and the link between an app and its app stop at every secret. A redirect takes a secret to no other origin.
- The llm key, the decider key and an identity's private key are `sensitive` values.
- `set %x% = %got% as <type>` stops when the value can't be read.
- Plain bytes saved to a file are the bytes, whatever the file is called.

## Run

- `./dev.sh test` (all suites) on 6981424f2: one failure, `ATeachingFileThatCantBeRead` (root only).
- `plang --test --test.list=plan/sensitive`: 4 pass.
- After the guide edit: `TypePageTests`, `PickListTests`, `ConfirmTemplateTests`, `LineTwinTests`, `PickOptionTests` pass, no pin moved.

## Not run

No example in the new or changed pages was built as a program (no decider key). What they claim rests on the C# tests and the code. The environment and `.plang` file limits rest on security's runs and decision 97.

## Not as described

- `os/system/type/sensitive/type.description.md` says "shows as **** everywhere but plang's own store". A named send or save carries the characters. It is a decider input, so it is left for the builder to decide.
- Judging (`View.Judge`, `Option`, `Text`) is internal: a module loaded from a dll sends a named secret only through a format's `Encode` with `View.Send`.
