# sensitive, decision 37: every place that makes text or bytes from a value

At 97a98453b (1a, 1d, 1c in; 1b and stage 2 not). "Today" is what a secret gives there. **run** = a probe or a red
test showed it; **read** = from the code. Secrets and keys in the probes were made up, with the key variables unset.

Left out: places only plang's own names go through (type, action, property and file names, ids, fingerprints), options
typed `text` or `path` (a secret stops there: `Cannot bind a sensitive to text`, run), and readers.

## For you: no decision covers these

| # | place | step | showing or use | today | suggestion |
|---|---|---|---|---|---|
| N1 | `type/item/signature/this.cs:153`, `this.Wire.cs:56` | `sign`/`verify` contracts | use | **one secret passes for another**: signed for `[%alice%]`, verifies for `[%bob%]` (run) | letters (34): stops |
| N2 | `type/item/this.cs:819` (`Pack`, plang's `Encode`, Out) | `archive.pack` of a value | use: the value is taken out to come back | `****`; unpacked it is a hidden secret and stops when used, so it fails closed (run) | as `file.save` (20): the characters, typed, so it unpacks as a secret |
| N3 | `module/window/type/window/this.cs:99,148` (`text.Encode`, Out) | a message or a `call`'s arguments to a window's page | a screen: showing. A script filling a login form: use | `****` (read) | showing, as 41 reasons for an llm; say if form filling is wanted |
| N4 | `module/crypto/code/Default.cs:70` | `crypto.verify`'s `Hash` | use | `InvalidHash: not valid base64`, fails closed (run) | leave; letters (34) would name the real reason |

## Uses (a secret must give its characters, or stop)

| place | step | today | covered by |
|---|---|---|---|
| `http/code/Default.cs:59,362-368` | request headers, default headers | `****`, built too: `Bearer ****` (run) | 7, 20: stage 2 |
| `http/code/Default.cs:55` | request url and query | stops, text slot (run) | 20: stage 2 |
| `http/code/Default.cs:78-95` | request body, form | `"****"`, `"pw=****"`, `pw=%2A%2A%2A%2A` (run) | 20: stage 2 |
| `http/code/Default.cs:761-805,847-863` | `http.upload`: text, fields | `****` (run). `As` file or base64: the `ToString` is a path or base64, so it fails (read) | 20: stage 2 |
| file path's `Write`/content | `file.save` | txt, json, csv: `****` with no error; `.bin` and a built text: `BinaryConversionFailed` (run) | 20: stage 2 |
| `type/item/path/http/this.cs:335` | `file.save` to a url | `****` (read; the probe stopped at permission) | 20 by its words; name it in stage 2's tests |
| `terminal/type/program/this.cs:113` | program parameters | `****`, built `k=****` (run) | 20: stage 2 |
| `terminal/type/program/this.cs:131-138` | environment, the step's and the setting's | `****` (run) | 20: stage 2 |
| `terminal/type/program/this.Run.cs:79-86` | `Input` | `****` (run) | 20: stage 2 |
| `terminal/type/process/this.cs:92-104` | `terminal.send` | `****` (run, red test). To a plang: signed, arrives hidden and stops (read) | 20: stage 2 |
| `parent/this.cs:94` (json, Out) | a sub app's value sent to its parent | `****` as an ordinary string (read): two secrets arrive equal | 20 ("to another plang app too"); name it in stage 2 |
| `llm/code/Live.cs`, `TypeSafe.cs` | plang's own key header | characters (run) | 30 |
| `type/item/list/this.cs:740` | `list.join` | `****` text (run) | 34: 1b |
| `type/item/list/this.cs:912-913` | group by a field | keys on `****` (read) | 34: 1b |
| `type/item/variable/code/Index.cs:48-66` | `%d[%a%]%` | key `"****"`: another secret reads it (run) | 34: 1b |
| `data/Operator.cs:250` | `contains`, `starts with` with a secret as the part | answers on `****` (red test) | 9, 19: 1b |
| `item.Pour` (`type/item/this.cs:805`, Out) | `hash` of a value holding a secret | hashes `****`: one passes for another (run) | 2: 1b |
| `type/item/base64/this.cs:127` | `as base64` | base64 of `"****"` (run) | 36: 1b |
| `sensitive.Pour` | `hash`, `verify`, file bytes | characters (run) | 2: done |
| binary conversion | `as binary`, `.bin` | stops (run) | fails closed |
| `signing` | `sign` of a secret or a holder | signs `****` (red tests) | 4: 1b |
| `crypto.encrypt` | | refuses everything (run) | nothing to do |
| `ui/code/Fluid.cs:134` | a template's filter or condition | the text `****` (read) | 35: 1b |

## Showings (`****` is right)

| place | what | today |
|---|---|---|
| `channel/type/stream:76`, `file:41`, `goal`, `test:38` | `write out`, logs, channels | `****` (run for stream) |
| `ui/code/Fluid.cs:123,143,363-383` | a rendered template | `****`, but the answer is plain text: 35 makes it a secret (1b) |
| `llm/code/OpenAi.cs:543-605` | a message (41) | **not yet**: a named secret fails `CreateItemDeclined` (`%onstream% holds a null`); a text built from one too (run, red tests) |
| `llm/code/OpenAi.cs:95,121,133` | schema and format put into the system message | `schema: ****` (run) |
| `llm/code/OpenAi.cs:529` | a tool's answer (41) | Out, `****` (read) |
| `llm/code/OpenAi.cs:393-411,970-977` | retry text, kept tool arguments | strings from the model or an error already masked: no value is written here (read) |
| `llm/code/OpenAi.cs:778-795` | the answer cache's key | two secrets make one request, so one answer (run with a schema): right by 41 |
| `llm/code/Saved.cs:116` | a test's saved answers | 21; red on the message failure above |
| `error/throw.cs:107`, `assert:188`, `output/ask` question | what is only shown | `****` (26) |
| `data/code/Default.cs:18,45`, `data/this.Diff.cs`, debug, trace, report | diagnostics | `****` (read) |
| `screen/type/screen/window/this.cs:66` | a value shown in a window | `****` (read) |
| `formal/writer.cs:89`, `View.cs:42` | formal, views | `****` |

## Keeps the characters or nothing
`store/sqlite/this.cs:339` (Store: characters), snapshot (null, 6), a `.pr` (literals only).

## Seen beside it
- `variable.set(..., Type="text")` on a dict, and `Type="sensitive"` on a hash, keep the value as it was and say nothing
  (run). Older than the branch.
