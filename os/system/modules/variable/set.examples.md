Step text: `set %x% = 5`
Formal: `variable.set(Name=%x%, Value=5)` — no `Type`; the value is plainly a number.

Step text: `add 5 to %total%`
Formal: `math.add(A=%total%, B=5); variable.set(Name=%total%, Value=%!data%)` — `%total%` holds a number (`=> types`), so adding to it is arithmetic, and the set keeps the sum.

Step text: `add " world" to %note%`
Formal: `variable.set(Name=%note%, Value="%note% world")` — `%note%` holds a text (`=> types`), so adding to it is the text it held followed by what is added; no math.

Step text: `clear %cart%`
Formal: `variable.set(Name=%cart%, Value=null)` — one variable made to hold nothing, whatever it held (clearing it and emptying it are the same); the variable stays.

Step text: `set default %note% to empty`
Formal: `variable.set(Name=%note%, Value=null, Default=true)` — "empty" says it holds nothing: null.

Step text: `set default %enabled% = true`
Formal: `variable.set(Name=%enabled%, Value=true, Default=true)` — "default" is what `Default` means.

Step text: `set %birthday% = "2026-01-01"`
Formal: `variable.set(Name=%birthday%, Value="2026-01-01", Type={"name": "date"})` — read as a date from its ISO form.

Step text: `set %timeout% = "PT30S"`
Formal: `variable.set(Name=%timeout%, Value="PT30S", Type={"name": "duration"})`

Step text: `set %version% = "2.0"`
Formal: `variable.set(Name=%version%, Value="2.0")` — a version label stays text though it looks numeric.

Step text: `set %iso%(duration) = "PT5M"`
Formal: `variable.set(Name=%iso%, Value="PT5M", Type={"name": "duration"})` — the `(duration)` token is not part of the name; it forces the type. The name is `%iso%`, never `%iso%(duration)`.

Step text: `set %doc% = "2026-01-01" as text`
Formal: `variable.set(Name=%doc%, Value="2026-01-01", Type={"name": "text"})` — `as` forces text over the date reading.

Step text: `set %img% = "real.gif" as image/gif strict`
Formal: `variable.set(Name=%img%, Value="real.gif", Type={"name": "image", "kind": "gif", "strict": true})`

Step text: `set %n% = "42" as int`
Formal: `variable.set(Name=%n%, Value="42", Type={"name": "number", "kind": "int"})` — `int` is a kind of `number`, never a name of its own.

Step text: `set %files% as list of path = ["a.txt", "b.txt"]`
Formal: `variable.set(Name=%files%, Value=["a.txt", "b.txt"], Type={"name": "list", "kind": "path"})` — `as list of <type>` keeps the element type: the list's `kind` is its element, never a bare `list`; each element is born the element type.

Step text: `set %cfg% = '{"port": 8080}', type=json`
Formal: `variable.set(Name=%cfg%, Value="{\"port\": 8080}", Type={"name": "item", "kind": "json"})` — `type=json` (or `as json`) keeps the value as json text, written exactly as the step's literal; never parsed into a dict: `Type` is `item` of kind `json`, never `dict`, and never `json` as a name.

Step text: `convert %json% from json, write to %dict%`
Formal: `variable.set(Name=%dict%, Value=%json%, Type={"name": "dict"})` — `from json` parses the json text in `%json%` into a dict; the source `%json%` is the Value (never dropped), and `Type` is the target structure that parses it. The opposite of `as json`, which keeps a value as json text.

Step text: `set %invoice% = %body% as invoice.schema.json`
Formal: `variable.set(Name=%invoice%, Value=%body%, Type="invoice.schema.json")` — the schema file is the type.

Step text: `validate %invoice% as invoice.schema.json`
Formal: `variable.set(Name=%invoice%, Value=%invoice%, Type="invoice.schema.json")` — no other variable is named, so the data's own gets the result.

Step text: `set %book% = %body% as {title: text, tags: list of text}`
Formal: `variable.set(Name=%book%, Value=%body%, Type={name: "dict", schema: {title: "text", tags: {name: "list", kind: "text"}}})` — written fields are a schema too.

Step text: `set %bills% = %body% as list of invoice.schema.json`
Formal: `variable.set(Name=%bills%, Value=%body%, Type={name: "list", kind: "invoice.schema.json"})` — each row is that schema: `Type` is the list, the file its kind, never the file alone.

Step text: `set %bills% = %body% as dict of invoice.schema.json`
Formal: `variable.set(Name=%bills%, Value=%body%, Type={name: "dict", kind: "invoice.schema.json"})` — each value is that schema: `Type` is the dict, the file its kind, never the file alone.

Step text: `set %people% = %body% as dict of {name: text}`
Formal: `variable.set(Name=%people%, Value=%body%, Type={name: "dict", kind: {name: "dict", schema: {name: "text"}}})` — each value has these fields: the outer `dict` is the step's, the written fields are the kind inside it.

Step text: `get 'https://example.com/rates.json', write to %rates%`

Step text: `hash %password%, write to %passwordHash%`

Step text: `call GetUser id=%userId%, write to %user%`

Step text: `sort %names%, write to %sortedNames%`
