# webserver security, stage 2 run 2

**PASS** on `80ce11c7b`: no critical or high. Four mediums, all for the coder. Probed on a live server with a
throwaway C# test (removed). Semgrep: nothing in a file the run touched.

## The architect's two questions

**Can the page's goal still run, or anything be written, after a guard?**

| The guard | Page's goal |
|---|---|
| redirects (in an `if`, a called goal, a loop, a recovery, an event) | doesn't start; nothing more is written |
| throws | doesn't start |
| cancels, as its last step | doesn't start |
| **cancels, with a step after it** | **runs** (F15) |
| **calls a goal that cancels, then has a step** | **runs** (F15) |
| **cancels inside a loop** | **runs** (F15) |

`after request` and after-events still run, by design.

**`%error.id%`:** the number gives a visitor nothing. It is 48 random bits of a new GUID, and nothing a request
reaches looks an error up by it.

## What a visitor sends

- Json `{"type":"path","value":"/etc/passwd"}` stays a dict, also saved to `.json` and read back. A field named
  `@schema` is refused in a form, and a dict takes no such key.
- Header and cookie names are allow-listed, values refused on a line break; an error drops what the goal had set.
- Size is counted packed and unpacked, fields capped at 1024, json depth bounded, body read inside the request's time.
  These by reading; the run's C# tests cover them and I did not re-run those.
- A guard's pattern and the route ask the same settled path; case and the folder itself are covered.

## Findings

**F15 (medium): a cancel in a guard doesn't end it.** A `Handled` answer doesn't stop a step list, and `foreach` ends
only that item's turn, so the guard goes on and its last answer is what the request sees. The behaviour is older than
this branch and holds for every `before` event; `before request` is where it becomes a way past a guard.
`ACancelledRequest_NeverStartsItsGoal` covers only a cancel as the last step. Proposed: a cancel ends the event's own
goal, as redirect ends the request's.

**F16 (medium): a `%id%` pattern guards nothing.** `before request to /product/%id%` (and `{id}`) is accepted and
`GET /product/5` passes it. `/product/*` holds. Proposed: refuse `%` and `{` in a pattern, or read `%name%` as one name.

**F17 (medium): XSS through an `.xml` template.** Rendered text now has its template's kind, so it goes out as
`application/xml`, and the encoder map has only `text/html` and `image/svg+xml`. A `<script>` with the XHTML namespace in
a query value comes back verbatim, and a browser runs that in an xml document. A `.js` template is now
`text/javascript`, unescaped. Proposed: add the xml mimes to the map.

**F18 (medium): a rendered `.svg` is read as a path.** `<svg>{{ q }}</svg>` answers 500, "File not found: <the markup>".
A template that is only `{{ q }}` serves the file the visitor names (`?q=secret.txt`). By the diff it comes with the
kind added in this run. Seen over the web; not checked from a console or `file.save`.

## Older findings

F6 (pattern half) and F13 fixed. F8: the request half is fixed, the nonce half is stage 3. F1, F4, F5, F9 to F12 and F14
are as they were.

## Not run

The full suite (the coder's gate is the gate), and no load or timing attacks.
