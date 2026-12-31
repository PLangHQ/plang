# Stage 2a: On the page, against a stand-in server

**Goal:** a plain HTML page with plang.js on it sends its links and forms as signed Data and shows what comes back. Ingi: "A" (37): the browser's half now, the real server after `webserver` stages 3 and 5 (2b).

**Scope:**
- `app/screen/element`, with the kinds `form` and `link`; the writer for the screen; `app/type/item/code` (html is its kind, as in plang) and `call`;
- the writes: `replace` (the default), `append`, `prepend`, `before`, `after`;
- `app/goal`: `app.goal[address]`, `call`, `on.call.before/after`; `app/event` as far as those and `on.submit` / `on.click` need;
- `app/channel/type/message`: the request and its answer;
- an error shown on the page; the address bar and history; the entry script a page loads.

**Not here:** the server (serving the script, its line in the page, checking a signature); the service worker; file inputs; verbs other than the writes, events and `navigate to` sent by the server, replacing what the library does (stage 3); `ask`, `channel` and the poll.

**The stand-in** is the test's own server on 127.0.0.1, answering with Data written by plang's C# serializer, so the format is plang's and not a copy of it. Nothing of it is production code.

## Design

Decision numbers are in `summary.md`. The element is what plang calls `%!screen.element["#cart"]%` (`os/system/modules/ui/element.notes.md`).

- **An element** answers its data and shows a Data (3, 8). A form answers a dict of its inputs, each of its type, and calls its action: `app.goal[action].call(data)`. A link calls its `href`. `on.submit` / `submit()` and `on.click` are as any item's.
- **Which links and forms** (9): the own site's, with nothing written. `rel="external"`, ctrl/meta/shift/middle click, `target="_blank"`, `download`, `#section` and other sites stay the browser's.
- **The request**, as `webserver`'s plan says it (stage 3): a body in plang's format is the signed Data, `Content-Type: application/plang`; with no body (a link, a GET form, whose inputs go in the query) the header `X-Signature` carries a signed Data that holds nothing. `Accept: application/plang`. The signature's contract is `plang request POST https://host/path?query`; its exact text isn't settled there yet, so it is made in one place. Each send signs a copy of the Data (stage 1, security 2).
- **The answer** is one Data per line, each shown as it arrives. There is a cap on the size of one. A wrong line is an error Data.
- **Where it lands:** a value that names no element goes into `plang-target` (a CSS selector, one or many, 9, 10), else it is the page: its title and body, and the address goes into the history. A `call` names its element and its way (36). A part leaves the address bar. Back and forward ask again. An appended element whose id is already there replaces that one where it stands (25).
- **Html and scripts:** `code` of kind `html` is shown as html and its scripts run (33). `text` is shown as text, never as html. A rendered `.html` template is already `code`/`html` (`module/ui/render.cs`).
- **A call on the wire** (36): `{"type":{"name":"call"}, "value":{element, verb}, "property":{value: the Data to show}}`; a goal call is `"value":{goal}`, each input a property under its own name. plang has no C# `call` type yet: the stand-in writes that record, plang's serializer the values in it. The server's type comes in stage 3.
- **Error** (11): next to the element that made the call, else at the top of the page; an element of class `plang-error`, the next call from there takes it away. A lost connection is one. Also written to the console (24).
- **Goals are addresses** (32): `*` and `**` as plang's goal patterns; the query isn't matched.
- **OBP:** nothing asks what kind a Data is: the type shows itself (4). An element is made at its first ask; the key too.
