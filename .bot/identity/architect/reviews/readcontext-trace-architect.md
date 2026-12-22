# ReadContext, field by field — my own trace, before the codeanalyzer's

Ingi: "obp is all about passing a reference … I am pretty sure [ReadContext exists] because of wrong design". Facts only; no shape proposed yet.

## Where it is made (12 sites)

`View.cs:334`, `data/Wire.cs:124`, `goal/this.Item.cs:61`, `type/this.cs:361`, `goal/step/action/formal/reader.cs:416`, `type/item/source.cs:302`, `type/clr/this.cs:121`, `type/item/this.cs:688`, `type/item/wire/this.cs:61`, `type/item/kind/json/this.cs:93`, `type/item/serializer/json.cs:111`, `module/screen/type/screen/this.cs:111`.

## Field by field

| Field | Set at | Read at | The object that already holds it |
|---|---|---|---|
| `Context` | every site | everywhere | the asker: already an object |
| `Template` | `source.cs:302` (`Type.Template`), `formal/reader.cs:416`, `wire/this.cs:61` | list/dict/text readers hand it to their parts (`list/serializer/Reader.cs:22-23`, `dict/...:23-24`, `text/...`), `serializer/json.cs`, `data/reader/this.cs:106` | the type being read (`Type.Template`), and for a part, its container's type |
| `Variable` | `source.cs:302` (`_variable`), `formal/reader.cs:416`, `wire/this.cs:61` | `type/this.cs:482-488` (a template's birth), text readers, `action/serializer/Reader.cs:153`, `variable/serializer/Reader.cs:20` | the source being read (`source._variable`), or the row (`.pr` action property) |
| `Origin` | `goal/this.Item.cs:61` (the `.pr` path), `source.cs:302` (`_origin`) | 18 error messages (`PrFormatOutdated` names the file), `goal/serializer/Reader.cs:45` (is the `.pr` under the os folder → which app), `:112` (the goal's path from its `.pr`) | the goal (`goal.Pr`), the source (`_origin`) |
| `IsBuilt` | `goal/this.Item.cs:61` (true, beside Origin), `formal/reader.cs:416` (true, the build's answer), `source.cs:302`, `serializer/json.cs:111` (passed down) | `type/this.cs:482-488` (the wire's / template's birth), `serializer/json.cs:111` | the source (`IsBuilt`); at the top, "it is the goal's `.pr`" or "the build's own answer" |
| `View` | init on `View.cs:334`, `data/Wire.cs:124`, `clr/this.cs:121`, `item/this.cs:688`, `wire/this.cs:61` | 24 reads: mostly `ctx.View.Reader(type…)` (which reader), snapshot readers, signature, `type.Read` passing it to the wire | the view object itself; the wire (`_view`) |
| `Verify`, `DeferVerify` | `data/Wire.cs:124`, `kind/json/this.cs:93` and `serializer/json.cs:111` (false) | signature's read | signature's: 116 removes them |
| `Window` | `data/Wire.cs:124` | signature's read | signature's: 116 |

## What stands out

- `source.cs:302` builds the bag out of the source's own fields: `Type.Template`, `_variable`, `_origin`, `IsBuilt`. The wire (`wire/this.cs:61`) does the same with its `_view`. So the object that holds these facts already exists: the **source** being read (`type.item.source`, whose kind the wire is). The bag copies them out of it to hand to readers.
- The top-level reads (`goal/this.Item.cs:61`, `formal/reader.cs:416`) set what a source would hold: a `.pr`'s bytes with their origin, built; the build's answer, built, with its variables.
- `Origin` and `IsBuilt` are set together at the `.pr` read: one fact ("these bytes are a goal's `.pr`"), stored twice. The formal reader sets `IsBuilt` alone, for the build's answer.
- Why a bag (5 whys, short): readers are functions over a `ref` JSON reader (`ITypeReader.Read(ref reader, kind, ctx)`) and hold nothing, so each nested read needs everything handed down; the facts that belong to the source are copied into the parameter.
