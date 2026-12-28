# docs v1 — last-answer

## Changelog

- `%!data%` is the last data given to the goal you're in: first what came in, then each answer. An event's goal, a channel's, a recovery's, the permission handler's, a tool's and a validator's are each handed what they are about; none of them changes the caller's.
- A channel's goal reads the message as `%!data%`; `%message%` and `%where%` are gone.
- `%!data%` is never saved in a snapshot.
- A stream channel reads a value before it holds the stream, and a variable's value is signed by whoever writes it out.
- The build refuses `%!data%` first in a block, an assert of a written value, and a calculation nothing uses.

## Checked

- `./dev.sh build` ok; `plang --test --test.list=plan/last-answer`: 16 total, 16 pass.
- Read in the code, not run: the event table (before a type's create and before a channel's write are not re-read), an option being worked out only when read, a secret shown as `****`, the calculation rule, snapshots not holding `%!data%`.

## Not covered

- An event made not to be waited for by a setting alone, not by its step, reads its options live (coder's note); the pages speak only of the step saying so.
- `on.error`'s `Key`, `[Implied]` and `question.text`: untouched.


## `on.error`'s `Key`

CHANGELOG: a step can say which error `on error` means in its own words (`ignore if not found`); the builder writes plang's key. No build or test run for this pass: the claims are read from the code and the architect's decisions 31 and 32.
