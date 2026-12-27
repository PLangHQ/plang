# schema — security v2: which types may be a field (decision 30)

A design question, before anything is built. Run on 80fba9e53's code (the branch has the same `PLang/`), with made-up
files, a program variable and two local servers. A "sender" answered json; each text of it was made a type with
`set %x% = %r.key% as <type>` (formal: `Type=`).

## What making, asking or writing does (run)

| Type, from a sent text | What happens |
|---|---|
| `variable` | `write out %x%` prints **the program's own variable** the sender named. Also through a text first |
| `image`, `{image, gif}` | a file name: writing it prints **the app's own file**. A url: writing it GETs **the sender's url** |
| `list` of `image` | made; holds the path (the same reference, one level down) |
| `path` | writing shows only where. But `if`/`assert` and `.exists` answer whether **the app's file** is there, `.size` how big; a url is **HEADed** (asked first) |
| `archive` | holds a reference to the named file of the app |
| `file`, `url`, `directory`, `code`, `table` | refused ("cannot make ... from a text value") |
| `goal`, `action`, `module`, `identity`, `setting`, `permission`, `signature`, `window`, `process`, `screen`, `browser`, `ask`, `cursor` | refused |
| `binary`, `base64`, `tag`, `clipboard`, `conversation`, `message`, `type` | hold what was sent, nothing else |

By reading: `goal` is chosen by name only where a parameter is typed goal (`ICreate.Select`), not through `Make`.

## Is there a line in the code?

No. Nothing says "I hold my own value". `IsName` marks `variable`, `IsSelected` marks `goal`, `Open` and
`AsBooleanAsync` are overridden by some references and by some plain holders; `path` and `archive` carry no mark.

## I'd rule

1. **An allow list, said by the type itself,** closed by default, so a new type or one from a dll is no field until it
   says so (an addition on the locked core: Ingi's).
2. On it: `text`, `number`, `bool`, `date`, `time`, `datetime`, `duration`, `guid`, `binary`, `base64`, `list`, `dict`,
   `choice`, `sensitive`, a schema, and `image` (and other content) made only from the bytes, as 30 says.
3. **`path` off it.** It does not only say where: `if %form.avatar%` reads as "was it sent?" and asks the disk or the
   web. A text field, and the program makes a path by a step.
4. The same test at **every depth**: `items`, `additionalProperties`, `dict of`, `list of`, `anyOf`, `$ref`, `default`,
   and a `format`.

## `%…%` in sent data (run)

Stays plain characters: as `text`, `{text, md}`, `dict` (from a text and from an object), nested `dict` and `list`,
read as `%p.a.b%` and copied into another variable. A plang-shaped text that declares `"type": variable`, made
`{item, plang}`, stays text. `Type="text/md"` and `"image/gif"` are `UnknownType` in formal; the kind is written
`{name, kind}`.

## Seen on the way (not investigated)

The permission prompt for the url an image fetched at `write out` named the app as `"//"`, not the program's folder.
