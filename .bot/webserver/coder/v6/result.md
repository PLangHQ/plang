# Stage 2, run 2: what was built, and what I settled

Every point of the brief's Coder part is built. No member was added to the locked core: the surface golden moves by the webserver's own types and `response.cookie` (90).

## What the tests found

- **`if %!user.ip% is "127.0.0.1"` failed the page** ("values cannot be compared"), and so did `%!user.path%` with a text. Both types now compare with a text: an address by what it is, a path settled and whatever its case.
- **A body that had been read still said its type was `item`.** It says `dict`, `list`, `binary` or `text` once read. Before anyone has read it, `%!user.data!type%` is still `item`: asking for the type doesn't read the body.
- **`request.part` was offered to the builder as a type.** It is marked internal, as the request is.

## The cause of F13

A setting that holds another (`webserver.setting.request`) made the inner one empty and never applied its `[Default]`s (`type/item/setting/this.cs`). It does now, for every nested setting, not only the webserver's.

## Settled by me

1. **The request item has `path`, `method`, `status` and `duration`.** The plan's table lists `ip`, `cookie`, `header`, `data` and `route` on it too. What was sent is read as `%!user.…%`, in an event as well, so it is said in one place. `route` is on neither.
2. **`after request` gets the request's time once more,** and runs after a 503 too: a request that was stopped could not be saved otherwise.
3. **An error carries nothing of the page's head:** no header or cookie the goal had set before it failed.
4. **What is refused before an app is made has no body and no number:** 400 for an address that is no path, 401, 404, 405, 413 by the declared length. No error is reported for them.
5. **A body read after the answer has ended is refused** (`RequestEnded`): the connection's next request may already be using it.
6. **What is read as what:** `text/*` is a text; `application/plang` and anything else unknown is bytes. One packing only (gzip, br, deflate), else 415. At most 1024 fields. A field named `@schema` is refused, as plang keeps that name.
7. **The first cookie of a name wins;** a header sent several times is one, joined with `, `.
8. **The first write says the format, to the end.** A text written after a list is json, as the list was.
9. **A redirect is a 302 and the goal goes on after it.**

## Not measured

Memory and time of a birth and a request: the bench is the codeanalyzer's. A request app has five more properties than in run 1, and a deadline.

## Smells checked on the diff

Glued name, creative name, naked collection, middleman, stored twice, flat copy, raw hand-off, stray helper, opened box, late stamp, fork, second answer, verb+noun.

New names: `message`, `body`, `field.list`, `part`, `pattern`, `ip`, `cookie`, `Site`, `Readable`, `Http`; `answer.Head`, `.End`, `.Cut`; `request.Use`, `.Head`.

- `request.Use` is a new static, reached by the three `response` actions. It stands on the type it answers.
- A header's name and a cookie's name are checked by the same rule in two places (`answer.Refused`, `cookie.Refused`), each with its own message.
