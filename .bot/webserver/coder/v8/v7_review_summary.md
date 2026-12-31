# The review of v7 (codeanalyzer v6, fail, on `bcad7ca0c`)

Blocking:

1. A redirect said in an event **after** a step is dropped, and the page's goal goes on (`event/on/after.cs`).
2. A query with a reserved name or too many fields is a 400 through `%!user.data%` and a 500 through `%!user.path.query%`.
3. How an address is settled is written twice: in `webserver/type/path` and in `request/pattern`.
4. The bench: a root's request grew from 3155 to 3225 KB, with no reason in the decisions.

Nits: the names `saved`, `told`, `up`, `server` in `request/this.cs`, and `_isOpen` in the cookie.
