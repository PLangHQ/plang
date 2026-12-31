# webserver stage 4, files (v11)

From `architect/plan/brief-stage-4.md`. Each step is a commit of its own, its test seen red first.

**Patterns it follows:** a type per kind, decided at birth (`route/static` beside `route/goal`; `segment/glob`, `segment/folder`); one door (`type/answer`); one question, one answer, on the element (what sends a file is `type/file`); the reader that exists (`segment/list` reads a pattern too).

1. runtime2 merged in (70c4f4741).
2. What stage 2 left:
   - An event's pattern is read by `segment/list`, as a route's address is. A segment says what it takes (a route: a number is a number) and what it covers (a pattern: any one name). `*`, `**` and `icon-*.png` are segments, so a route and a pattern share them.
   - `Fluid.cs`: every xml mime is escaped.
   - F18: `image.Encode` makes an image of a text, reading it as a location, also when the text is of the image's own format. Its characters are its content then. `file.save` goes the same way, so it is fixed too; the console writes text and never asked the image.
   - `action.IsParallel(context)`, internal, asked by `webserver.start` and `event/call`.
3. `route/static`: finds its file from the request's one path under the app's root, asks the gate, judges the place the gate answered, and opens that same place.
4. `type/file`: what sends a file. It answers status, headers and which bytes, from what the visitor asked; `type/answer` sends them.
5. `request`: a file with no event naming its address makes no app; one with, runs as any request does, and its time is let go while the file is sent.
6. Mutations for rows 53 to 57 and 69 to 72, then the gate.

**No member on the locked core is needed.** `path` has `Location`, `Loop`, `IsUnder`, `Authorize`, `Stat` and `Open`.
