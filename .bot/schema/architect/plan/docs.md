# What the docs must say (for plang-docs)

What the branch is, and every step a developer can write with it, is in `start.md`, "What the developer sees". Each line there is run by a plang test, listed in `test/plan/schema/start.goal`. Take an example from a test, never from memory. The numbers below are decisions in `../summary.md`.

Say "empty", never "null". Say "a field", "a step", "a schema's file".

## New

1. **A schema:** a page of its own in `Documentation/v0.2/`. A file (`as createUser.schema.json`), the short form (`as {name: text}`), `as list of`, `as dict of`, `validate … as …`, `is createUser`, `%form!type%`, `%!error.validation.list%`, `default` for a field not sent, a later write, kept and sent. The json schema words that are taken, and the ones that are refused at build (18 to 20, 31).
2. **Defined and missing is empty; not defined and missing is an error,** in every kind of step, at build when it can be known there (2, 35).
3. **An llm step with a schema:** the answer is made its type, an answer that doesn't fit is asked for once more (`Limit.retry`, 1), and what is wrong is told to the model. The builder is told the names of the app's schemas (194, 226): letters, digits, `-`, `_` and `.`.
4. **The errors,** with their keys: a value that isn't of its schema, a field it doesn't have, a file that is missing or broken (at build), and a value nested too deep for its schema to be checked (221, 225). A json file nested deeper than 64 is an error of reading it, not of the schema (227).
5. **`%form.rows%` and names:** on a list only a number is a row, in dots and in brackets. Any other name is the list's own (`count`), then the first row's field; the build stops only where it knows that there is none (234).

## What a developer has to be told, since nothing stops it

6. **Any scheme is a `uri`,** `javascript:` and `file:` too. For a web address only, the file says `"pattern": "^https?://"`. It matters when the address ends up in a link on a page (58).
7. **An `anyOf` or `oneOf` whose options say nothing that tells them apart** (no `required`, no `const`): the first that fits is taken (9). A later write can make an earlier option fit, and a value that was kept may then be of another option than before (139, 154). Give each option a `const` or a `required`.
8. **An object that is kept by itself,** taken out of a form, knows what the file says at its place, and nothing of the form it came from. When it's written into one again, that one asks (150, d).
9. **A schema's file is sent to the model whole,** with its descriptions and comments. A secret in a sentence there goes with it (169).
10. **A secret:** the answer's text shows `****` for a sensitive field. It is whole in three places, on purpose: an event after `http.request` sees the raw reply (198); a secret that the model puts in a tool's argument is that goal's parameter like any other (178, 5); and one that a developer writes into a message is plain (169).
11. **A test's saved answers** (`X.test.llm.json`) hold the request and the reply as they came, in a file that is committed. A test of a schema with a secret uses made-up input (169, 198).

## `%!data%` and errors

12. **`%!data%` is the last data returned to the goal you're in,** and an event doesn't influence it (203, Ingi's). `goals-steps.md:58` and `execution-flow.md:31` get that sentence.
13. **A goal that only logs an error ends with `throw %!error%`.** One that doesn't throw is taken to have fixed it, and its answer is the step's (205, Ingi's).
14. **`%!error.detail%` is a dict,** where it was `%!error.details%`, a list of them (115).

## Untrue since this branch, or already before it

15. `build-checks.md:71` names `Details["steps"]`; it is `detail`.
16. `data-internals.md:362`: a reference to nothing isn't read as null any more; it is an error. The coder mends the same sentence in `module/condition/code/Default.cs` and `data/this.code.md`, so take the words from there.
17. `sensitive.md`: a hash made of a secret before `sensitive` was made of `****`, so it stops verifying and is made again (promised by that branch, and left out).
18. `claude-md-proposals.md` in this branch's folder: the entries to judge, as always.
