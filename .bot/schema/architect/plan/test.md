# schema: the tests

One row per behaviour of `start.md`. The test designer writes a stage's rows before its code exists, and adds what this list misses, marked as their own. Stage 1 now; each later stage when the one before it is accepted.

## How

- **Real tests, with their bodies.** Each goes in the way a program does, a step (words in plang, the formal in C#), and looks at what comes out: the error, the value, what ran. It compiles today and names no member the coder will add.
- **Today** is mostly by reading. A red row is run and seen to fail for the row's reason. A row that turns out the other way is a finding: tell the architect. What was seen stands in `.bot/schema/test-designer/tests.md`.
- **The coder can't change a test to make it pass.** One that looks wrong comes to the architect.
- **No error text shows what was sent.** Every row that ends in an error also looks for the sent value in the whole error (message, causes, `!error` written out) and doesn't find it.
- The plang tests live in `test/plan/schema/`, each at the path of what it tests, with the schema files beside them. The index is `test/plan/schema/start.goal`. The C# ones stand beside the class's others. An existing test that covers a row is named, not written again.
- The `.pr` is the builder's. The plang tests are written in words, as a developer writes them (62), and the builder builds them. Formal is only for what no words can say.

`createUser` below is the file in `start.md`, in stage 1 without its `minLength`, `format` and `minimum`: those are stage 2's, and until then a file with one is refused (20). A type is written as `start.md` says a step holds it (18). "The error" is one `ValidationError`, 400, with its problems in `%!error.validation.list%`.

## Stage 1: a file is a type

**Making the value**

| # | Step or data | Expected | Today |
|---|---|---|---|
| 1 | all four fields right, `as createUser.schema.json` | set; `%form.name%` is what was sent | red: unknown type |
| 2 | `age` sent as `"42"` | the number 42 | red |
| 3 | `age` is `"abc"` | the error: field `age`, rule `type`, the message says a whole number | red |
| 4 | no `name`, no `email`, `age` `"abc"` | one error with three problems | red |
| 4b | a required field that was sent and refused (a mutation survived) | one problem for it, not also "is required" | green |
| 5 | a refused set | the variable holds what it held before; one never set stays never set; the step's `on error` runs | red |
| 6 | a field the schema doesn't name | left out of `%form%` | red |
| 7 | the same, with `additionalProperties: false` | the error: that field, rule `additionalProperties` | red |
| 8 | `phone` null | as left out | red |
| 9 | `email` null | the error: `email`, rule `required` | red |
| 10 | a field that allows null, sent null | held; it exists | red |
| 11 | 42 for `name` | "42" | red |
| 12 | a dict for `name` | the error, rule `type` | red |
| 13 | an address inside, its `street` a dict | the error: field `address.street` | red |
| 14 | a list of lines inside, the third with no `count` | the error: field `items[2].count` | red |
| 15 | `as list of order.schema.json`, the second row wrong | the error: field `[1].…`; the first row's fields are not listed | red |
| 16 | `integer`: `42.0`, `42.5`, 1766577600000 | 42, the error, the number | red |
| 17 | the data is a json text, a dict, and an http answer not yet read | each is made | red |
| 18 | the data is a text that isn't json, or a list where a dict should be | the error, one problem, no field | red |
| 18a | an http answer whose json is broken, not read before the set | the read's own error, not the validation one; the variable as it was (28) | check: with a type plang knows, green since `sensitive` |
| 19 | the value came from another variable: `set %form% = %raw% as …` | `%raw%` is as it was | red |
| 20 | 500 rows, every one wrong | 100 problems, and the message says there are more | red |
| 20a | a secret in the data, its field a `string` | the error: that field, rule `type`, saying it is a secret; the variable as it was; neither the secret, its length nor `****` in it (27) | red: unknown type |
| 20b | a secret where the field is an `integer` | the error: that field, rule `type`; neither the secret, its length nor `****` in it (27) | red |

**`default` (17)**

| # | Step or data | Expected | Today |
|---|---|---|---|
| 21 | `page`, default 1, not sent | 1; it exists; written out with the rest | red |
| 22 | sent | what was sent | red |
| 23 | required, with a default, not sent | filled, no problem | red |
| 24 | a default its own type refuses (`"abc"` on an integer) | an error in the file | red |
| 25 | inside an address that wasn't sent | the address is empty, nothing filled | red |

**Reading a field**

| # | Step | Expected | Today |
|---|---|---|---|
| 26 | `write out %form.phone%`, `if %form.phone% is empty`, `"Call %form.phone%"`, not sent | prints nothing; true; `Call ` | check: some stop today |
| 27 | `%form.phnoe%` in the same three | the step stops, naming `phnoe` and createUser | red for `if` |
| 27a | `if %form.phnoe%` with every other operator (79): `is dict`, `is text`, `is createUser`, `is createUser.schema.json`, `is not createUser`, `=`, `contains`, `>`, `in`, and on the right side of `=` | the step stops, naming `phnoe`, each | red by reading for the three with createUser |
| 28 | `%form.address.street%`, no address sent | empty | red |
| 28a | `%form.items.first().note%`, the first line sent without its note (50): written out, inside a text, `is empty`; then `.note` misspelt | empty in the three; stops, naming the word | red by reading |
| 28b | a method on a field that wasn't sent (50) | stops, and the error says the field is empty | red by reading |
| 28c | `list.count`, `first`, `join` and `contains` on a list field that wasn't sent (57) | as on a variable set to empty, and the error says it is empty | red: "is a list, not a list" |
| 29 | `%form.address.stret%`, no address sent | stops | red |
| 30 | a field called `count`, sent and not sent | the field; empty, never the number of fields | red when not sent |
| 31 | `if variable %form.phone% exists`: not sent, sent, sent empty (`""`) | false, true, true | red: no such type; green on a plain dict |
| 32 | `set default %form.phone% = "none"`: not sent, sent | written; left alone | red |
| 33 | `where phone is empty` on a list of createUser, no row with a phone | all rows, no "no such field" error | red |
| 34 | the names of `%form%`'s fields, and its count | only what is there | red: no such type; green on a plain dict |
| 34a | `call Foo phone=%form.phone%`, not sent. In Foo: `is empty`, `write out`, `exists`, `set default … = "none"`; and when the caller has a `%phone%` of its own | true; prints nothing; false; "none"; never the caller's (22) | red |

**Its name**

| # | Step | Expected | Today |
|---|---|---|---|
| 35 | `%form!type%`; of a list of orders | `createUser`; `list<order>` | red |
| 35a | `%form!type%` compared (52): `==` with "createUser", "CREATEUSER", "dict"; `!=` "dict"; a plain number's with "number"; a list of orders' with "list<order>"; `%a!type% == %b!type%`, the same and another | true, true, false; true; true; true; true, false | red: an error. Without quotes it's the builder's to write as `==` (115), so row 45v2 has it |
| 36 | `is createUser`, `is dict`, `is text`, `is item` | true, true, false, true | red |
| 37 | `is createUser` on a plain dict with the same fields | false | red: unknown type |
| 38 | `is creatUser` | stops: unknown type | green |
| 39 | two files called `line`: `is line`, `is orders/line.schema.json` | both true for the one; only the first for the other | red |
| 40 | `is line` on another value, the file in another folder and never read | false, and the same after it's been read | red |
| 41 | `phone.schema.json`, a text | `is phone` and `is text` true; everything a text does works | red |

**The other two forms**

| # | Step | Expected | Today |
|---|---|---|---|
| 42 | `as {name: text, age: number}` | fields made; none required; a missing one empty; an unknown one stops; `!type` is `dict` | red |
| 43 | a list, a dict and a file inside the short form | each made | red |
| 44 | a type nobody knows in it (`{name: txet}`) | stops, naming `txet` and `name` | red |
| 44a | a type plang has that no field may be, in the short form (31): `variable`, `path`, `file`, `url`, `directory`, `archive`, `goal`; one of them also as `list of`, and one level down | stops, naming the word and the field; a variable or a file of the app with the sent name is never read | red |
| 44b | each type a field may be, in the short form, but `image` (stage 2): a value that fits | made | red |
| 45 | `as dict of number` | `"3"` is 3; any name; a missing one is empty, and a step that reads it goes on (the first test passed on the error itself, 71); `exists` false, `set default` writes; `%price.count%` is how many it has; "abc" is the error | the missing name red, run by the builder in plang |
| 45a | fields called `name`, `kind`, `strict` and `template` in the short form | four ordinary fields | red |
| 45b | `Type={name: "text", phone: "text"}` | stops, naming `phone` | red: a text, `phone` dropped |
| 45c | `{name: "list", kind: "order.schema.json"}` on a dict | the error, one problem, no field | red: succeeds, and it stays a dict |
| 45d | each form in 18, a step written to its `.pr` and read back, and its formal read again | the same type, the file's letters as written | red |
| 45e | no schema: `{…} as number`, `{…} as list`, `{…} as list of text`, `[1] as dict` | stops: cannot make a number from a dict; the variable as it was (21) | red: succeeds, unchanged |
| 45f | no schema: `as sensitive` on a dict, a list and a hash | stops: the program would think it is hidden (21) | red: succeeds, and it is shown |
| 45g | no schema: a dict and a list `as text`, one with a dict inside it, and an empty one | a text, the same characters as `"%form%"` with a word beside it gives (25); `!type` is text | red: stays a dict |
| 45h | the same with a secret inside | it shows `****`; `hash` of it stops (25). Written when `sensitive` is merged in | red |
| 45k | no schema: a secret by itself `as text` | stops, as today; `%t%` isn't set (27) | green, and must stay so |
| 45i | `if %form% == "{…}"`, the dict's own json | as today, not comparable | green, and must stay so |
| 45j | `{…} as md`: a kind of text a dict can't be written in | stops, naming the kind (25). Not `as yaml`: that is an item of kind yaml, and valid | red: stays a dict |
| 45m | no schema (36): an image `as text`, read and not yet read; a path, a directory and a csv table `as text`; `%path% as image`, the table `as list`, `%folder% as file` | stops, and the variable holds the image as before; where it is, and the rows; stops, naming both types | the first is red: `[12 bytes]` |
| 45n | no schema (36): an image `as base64`, read and not yet read; the error of an image `as text` | its bytes in base64; it says `as base64` | check the first; the error is red |
| 45o | a variable set to itself as a schema (39), one that fits and one that doesn't; the second with an error handler that reads it; the first also from the step `validate %data% as …`, once the builder is taught | it is the type, its fields made; the problems, and it holds what was sent | red |
| 45p | a type two levels in (40): a value made `list of list of order`, then set `as list of list of invoice`; the same as a dict of lists and a list of dicts; set again as what it is | made anew, and what doesn't fit is told; the same fields and type, checked again (43) | red |
| 45q | a type in the step with a variable in it (41), whose value names a schema's file: as a field's type, a field's kind, the whole `schema`, inside a list's kind; `../` and a file outside the app the same. Then the same with `number` in the variable | stops, and the file is never looked for or read; a number | red |
| 45t | a value made of a schema, then changed: a field of the wrong type, a field it doesn't have, a required one emptied, a wrong row added to a typed list, the same one level down; then `as` the schema again, into itself and into another variable (43) | the error with each problem, and the variable as it was | red |
| 45u | `dict of number` sent `{a: 1, b: null}`; a schema's field that is a list of number, sent `[1, null]` (43); a plain `[1, null] as list of number` (45) | `b` is as not sent, reads empty; the row is a problem; the set is ok | check |
| 45r | `strict`, `template` (also one that doesn't exist) and `kind` beside a schema, and beside a file | stops, naming the word | red |
| 45s | a type held in a variable, with a word types don't have | stops, naming the word | green, and no test went red without it |

**The file**

| # | What | Expected | Today |
|---|---|---|---|
| 45aa | a type held in a variable, `{name: "text", template: "plang"}`, also one level down in a `kind`, and a value with `%secret%` written in it (51) | stops, naming `template`; the value is as it was, nothing filled in | red: dropped unsaid |
| 45ab | a type held in a variable, `{name: "dict", kind: {name: X}}` with X each of `path`, `file`, `url`, `goal`, `variable`, and a list of such a dict (57) | stops, naming the word; nothing sent is made one, no permission asked | red: `path` is made |
| 45ac | the same, nested 65 deep and 10,000 deep, by a loop of `set %t% = {name: "list", kind: %t%}` (57) | stops, saying it is too deep; the process lives | red: 10,000 ends it |
| 45ad | `is order`, `is group`, `is json`, each with a schema file of that name, which plang has as a kind (70): a value of it, a plain dict, a row of a list of them. | true, false, true | `order` red, run by the builder in plang |
| 45af | `event`, `message`, `file`, `image`, `goal`, `text` as a schema file's name, which plang has as a type (73). A value of it: `is event.schema.json`, `is event`, `is dict`, `%x!type%`, `%x!type% = "event.schema.json"`, a row of a list of them; a value of plang's own (an image, a text) `is image`, `is image.schema.json`; the value of `image.schema.json` set `as text` and written out, as any dict | true, false, true, `event.schema.json`, true, the same; true, false; as any dict, never taken for an image | red: the file is refused |
| 45ag | a method on the left of `is` that changes something each time it's called (74): `is` a type it is, a type it isn't, a kind, a schema's name, a schema's file | called once, each | red by reading for a type it isn't, a kind and a schema's name it isn't |
| 45ah | a dict of a type no field may have (`path`, `variable`, `goal`), and of a word that is no type, each spelled `kind: "path"` and `kind: {name: "path"}` (83): written in a step, and held in `%t%`; the value a dict, a json text, and a dict inside a list and inside a dict; a message from outside that says its value is one, unsigned: the error is the type's, not `UnsignedPlang` (84, 89); `kind: "number"` both ways | the step stops, saying that a dict can't be of it, in every one; checked, both ways | the name spelled plain is quietly unchecked, run by the codeanalyzer |
| 45ai | `%x!type%` of `[] as %t%`, `%t%` a list of a list of a list of number, and of the same written in a step (seen by the codeanalyzer, not traced) | the whole type, `list<list<list<number>>>`. With `[[["a"]]]` the set is ok, since no row is walked (45), and reading `%x[0][0][0]%` stops, saying a number; set again `as` a list of a list of a list of text, it is that (89) | says `list<list>`, and the wrong row is read as it is |
| 45ae | a text with a whole value in it, `"row %order% type %order!type%"`, written out in a `foreach` over a list of orders and over plain dicts; two whole values in one text, `"%form[0]% and %form[1]%"`, orders and plain dicts (72) | the value as json inside the text; both values | the first green; two values red, both ways, older than schema (run) |
| 45z | a type held in a variable, its `kind` a dict: `{name: "list", kind: {name: "dict", kind: "number"}}` (50) | the same type as written in the step, or stops naming `kind`; never a bare list | red by reading |
| 45v | built by the builder, the same intent in several wordings (44): `set %form% = %request% as createUser.schema.json`, `validate %data% as …`, `check that %data% fits …`, `make sure %data% is a valid …, on error call ShowProblems`, one of them in Icelandic | each the same action, with the file as its `Type` | when the LLM has been taught |
| 45y | a schema's number sent `"NaN"`, `"Infinity"`, `"-Infinity"`, `"1e999999"` (49); a plain `"NaN" as number` | the problem, "must be a number"; as today | red |
| 45v2 | built by the builder (52): `if %form!type% = "createUser"`, `… is "createUser"`, `… equals "createUser"`, and `… is createUser` | `==`, all four (115); `is not createUser` is `!=`; `if %form% is createUser` stays `is` | check |
| 45w | `if %x% is %kind%` (48): `%kind%` the name of the value's schema; of another one that was read; of one that wasn't; a path to a schema's file, `../` too | true; false; `UnknownType`, and the disk isn't asked, nor permission | red by reading |
| 45x | `is order` 100 times in a loop, on values that aren't one, the file in another folder of the app and never read (48) | false each time, and the folders are gone through once | red by reading |
| 46 | from a goal in a folder: `createUser.schema.json`, `../x`, `/x` | the goal's folder; as any file step; the root | red |
| 47 | no such file | stops, naming the path | red for the reason |
| 48 | not json; json that is a list | stops, naming the file; nothing of its content in the error | red |
| 49 | a word plang doesn't know (`minLenght`), deep inside | stops, naming the word and where it stands | red |
| 50 | a word on the wrong type (`minLength` on an integer), a `type` that isn't one | the same | red |
| 51 | a name not ending in `.schema.json` | stops, saying how to name it | check |
| 52 | `text.schema.json` (73, a named test change: it was refused) | read as any other; its value goes by `text.schema.json` | red |
| 53 | a file outside the app | asks for permission, as `read` does; refused, the step stops | red |
| 54 | the same file in a loop of 100 | read once | red |
| 55 | the file changed between two sets | the second set uses the new one; a value made before keeps its fields | red |
| 56 | two steps at the same moment, first use | one read, both right | red |
| 57 | a sub app over the same folder, 20 times | the file isn't read again | red |
| 57a | the maker has read a file outside the app; a sub app asks for the same one and is refused permission | the step stops, the kept schema isn't answered | check |
| 57b | a schema at a url whose answer tells neither size nor time, changed between two sets | the second set uses the new one | red |

**What works now and must stay**

| # | What | Today |
|---|---|---|
| 58 | `as list of path`, `as json`, `as text/md`, `as image/gif`, a number as `long`: the value and `!type` | green |
| 59 | a dict and a list with no schema: a field read, a write, 10,000 rows made. The bytes a read and a write allocate are pinned between today's and what one extra object per field would cost | green |
| 60 | a plain `set %x% = %y%` with a file not yet read doesn't read it | green |

## Stage 2: the rules

| # | What | Sense |
|---|---|---|
| 1 | each word in the table of `start.md`: one value that fits, one that doesn't, and the edge (length 1 of 1, 18 of 18, `exclusiveMinimum` at the number itself). The problem names the field, the word and what is allowed | both |
| 1a | `"format": "uri"`: a trailing space, U+00A0 and U+2028 inside, U+0090 (the codeanalyzer: taking either check out leaves every test green) | a problem, each |
| 2 | `multipleOf` 0.1 with 0.3 | fits |
| 3 | `pattern` finds anywhere unless anchored; one that needs a lookahead | an error in the file |
| 3a | `^\d+$` with digits of another script; `^\w+$` with `þ`; `^.+$` with a `\r` and with U+2028 in it; `[\d-]`, `[^\d]`, `\D`, `\W`, also inside a set; `^\p{L}+$` with `Þór` (54) | refused, refused, refused; each as json schema has it; fits | red by reading |
| 4 | each `format`: right, wrong, and a plang type (`image/gif`). A `uri` stays a text and nothing is fetched when it's written out | both |
| 4a | `image/gif` (30): a gif's base64, and the same as a data url; `"cat.gif"` and `"/private/anna.gif"`, a file by that name in the app; a png's base64; a text that is no base64 | `image<gif>`; the others a problem, rule `format`, and the file is never read: not at the set, not when `%form%` is written out |
| 4b | the types of 44a as a `format`, at the top, in `items`, in `additionalProperties`, in an `anyOf` and in a `$ref`'s file; `image` in the short form with a file's name sent | an error in the schema, naming the word and where it stands; the last a problem, as in 4a |
| 4a | a `uri` with a line break at its end, inside it, and with a space; an `email` of 254 characters and of 255 (58) | refused, refused, refused; fits, refused | red: the first goes through, and so does an address of any length |
| 5 | `minLength` with a `format`: counted on the text as sent | both |
| 6 | `enum` with another capital letter | refused |
| 6a | `const` and `enum` of a list and of a dict: one that is shorter, one that has more, the same (a mutation survived) | refused, refused, fits | green |
| 6b | a rule with no `type` beside it (67), as `additionalProperties` and as `items`: `{"enum": ["a", "b"]}`, `{"const": 1}`; sent one that fits and one that doesn't | fits; a problem, rule `enum` or `const`, at its name or its row | `additionalProperties` red since 0dad07ab7, by reading; `items` green |
| 6c | `"additionalProperties": true` and `{}` beside `properties` (67, 69): sent a field the file doesn't name; then a name neither the file nor the data has is read; the file without the word, sent the same | kept as it was sent, both; stops, naming it; left out | `{}` red since 0dad07ab7, `true` red, both by reading; the last green |
| 6d | `"items": {"type": ["string", "null"]}` and `"additionalProperties"` the same (68), sent a null; then without the "null" | held as a null row and a null value; a problem for the row, as not sent for the value (45u) | the first two red by reading |
| 6e | `"items": {"anyOf": [{"$ref": "order.schema.json"}, {"type": "null"}]}` (74, part 2 and 3), sent an order and a null | the row `is order` still, and the null is held | red until parts 2 and 3 |
| 7 | `if`/`then`/`else`: each way; two conditions in `allOf` | both |
| 8 | fields only a `then` names are kept when it applies, left out when it doesn't | both |
| 9 | `anyOf`: number before text, text before number; `card` and `bank`, `is card`; none fits | both |
| 9b | `payment` with `"type": "object"` beside its `anyOf` of `card` and `bank`; the same with an `amount` of its own; a file `payment.schema.json` with an `amount` and that `anyOf` (97) | `is card`, all three; `%order.payment!type%` is card for the first; the last goes by `payment`, `is payment` and `is card` |
| 10 | `oneOf` with a value that fits two | the first |
| 11 | `not`: refuses, never changes the type | both |
| 12 | `dependentRequired` | both |
| 12a | `then` with no `if`, `else` with no `if`, an `if` with neither; `{"type": "null"}` as a field's whole type (92) | an error in the file, naming the word |
| 12b | `country` a text that must be "US" or "IS", sent `"XX"`; an `if` on it with a `then` and an `else` that each require a field; then an `anyOf` and a `not` that ask about it (92) | one problem, `country`'s; nothing about the others |
| 12c | a field that is an `anyOf` of two dicts, sent as json's text (`"{\"number\": \"4111\"}"`); the whole sent as json's text, the file's top an `anyOf` (92) | a problem, as for a field with no `anyOf`; made |
| 12d | the type of 17, data nested 1,000 deep, made in a loop (92). Red it may end the process: run it alone | refused, "nested deeper than 64" |
| 12e | two values of one file, one that a `then` with a field applied to and one it didn't: `%a!type% == %b!type%`, `is` its name; `%a.state%` and `%b.state%`, not sent in either (92) | true; both; empty, both (115) |
| 12f | what the problem says when none fits (92): `card` and `bank`; two parts with only a `required` each; one sent a secret-looking value | the two names; each name that is missing; never what was sent |
| 12g | a `not`, and an `if` with an `else`, whose type has itself in a field, on a value that is any (`{}`) besides; sent data 1,000 deep, made in a loop (94) | refused, "nested deeper than 64", both; today the `not` lets it through |
| 12h | `%a%` of a file whose `then` has a field and applied to it; `set %b% = %c% as %a!type%`, where the `then` doesn't apply to %c% and its field is sent (94) | %b% as if made by the file: the field is left out, and reads empty (115) |
| 12i | two parts that both apply (an `anyOf`, a `then`), each saying `x` is an object, one with `a` and one with `b`, both sent; the same as rows of a list; `x.a` a date in one and a text in the other; a `minLength` in one and a `pattern` in the other (96) | `a` and `b` both there, each row too; a date; each rule asked | red: `a` is gone |
| 12j | two `then`s that both apply, one says `x` has the format `date`, the other `sensitive`, sent `"2026-01-01"` (96) | one problem, at `x`, naming both types, never what was sent |
| 12k | 12 `if`s that each add a field, 2,000 rows, so that more than 1,000 sets of them are used (96) | every row made, each with the fields of its own `then`s |
| 12l | the type of 17 on a value of C# dictionaries, 18 deep (96) | as fast as 17 | red: 34 s |
| 12m | a nullable field with a default, sent null, and an `if` that asks whether it is null (96, a mutation nothing caught) | the `if` applies; the field is null, not its default |
| 12n | `x` is a number in the value's own fields and only `required` in a part, and the other way round (the same) | a number, both |
| 12o | a field that is wrong in itself, and an `anyOf` where no option fits; an `anyOf` where every option fails on the same field; a `dependentRequired` that needs a field sent wrong (the same) | that field's one problem, each time, and nothing about the options |
| 12p | one value held in two fields, wrong for the same part in both (the same) | two problems, each at its own place |
| 12q | `if` with `required: ["card"]`, and no field `card` anywhere; the same with `"card": {}` in the `if`'s own `properties` (96) | an error in the file that says to write that; applies when `card` was sent |
| 12r | a file with a default, and one with none, first read by a sub app that has ended (96, 99) | the sub app isn't held, both; another file that builds on the first gets the default |
| 12s | a default that only a `then` has: the `then` applies and the field wasn't sent; another part that asks about that field (97) | filled; the other part sees no such field, whichever stands first |
| 12t | rows of `anyOf [inner, open]`, where inner is `anyOf [a, b]` with `if` kind is "swap" `then` a `else` b (103, the codeanalyzer's v11, 3): a row that is a, alone, before and after one that inner refuses | it is a and not b, all three |
| 12u | `if` k was sent `then` m `else` x, k named only in the `if` (103): `{k: 2, m: 2}` made, then `validate`, then `as` again; the same with a `not` that names k | k and m are kept, and it's the same after each; `write out %form%` shows k |
| 12v | a default in the file that an `if` asks about, not sent; a field that is wrong, asked about by an `if` inside a `then`; one mistake found by the file and by a part (92, 97; three of v11's mutations live) | the `if` sees the default; neither side is asked; told once |
| 12w | 12u one level in (106): the `if` asks `address.country`, the file's `address` says only `street`; the same in a list's rows; `as` again after each | `country` is kept, and it's the same after each |
| 12x | a file whose only word is a `not` that names k, or an `if` with no side that applies (106): `{k: 2, other: 1}` | both kept: a value with no fields of its own keeps every name |
| 12y | 12u inside a part's field (112): `a` has a `not` or an `if` on `q`, said by a `then` and by an `anyOf`'s option; made, made again, and `set %form.a%` | `q` is kept, whatever its value, as when the file's own `a` says it |
| 12z | the rule over random files (112; in these and in 8o, 8p and 12aa a file or a value that fails with anything but the file's or the value's own error is red, never skipped, 140), a fixed seed: `if`, `then`, `else`, `not`, `allOf`, rows, three deep, no `anyOf` | a value made again of what was made is the same |
| 12aa | over 12z's files and values (113): each name that was sent, that an `if` or a `not` names at that place, and whose question is asked of the value (said by the file, or by a part that applies) | it is in what was made, where the value has fields. Red until 12y is fixed |
| 12ab | a field `pet` that is `anyOf` cat or dog, and an `if` in the file that asks about something inside `pet` (118); the same with a `then` THAT APPLIES and says of `pet`: a `not`, `lives` at most 9, a new field `tag` (125); made, and after `set %form.pet%` | `%form.pet!type%` is cat or dog and `is cat` answers, as when the file has no `if` |
| 12ac | a file that says `"additionalProperties": false` at the top, and whose `if` or `not` asks about `b.m`, which `b` doesn't say (119): made with `m` sent in `b`; the same with the closed type one level down, and as a list's row | `b.m` is kept, as in the open file. A name of the closed type's own that nothing says is still refused |
| 12ad | twelve small files, `s` with itself in `a` and `b`, each next one's `then` saying of `a` and `b` that they are the one after it (125); the same with fifteen; and ten `if`s over one field in one file | `SchemaInvalid`, naming the place, within a second and 20 MB (it takes 12, and without the limit eleven files took 17 and thirteen 64); the same, never the end of the process; loads |
| 12ae | the file says `a` is an `object` and no more, and an `anyOf`'s option says `a.p.q` is a number (96, 135): `"1"` sent there, and a text that is no number; the same said by a `then` that applies and by an `allOf`'s file; and in a list's rows | the number 1; the option doesn't fit, so the next one is asked, and with a `then` or an `allOf` the error names `a.p.q` |
| 12af | an order `{gift, shipping: {express, address}}`, `address` an `object` and no more (140): `shipping` has an `if` on `express` whose `then` says `address` has `phone`, and the file has an `if` on `gift` whose `then` says `shipping` has `note`; express and gift each sent and not; and the same as a list's row | loads; `phone` and `note` are there when their part applies. Red: the file doesn't load, `NullReferenceException` |
| 13 | `$ref` to a file beside the schema (not the goal), to `#/$defs/line`; its name | green |
| 14 | two files that name each other; a type that names itself | works |
| 14a | a file that is directly a list of itself, a dict of itself (81); a tree, `children` a list of the same file, data three deep | an error in the file, naming the word and the place, both; made, each child of the type |
| 15 | `$ref` to a web address | refused, no request made |
| 16 | a `$ref` to a file that isn't there | an error in the file, naming both |
| 16a | `employee` builds on `person` by `allOf` and `$ref` (46): both schemas' fields; a rule of person's broken; `is employee`, `is person`, `!type`; a third that builds on employee, `is person` | made; told; true, true, `employee`; true |
| 16b | a person `is employee`; a schema with the same fields that doesn't build on person, `is person`; person in a `then` that applied, `is person`; person in an `anyOf` or a `oneOf` that the value fits, `is person` | false, each, but the last, which is true (97) |
| 16c | two parents; a field in both, with a rule in each; types that can't both hold; two files that build on each other | `is` each; both rules kept; an error in the file, naming the field; an error in the file |
| 16d | an employee `as person.schema.json`; `is` on the same | a person, without `salary`; `%anna%` unchanged |
| 16e | person says `"additionalProperties": false`, employee builds on it and has `salary` (81): an employee with `salary`, one with a field neither names; the same with `true` in person, and with `{"type": "number"}` | made; refused, naming it; kept as sent; made a number. Two parts that say different types for the others: an error in the file |
| 16f | person has `name` as `["string", "null"]`, required; employee builds on it and gives `name` only a description, then only a `minLength`, then `"type": "string"` (90); sent a null | held as a null of its type, twice; refused the third time, naming it |
| 16g | person's `name` has the default `"x"`, employee gives it `minLength: 5` (90): employee used first; person used by a step before, then employee. The same with a default that fits both | an error in the file, both times and in the same words, naming employee's file and the field (91); the default, both times |
| 17 | a type that names itself in an `anyOf`, data 40 deep | answers in well under a second |
| 17a | files whose schemas combine each other (86): `P.f` is `allOf [P, Q]` and `Q.f` is `allOf [Q, P]`; three that do it in a ring; `allOf [d, d]` 30 levels deep, then `is` a name it doesn't have | read, and answered, in well under a second; a value of `P.f` is a P and a Q |
| 17b | `$defs` that combine in a million ways (87): `q0` is `{a: allOf [q0, q1], b: q0}`, `q1` to `q19` each `{a: the next, b: the next}`, `q20` empty; a file with 50 schemas that each build on the one before | an error in the file, saying that its schemas combine in too many ways, in well under a second; read |
| 18 | data 65 deep | refused |
| 19 | `uniqueItems` on 100,000 rows | within 60 seconds: every pair compared would be five billion |
| 19a | `uniqueItems` on 100,000 numbers chosen to have one hash, all different (56): doubles, and whole numbers that land together | as row 19 | red by reading |
| 19b | `uniqueItems` on 100,000 values whose two halves are chosen against `HashCode.Combine` (63): for j from 0 to 131,071, low half = (j · 2^15) · 2828982549 and high half = −(j · 668265263) · 2828982549, both mod 2^32; read as a double's bits (the finite ones), as a whole number of 64 bits, as a date's ticks and a duration's (those in range), and as the 8 bytes of a `binary` (65) | as row 19, each kind | doubles, dates, durations red by calculation; whole numbers and `binary` red, run in .NET outside plang |
| 19c | `uniqueItems` on equal values written differently (65): 1 and 1.0, 0.0 and -0.0, one instant at two offsets, a list of each | told as the same, each | green, and must stay so |
| 19d | `uniqueItems` on two images that differ (two with the same bytes went to the backlog, 66) | fits | green |
| 20 | a pattern and a text made to stall a regex | answers at once |

## Stage 3: a later write

| # | Step | Expected |
|---|---|---|
| 1 | `set %form.age% = 12`; `= "42"`; `= "abc"` | the error; 42; the error. `%form%` as it was after each error |
| 2 | `set %form.phnoe% = "x"` | stops |
| 3 | `set %form.email% to empty`; the same on `phone` | the error; `phone` is then not sent |
| 4 | `set %form.address.street%`, no address yet | the address is made, its other fields empty, one with a default filled (95); its required ones are not asked for |
| 5 | `add %line% to %order.items%`, right and wrong; `set %order.items[0].count% = 0` | made; the error, naming the row |
| 6 | every other way to change a list or a dict (insert, set at, sort, reverse, a row removed, a field emptied) | the type stays, a new row is checked |
| 6a | `%n%` is `[1, 2] as list of number` (97): `add 3`, `add "4"`, `add "x"`, `add [5, "x"]`; `add %m%`, itself a `list of number` with a wrong row that hasn't been read | in; 4, a number; stops; stops, naming the row; joins unread, and the wrong row says so when it is read (45) |
| 7 | `set %y% = %form%`, then a write through `%y%` | checked; `%form%` untouched |
| 8 | two fields that depend on each other, set one after the other | both writes land |
| 8a | `state` named only by the `then` for `country` "US" (95): %form% made with "IS", then `set %form.country% = "US"`, `set %form.state% = "NY"`, `validate`; `state` set to a dict; a name no part has | all three go, and `%form.state%` is NY; refused, its type; stops |
| 8b | `payment` is a card or a bank and wasn't sent (95): `set %form.payment.number% = "4111"`, then `validate`; one that is a card already, `set %form.payment.iban%` | it is a card; stops, a card has no `iban` |
| 8c | `state` is of the US list in one `then` and of the Canadian one in another (97): a US form, `set %form.country% = "CA"`, `set %form.state% = "ON"`, `validate`; the same with `state` a text in the file's own fields | all three go, both |
| 8d | a `then` that requires `state`, applied, with `state` among the file's own fields, and with it only in the `then`; `set %form.country% = "IS"`, `set %form.state% to empty`, `validate`; a part's field that is an object, written into after another part's took its place | all three go; `%form%` is still of its file |
| 8e | two of an `anyOf` have the field, and what is written fits both (97): `kind` is "a" with `x` a number, or "b" with `x` a text; %form% made with "a", then `set %form.kind% = "b"`, `set %form.x% = "5"`, `validate`; the file with the two the other way round | `%form.x%` is the text "5", both; never the number |
| 8f | `address` is the file's own with `street`, and a `then` for "US" gives it `state` too (103): `set %form.address% = {street, state}` with "US"; with "IS", then `set %form.country% = "US"`; the same by an `anyOf`, from a variable, and a list whose rows the `then` says more of; `validate` after each | `state` is kept, all of them |
| 8g | two parts say `x`, one `{a}` and one `{b}` (103): `set %form.x% = {a, b}` when both apply; when neither does yet | both kept; both kept, or refused naming the one that would be lost, never quietly |
| 8h | `k` and `v` depend on each other both ways: "a" goes with "x", "b" with "y" (12, 103): from a and x, `set %form.k% = "b"`, `set %form.v% = "y"`, `validate` | all go |
| 8i | as 8f with "US", and `state` is `"ZZ"`, in no list the file has | refused at `address.state`; `%form%` as it was |
| 8j | `set %n[0]% = %five%` and `add %five% to %n%` on a `list of number`, `%five%` a number that is read already (97, 103, 120), in bytes | what a plain list pays. The step's own `5` isn't read yet: a list of number reads it at the write and a plain list at its first use, so that isn't measured here |
| 8k | as 8f with "IS": `set %form.address% = {street, state: "New York"}`, which no part takes (106); the same with a name that nothing in the file says | refused at `address.state`; the unknown name is left out and the write goes on, as today |
| 8l | 8f and 8k again with the names in other letters, `{Street, State}` (107), with "US", with "IS", and `State: "New York"` | as 8f and 8k: kept, or refused at `address.state`; never quietly gone |
| 8m | a file whose fields are only under a `then` (112), `kind` is "cash": `set %form.details%` to `{note}`, to `{number: 7, note}`, to `"cash"`; the same with an `anyOf` that has an empty option | as `as` keeps it: all of it, as sent |
| 8n | 8f's list with 1,000 rows, nothing lost (112), in bytes a row | close to what it costs when only the file says it (7 KB in Release), never the 21 KB of today |
| 8o | the rule over random files and values (112), a fixed seed, `anyOf` too: `set %form.x% = v` beside `as` of what `%form%` holds with v in it, never of what was sent (139) | when `as` takes it and keeps all that was sent, the write takes it and keeps the same; when the write takes it, everything `as` keeps is there; else it's refused, naming a place |
| 8p | over 8o's writes (113): each place sent in v that any part of the file names there, whether the part applies or not | it is in `%form.x%`, or the write is refused naming a place. Never gone with nothing said |
| 8q | the file holds `k` to "a" while `v` is "x" (114, a mutation that lived): `set %form.k% = "b"`, then `set %form.v% = "y"`, `validate` | all go: only the file alone takes the first write |
| 8r | a part that doesn't apply says `address.state` as a number (114, a mutation that lived): `set %form.address% = {street, state: "abc"}` | refused, naming `address.state`; `%form%` as it was |
| 8s | a part that doesn't apply says `a` is `{q}` and closes it (`"additionalProperties": false`), the file says `a` is `{q}` (118): `set %form.a% = {q, p}` | taken, `p` left out, as `as` does. A name some part of the file has is still refused, as 8k |
| 8t | `a` is `{n: number, q: number}`, and the file around it says that if `a.n` is 9 then `a.q` is at most 10 (118, 121): `set %form.a% = {n: 9, q: 50}`, then `validate %form% as` the file; the same `if` written inside `a`'s own schema | taken, then `validate` stops at `a.q`: the rule is the form's, and waits for the whole. Inside `a` it is `a`'s own, and the write is refused at `a.q` |
| 8u | the `anyOf` option that applies says `a.p` is `{q}`, the other says `a.p` is any object (125): `set %form.a% = {p: {q, r}}` | taken, `r` left out, as `as` does: a part that lets any name through names none |
| 8v | the file says `a` is `{p}`, `p` any object; a `then` with nothing in it for `k` "1", and an `else` that says `a` has a whole number `r` and that its `p` has a text `p` (145): `%form%` is `{k: "1"}`, `set %form.a% = {r: 7, p: {q: "x"}}`; the same with `r` left out; over 8o's random writes, what `as` keeps and a write that was taken lacks | refused, naming `a.r`, and `%form%` as it was; taken, with `q`; none |
| 8w | a file that is only an `anyOf` (148): `n` a whole number, or `s` a text, each required; `%form%` is `{n: 1}`: `set %form.n% = "x"`, `set %form.n% = "7"`, `set %form.s% = "a"`; the same with a field of the file's own beside it, and with an option that says nothing | refused, naming `n`; a number; taken; with the empty option the first is taken as sent, as `as` does |
| 9 | a write that is refused: `%form%`, and a `%y%` set to it before; a secret written to a text field | neither has changed, and the error doesn't hold what was sent; refused as in stage 1's 20a |
| 10 | two fields that depend on each other, the second never set, then `validate %form% as` its schema (43, with stage 2's rules) | the error, naming the rule |

Stage 1's 45t changes a value by writes that this stage refuses. Its change steps then stop, so its cases move to rows 1 to 6, and row 10 keeps what 45t was for: that `as` a schema checks a value that has it.

| # | Step | Expected |
|---|---|---|
| 11 | a dict and a list of a schema changed by their own change members, called straight from C# with no step (as a module's own code would): a key set, a row added, set, removed (43, point 2); reversed, which keeps the type (95) | the new value's type is a dict or a list with no schema, and the one it was made from still has it. Every way a step has is in rows 1 to 6 (`list.add`, `set`, `remove`, `reverse`, `variable.set`, `remove`, the test designer's list); the codeanalyzer looks for another on the coder's diff |

## Stage 4: missing is an error for all data

First a list, before any test: which of our own goals (`os/`) and tests read a field that may be missing, and what each means by it.

| # | Step, on data with no schema | Expected | Today |
|---|---|---|---|
| 1 | `if %user.phone% is empty`, no phone | stops, with the ways out | red: true |
| 2 | `if %user.phone% is "x"`, `is text`, `contains` | stops | red: false |
| 3 | `%price[product]%`, `%items[5]%` past the end | stops, naming the path as the step writes it, not the key (80) | green |
| 4 | an option in a list, `git push %user.branch%`; an option by itself, `read %user.file%`, a timeout of `%user.wait%` | stops, nothing started | the first green, the others to be run |
| 4a | an option by itself that takes a list or a dict (102): `Parameter`, `Environment`, `Keep`, `Header`, `DefaultHeaders` as `%lists.nope%`, with nobody defining `nope`; the same with a schema that has `nope`, not sent | stops, nothing started or sent; as one left out | red; green |
| 5 | a call's parameter `phone=%user.phone%` | stops in the caller | red |
| 6 | `foreach %user.orders%`, none | stops | red: runs zero times |
| 7 | `if variable %user.phone% exists`; `set default %user.phone% to empty`, then read | false; empty | green |
| 8 | the field is there and null | empty, in each of 1 to 6 | green |
| 9 | `where phone is empty`, some rows without | as today | green |
| 10 | `{{ user.phone }}` in a page | prints nothing | green |
| 11 | a path that calls a method | called once | green |
| 11a | `if %user.names.first().phone% is empty`, no `phone` in it (102) | stops, and `first` is called once | red |
| 12 | `%user%` empty (null, and `{}`): `if %user.phone% is empty`, `write out %user.phone%` | stops, saying that `%user%` is empty (23) | red for `if` |
| 13 | `add "x" to %user.tags%`, `set %user.phone% = "x"`, no such field | written: a write asks for nothing | green |
| 14 | `%form.phone%`, which a schema has and wasn't sent, handed to `contains`, `in`, `starts with` and `ends with` and their opposites, on either side (102) | it contains nothing and is in nothing, no error | green |
| 15 | an option that is `%user.nope%` (104): `Clean` and `WorkingDirectory` of a start and an open, `set default %x% = 1` with its `Default`, `ask` with its `Sensitive`, a call's `Parameter` as a whole | stops, naming it, with nothing started, written, asked or called |
| 16 | `if variable … exists` (105): `%form.phnoe%`, `%form[%k%]%` with no such field, `%form.who.nope%`, `%name.nope%` on a text, `%name[0]%`, `%!data.nope%` | false, all of them |
| 17 | the same for `%text.a%` where the text is json that doesn't parse, `%form[%empty%]%` with `%empty%` set to empty, `%name.nomethod()%` (105; `""` is a name like any other, so there it's false, 109) | the step stops with that failure; never true, never false |
| 18 | `%form[%k%]%` read, written, in a condition and in a text, `%k%` holding a made-up key and no such field (105) | the error says `%form[%k%]%`, never the key, and only ways out that work (111): reading, asking whether it exists, and the schema's file; writing, the file. Never `set default`. The same for `%form.phnoe%`, and with the fields said in the step |
| 19 | `%d.nope.replace("a", "b")%`; `get %d.nope%`; `set default %form.who.nope% = 1` (105) | names `nope` and what lacks it; stops there, not in the next step; names the whole path |
| 20 | a missing field handed to a goal channel, and to a window's argument (105, two of v12's mutations live) | the step stops, naming it; nothing is written or opened |
| 21 | the decider's service refuses a request as too much (108): 8 questions where it takes 3 in one | every question is answered once, under its own id; the state is whole in each request; `usage` is the sum |
| 22 | one question alone is too much; another 400 (a wrong key, a question it can't read) (108) | the service's error, and nothing is asked again |
| 24 | an http request refused with a json body and with a plain text (109): `%!error.detail.body%`, and a field of it (named so by 115) | the body; the field for json; the message as today |
| 25 | the ways out for what can't take a name (114): `%form.rows.nope%`, `%form.rows[5].a%`, `%form.k.nope%` with k a text; the same three with no schema; an empty list; beside them a dict, `{}` and null | the first four: "ask first" alone. A dict and `{}`: all three ways. Null: asking first and `set default`, not the schema. Following each one that is offered works |
| 26 | `$ref` to `sub/addr.schema.json`, with another `addr.schema.json` beside the form (114): a field of it that isn't there, read and written | the error names `sub/addr.schema.json` |
| 27 | `application/problem+json`, refused and as a good answer; `application/vnd.api+json; charset=utf-8`; `application/geo+json` and `application/x+nosuch` (114) | json for the first three, a field of each is read; the last two are bytes, as today |
| 28 | a 502 that says json and is an html page (114, 117) | the step fails with the 502, its message with the text; `%!error.message%` in the handler works; `%!error.detail.body%` is set and written out as the text it is; a field of it (`%!error.detail.body.title%`) stops: the step's error is still the 502, with why the body can't be read as json (MaterializeFailed) in its list. A good answer the same, with that as its own error |
| 29 | a field only a `then` names, one only an `else` names, one inside the `address` a `then` gives, in a list's row; the side not applied (115): read in every kind of step, `exists`, `set default`, `is empty`; beside them a name only an `anyOf`'s option that wasn't taken has, and one nothing has | empty; false; filled; true. The last two stop the step |
| 30 | `%!error.detail%` and `%!error.detail.body%` (115) | the dict, and a field of it; `%!error.details%` isn't there |
| 31 | a request with `Unsigned=true` answered by a signed `application/x+plang`, `APPLICATION/X+PLANG`, `text/html+plang` and `application/plang` (118): a good answer, a stream, a 403 | the first two: refused, `UnsignedPlang`, for every spelling. The 403: still the 403, `UnsignedPlang` in its list, and `%!error.detail.body%` holds nothing (asked by its value, 130). A stream of a signed request: each line is checked, for every spelling |
| 32 | a signed request answered by a 403 with a plang body (125): one whose signature holds, one that was changed on the way, one with no signature | the message is the status alone, never the body's text; `%!error.detail.body%` for the first; why it couldn't be read, in the error's list, for the other two. A json or html body's text stays in the message |
| 33 | an answer with the content type `application/plang-goal`, in any casing, holding a goal that writes a file (133): a good answer, a 403 and a stream; signed for and with `Unsigned=true`; then `call` on it. The same bytes as `application/json` | the good answer and the stream: refused, `UnsignedPlang`, and no step ran. The 403: still the 403, `%!error.detail.body%` holds nothing, why is in the error's list. As json: a dict, and `call` refuses it |
| 23 | what fits is asked as today (108) | one request, the same body |

The list is `.bot/schema/test-designer/stage4.md`: nothing in `os/` breaks, two goals in `test/`, nine C# tests. Those that pin the old answer are changed by 22 to 24, each named and ruled in 80.

## Stage 5: kept and sent

First a list: every place that writes in the store's view (a saved setting, a snapshot, what a cache keeps on disk, the llm's kept answer), and every place that makes a type again. A row below is asked of each place on the list.

| # | Step | Expected |
|---|---|---|
| 1 | a createUser kept and read back: `is createUser`, `is dict`, `%x!type%` | true, true, `createUser`; a dict today |
| 2 | the same: `%x.phone%` not sent, `%x.phnoe%`, `set %x.age% = 12` | empty; stops; the error, as before it was kept |
| 3 | `list of order`, `dict of number`, the short form, a schema inside another, kept | each its type, all the way in |
| 4 | reading it back, and `is createUser` | the schema's file isn't opened (the file is deleted before the read) |
| 5 | the file deleted since: a field that is there, a field that isn't, a write | the value; the error names the file; the error names the file |
| 6 | the file changed since: `age` 12 was allowed and isn't now | the value as it was; `validate %x% as` its schema stops |
| 7 | an employee kept, `if %x% is person` (46) | true: its own file is opened to answer. Deleted: the error names it |
| 7a | `payment` is `card` or `bank` under `$defs` (9), a `bank` kept: `is card`, in an app that hasn't read the file | false, not "unknown type": its own file is opened first (81) |
| 8 | the store cases of 45af: a value of `event.schema.json` (73) | still `event.schema.json`, `is event` false |
| 9 | `write out`, a file, an http body, another plang app, `--debug`, a log | the same bytes as the plain dict's, a file compared byte by byte; only a dump in plang's own form (`--debug`) shows where the schema stands (148) |
| 10 | data from outside that says it is one (`{"@schema": …}`, a `type` with a `schema` in it, in http and in a file) | plain data: no file is opened, `is createUser` false |
| 11 | a sub app over the same folder, handed a createUser | its type, and no file read again |
| 12 | a snapshot resumed in an app whose folder doesn't have the file | as 5 |
| 13 | a kept value that a `then` with a field applied to, the field not sent; read back in an app that hasn't read the file (92) | the field reads empty; one that only the `else` has reads empty too (115) |
| 14 | read back, and the first thing done with it is a write (122): `set %x.age% = 12`, `set %x.nope% = 1`, `add {…} to %x.items%`, a row added to a kept `list of order` | each as before it was kept: refused, refused, checked, checked. Also for a file whose fields are only under a `then` or an `anyOf`. Never taken because the file isn't open yet. The `then` asks of another field than the one that is written, so that it still applies (148) |
| 15 | a kept createUser beside a fresh one of the same file (122): `%kept!type% == %fresh!type%`, the kept one added to a `list of createUser`, a call that takes one | equal; taken as it is; taken |
| 16 | a `list of order` with 10,000 rows, kept (122), in bytes a row beside a plain list's | the file is named once, on the list. A row taken out (`set %one% = %orders[0]%`) and kept by itself is still an order |
| 16a | a `list of payment` whose rows have fields called `type` and `value` (150), `type` a text and `type` an object with a `name`: kept and read back, in the store and in a snapshot | the same rows, each a payment; none is read as the type its own field names |
| 17 | `set %a% = %form.address%`, `%a%` kept: its type is written with the place in the file, `…/createUser.schema.json#/properties/address` (122); the same for a `$defs` name, a folder with `#` in its name, a field with `/` in its name; the file changed so that place is gone | its fields are known; the same; the error names the file and the place |
| 18 | `as %t%`, with `%t%` = `{name: "dict", schema: "/users/createUser.schema.json"}`, sent and set by a step (34, 122); the same dict sent as data in http and in a file | refused, and the file isn't opened; plain data |
| 19 | a request's body that looks like plang's own row, held in `%form%`, and a snapshot read back (123): `{"type": {"name": "number"}, "value": "42"}`; the same with a `schema`; with `"@schema": "data"`; with type `goal` and a goal's place as the value; each also as a field and as a list's row | the same dict as before, each time; the run is resumed, and no goal is loaded for it. The one with `@schema` is refused where it is read, before the snapshot and after it alike (`ReservedKey`, 127), and the run is resumed |
| 20 | the same shapes as a field in somebody else's json (123): an http answer, a request's body, a `.json` file, a `.jsonl` line, an llm's answer. The type `number`, `file`, `url`, `path`, `goal`, `secret`, and a `dict` with a `schema` | a dict with a `type` and a `value`; no file opened, nothing fetched, no permission asked. A plang answer keeps its types, as today |
| 20a | what a program does next with such a field (126, security v4), as a field, as a list's row and three dicts deep: a whole `goal` with steps, `call %form.a%`; `variable` naming the program's own, in a text and in an http body; `file`, `url` and `directory` as `{"path": …}`, sent with http alone and inside `%form%`; `error`, any step that reads it; a `path` outside the app, `if %form.a% is empty` | the call is refused and none of the sent steps ran; the text and the body have what was sent, never the program's variable; what was sent goes out, never the app's file; no step fails; the person isn't asked |
| 20b | plain json in, plang out, read again (126): a body with a field that looks like a row, whole and as a field, unread and after a field of it was read; saved to a `.plang` file and sent to another app as plang. The body comes as an http answer; one that is a file nobody opened is `from-outside`'s (131) | still the dict that was sent, never the type it names, though our own signature is on it now |
| 21 | a kept value whose schema's file the app would have to ask for or fetch: outside the app's folder, or on the web (123). The program has not read it since it started; it has | the missing field's error says that the file hasn't been read, and no permission is asked; known, as any other |
| 22 | a `list of order` whose row stopped being an order by a change nobody checked, kept and read back (123) | that row isn't an order after it either |
| 23 | a value made before the file changed beside one made after (123): `==` on their types; the old one `as` its schema; `%us.address!type% == %is.address!type%`, where a `then` for "US" gives the address its `state`: before the file is read again, after it, and with either of them kept (143) | equal; checked by the new file; true each time |
| 24 | a body that says it is json and isn't, `{"name": `, and one that is good json nested deeper than plang's readers read (141), held in `%form%` and never read, when the run is saved in a snapshot, and the same kept in plang's store (130) | it is saved; after a resume the rest of the run is as it was, and reading `%form.name%` gives the same error as before the snapshot. The value is handed on unread in the test. Sent or saved as plang: the same, and `1, "evil": 2` slips nothing into what is around it (138). Put in a dict that is written as plain json: an error, never a text |
| 25 | json that ends with a line break, and json with spaces before it, never read: an http answer, a request's body, a `.json` file; saved to a `.plang` file, sent as plang, kept in a snapshot and in plang's store (131) | reads back as the value that came in; no `DataHashMismatch` |
| 25a | unread json nested 1 to 70 deep, each depth, arrays and objects, alone, as a field and as a list's row (145): saved to a `.plang` file, sent as plang, kept in a snapshot and in plang's store | reads back as the value that came in, or, past what plang's readers read, with the error it gave before; never `DataHashMismatch` |
| 26 | a file with fields of its own and an `anyOf` of two, one giving `holder` and `card: {number, note}`, the other `iban` (142); one of the first kept and read back, `holder` and `note` not sent: `%x.holder%`, `%x.iban%`, `set %x.card.note% = "a"` and then `is` its file; the same for a file that is only an `anyOf`, and for `address: {street}` in the file with `address: {company}` in the option, `company` not sent: read, and written (146) | empty; stops; written, and still true. Each as before it was kept, `company` too: empty, and written (150) |
| 26a | the first thing done with a kept value is a write inside it (150): `a.q` is a text, and a `then`, an `else`, an `anyOf`'s option or an `allOf` gives it `maxLength` 2: `set %x.a.q% = "long"`, `set %x.rows[0].q% = "long"`, each with no write before it | refused, naming the field, all four, as before it was kept |
| 27 | `payment` is a `bank` of `$defs`, and a `then` gives it `extra` (142); the form kept, `extra` not sent; the same with `%form.payment%` kept by itself | `%form.payment!type%` is `bank`, `is bank` is true, `%form.payment.extra%` is empty |
| 28 | a kept createUser whose file is deleted (142): `is number`, `is list`, `is text`, `is dict` | false, false, false, true: no file is opened for a word of plang's own |
| 29 | a kept value in memory, a field that wasn't sent read, the file changed so that it has no such field, read again (142); 10,000 kept orders, a field not sent read of each | the same answer both times; the file is looked at once, and which parts apply to what the rows stand in is settled once, also when the form itself is asked for a field that wasn't sent, at each of 10,000 turns (150, 151) |
| 30 | bytes a row beside a `list of dict` of the same rows, already read (142, 150): 10,000 orders kept, each with a `shipping` that has fields of its own; 10,000 payments, each a `card` or a `bank`; a list of orders that takes null, with a null in it | two numbers to report, no pin; the null is still there, and a row nobody reads isn't opened to give it its type |
| 31 | random files (112), each type a value of one may have, all the way in (143): its address written, read and opened. Among them a field that two parts of an `allOf` say and the file itself doesn't, a place through a `$ref`, in this file and in another | the same type, with the same fields, as `as` the same file of what the value holds gives (154), never as what was sent; an object by itself, as its own place in the file says; no address that can't be opened. A name that isn't there and one that is empty are told apart |
| 32 | a kept createUser, its file not read yet, given to what expects something else (148): `foreach` and `sort` over it, `add` it to a `list of text`, `as` list, image, path and url, an action's property of each of those types | the same as a createUser that was never kept, answer or error; never a C# error |
| 33 | a list inside a value, never kept and kept (150), in a file with a `then`, an `else` or an `anyOf` that says more of its rows: `add`, `insert`, `remove` of one of two equal rows, `reverse`, `sort`, `set` of a row; a row the file refuses; the same on a list in a plain dict; and with a second run that writes the variable in between | each change is made once; refused, nothing added; both writes land, each once |
| 34 | (put aside, 154: no program can make one today) a value inside a kept one that carries a signature of its own (151): a write in it that a `then` of the whole refuses, and a field only the `then` gives, not sent | the same as in a value never kept, or an error that says why; never taken with nothing said |
| 35 | 10,000 kept orders (152), in bytes and time: gone through once, and twice; `%orders[0].a%` and then `%orders[0].b%`; sorted by a field; written out as json; each beside a kept `list of dict` of the same rows | numbers to report, no pin; no action opens a row more than once |
| 36 | what a `foreach` over kept orders does to `%order%` (`set %order.note% = "x"`, `set %order!seen% = true`), and what `%orders[0]%` says after it (152) | the same as for orders that were never kept |
| 37 | one row kept from a kept list, the list dropped, the row never asked for a field it lacks (153), in bytes held, of 500 and of 2,000 rows: a `list of order`; a list whose file is an array with a `then` of its own; a list inside a form | what is let go is asked of the thing itself, by a weak reference (160): of the first, the list is gone though the row was never asked; of the other two, once the row was asked, and before that no other row that was read is held. The bytes are numbers to report, and nothing is pinned on them |
| 38 | a kept list whose file has a `then` that says more of its rows, no row read yet (152): `add` a row, `set` one, `remove` one; the list added to a plain list, and then `remove` a row in the middle, `reverse`, `sort`; after each, a row nobody has read is asked for a field only the `then` gives, and written what the `then` refuses | empty; refused; each as for a list never kept |
| 39 | a list and a dict whose rows are texts with a rule (`maxLength`, `enum`, `pattern`), numbers with one (`minimum`), plain texts, and a row that is a text or a number by an `anyOf`, kept (158): rows `a`, `5`, `true`, `null`, `{}`, `[1]`, an empty text, one with quotes and a line break, and the text of a record of plang's own, with `type` and `value` and with `@schema` | each reads back as the text that was sent, letter for letter, and of the same type; a row that breaks the rule is refused after it as before |
| 40 | a kept list of whole numbers (158), in a field and by itself: `add` 1.5, a word, 2; the same of a list of a type with another kind | refused, refused, taken, as for a list never kept |
| 41 | a step's `as list of` a type whose rows are made only for a type (163): `duration/iso`, `duration/short`, `size/iec`, `size/si`, `datetime`, `date`, `time`, `guid`, `culture`, `tag`, `number/int`; a row in its form, and one in another (`30s` for iso, a word for a date); read at once, and after the store and a snapshot | the first is that value, of that type with its kind, and the list's type says the kind; the second is refused with the words the same `as` gives one value, at once and after a snapshot. After the store it is the backlog's (a wrong row is kept with no error, older), and no case here |
| 42 | `set %!app.goal.list.setting.visibility% = ["private"]` (166), then the setting written out, its first row, and the whole setting; the first row read with a word that is no visibility; the same in a sub app; and the goals listed with it set | `Private` each time; refused, naming the words it may be (the list and the setting written whole with such a word are the backlog's); the same; only those |
| 43 | a schema whose `if` asks about itself (180): security's file with 1, 2, 5 and 60 levels of data; a field that is a list of the same file, with the `if` beside `items` and with it in the rows (a type that is directly a list of itself is refused in the file, 81 and row 14a, so it asks nothing here); `if`, `then` and `else` all naming the node; two files that name each other through an `if`; `not` in place of `if` | made, or refused by the depth of 64 or the limit on combinations as a problem that `on error` gets; never the end of the process, never "Collection was modified". The value is what the same file without the `if` gives, since that `if` says nothing. And security's tree, a group in whose `items` the `if` asks for another group by its `kind` alone, naming no type (security, 2026-12-26): one level ended the process. Its `if` does say something: a group with a group in it needs what `then` says, one with only leaves doesn't |
| 44 | the random files of 8o and 12z, where any word that holds a schema may name its own file or one that names it back (180), with data 1 to 20 deep | as those rows ask, and each ends within a set time |
| 45 | an `if` inside an `if` (185): `{"n": {k}}`, whose `if` says `n: {y, if: {z: const 2}, then: {w, required w}}`; sent with `y`, `z` and `w`, and with `z` alone | both `z` and `w` stay, as they were sent; the value made again is the same, and answers the `if` the same way |
| 46 | what a file says after its values were checked (185): the file's type written out before, and after a value of each shape in S543 and in the random files; then 50 checks of different values of one file at the same time | the same before and after, letter for letter; each of the 50 answers as it does alone, and never "Collection was modified" |
| 47 | a tree too deep, 55 groups, with and without an `if` (185), handed in as values and as the json text a request brings | refused as too deep, in words that say so, and not "must be an object of fields" |

## Stage 6: the llm

The model is a test's own (no network): it answers what the test says, and keeps what it was asked. Decision 76 is what these rows follow.

| # | Step | Expected |
|---|---|---|
| 1 | `Schema="review.schema.json"`, an answer that fits | `%review%` is a review, `"8"` is 8, a field left out empty, a misspelt one stops |
| 2 | the short form as 18 has it, `list of`, `dict of number` | each made |
| 3 | free words: `{score: "1 to 10", why: "one sentence"}`, a text, `{"name": "text"}`, a json schema's own content read from a file into a variable | sent and not checked, the same characters to the model as today |
| 4 | an answer that doesn't fit, then one that does | asked twice. The second message names each problem by its field, and holds nothing of the first answer |
| 5 | an answer that never fits | asked `Limit.retry` times more, then the `ValidationError`, its problems in `%!error.validation.list%`; `%review%` isn't set |
| 6 | an answer that is no json, with a schema; with `Format=json` alone | asked again, as 4; today's `JsonParseError`, asked once |
| 7 | what the model is sent for a file | the file's content as it was written, its `title`, `description` and `examples` with it |
| 8 | a file that names others (`$ref`, `allOf`), two that name each other | each file's content once, under the name it is called by |
| 9 | what the model is sent for the short form | json schema. Read by the file's own reader it gives the same type, for each type a file has a word for; `binary` and `image` are a string that says it is bytes in base64, and a number's precision is `integer` or `number` (168) |
| 10 | the file is missing, or no schema | the step's error, and the model isn't asked |
| 11 | the file's name from a variable (34, 48) | refused, and the model isn't asked |
| 12 | an answer kept from before (the cache) | the same value as a fresh one, its type with it. The file changed since: asked again. What was kept has no answer's text that reads: asked again (169) |
| 13 | an answer that doesn't fit | never kept in the cache |
| 14 | `OnValidateResponse` beside a schema | asked only when the answer fits; `%response%` is the review, its score a number (169), and with no schema the text it gets today; the two share `Limit.retry` |
| 15 | a query that continues one, with no schema of its own | the one it continues is sent, as today, and checked too |
| 16 | the answer handed straight to a call | the callee gets a review |
| 17 | a tool's parameters | the same as today for each plain type, but a `dict` is an "object" (82; "string" today), and a date or a time says its `format` too (168); a `list of text` says its rows are strings |
| 18 | a schema with a `sensitive` field (stage 7) | the answer's field is a secret; what the model is sent says it's a string, of the format `sensitive`, as a file would (168) |
| 19 | at build: a query with a schema (a file, the short form, `list of`), then a set with no `as`; then run, with a goal after `%!app.type.dict.on.create%`, which a review is one of (171, 175) | the set gets no type (168); `%review%` is a review, and the goal ran once for it |
| 20 | `Format=md` beside a schema's file and beside the short form; beside free words (82) | refused, at the build too, and the model isn't asked; the words are sent, and the answer is text of kind md. Today the schema and the words are dropped unsaid |
| 21 | `Schema=""`, when the step is built and when it runs (101) | no schema: the build doesn't answer json, and the model is asked as with none |
| 22 | a file whose sensitive field has an `enum`; a `const`; a `default`; `examples`; the same in a file it names; `examples` on the whole, which holds the field; a field that is sensitive by `$ref`, with a `const` in an `if` (168, 169); `examples` on a plain field of person's, which employee's file, building on it, says is a secret (170). A `pattern` on it; a `description` | refused, naming the field and nothing of what it holds, and the model isn't asked. The same file in a set is as before. Sent, both |
| 23 | what is a schema (170): `{name: "the person's name", kind: "adult or child"}`; `{name: "the table's name", schema: "its columns", rows: "how many"}`; `{name: "dict", schema: {score: "nmber"}}`; `{name: "dict", kind: "nmber"}`; `{name: "dict", schema: {score: "number"}, title: "x"}`; `{name: "review.schema.json"}` | free words, both, sent and not checked; an error that names `nmber`, both; an error that names `title`; a review, as the bare name; at each error the model isn't asked |
| 24 | `Limit={tool: 1}`, the model asks for a tool again, with a schema and without (168) | an error, `%review%` isn't set; as today, `!Truncated` |
| 25 | `%review!Schema%` with a file, and with free words (168) | `review`; the words |
| 27 | a query that continues one with a schema, with `Format=md` of its own (170) | asked for md, with no schema, and the answer is text of kind md |
| 28 | an llm step with `Schema={name: "list", kind: "number"}`, answered `[1, "x"]` (171) | doesn't fit, the problem names the row, and it is asked again when a retry is left |
| 29 | no `Limit` in the step (172): a schema and an answer that never fits; a validating goal that always says no, with no schema; each with `Limit={retry: 0}`; a `Limit` that names only `token` | asked twice, then the error, both; asked once; twice. Nothing of a retry is on the program's output, and debug has it |
| 30 | `Schema=%review!Schema%` beside `Format=md`; `Format=JSON` beside a schema; `{name: "Dict", schema: {…}}`; a tool with a parameter whose type is a file's, loaded first (173, 177) | refused, the model isn't asked; asked for as json; a schema; the parameter is an `object`, with no `$ref` (176) |
| 31 | an event on `%!app.type.dict.on.create%` (175), in C# and in words: `{score: 5} as review.schema.json`; the same from a text; a dict of numbers; `{score: 5} as dict`. One on `text` and a md text born; one on `number` and an int; one on `item`; one on `type`. The event bound before the first birth, and after it | runs once for each of the first three; not for the fourth, which is a dict already; once, once, once; not for a number's birth; the same both ways |
| 26 | with a schema: an answer that never fits; one that is no json; the tool limit (169) | nothing of the answer is in the error, its `detail` neither |

## Stage 7: a sensitive field

| # | Step | Expected |
|---|---|---|
| 1 | `"password": {"type": "string", "format": "sensitive", "minLength": 12}`, sent | a secret; `write out %form.password%` and `write out %form%` show `****`; used in a step that asks for it, its characters go |
| 2 | sent too short; one that breaks a `pattern`, an `enum`, a `const` | the problem says what it must be, and neither the characters, nor how many came, nor (for `enum` and `const`) what is allowed |
| 3 | a secret in the data, in that field (27) | fits, and is the same secret; its rules look at its characters |
| 4 | a secret in the data, in a text field | the problem now tells the way out: `"format": "sensitive"` |
| 5 | not sent, not required; `required` and not sent; a null | empty; told; as stage 1 |
| 6 | a `default` | filled in, and a secret |
| 7 | `%form%` sent whole (http, a file) | stops, naming `password` (`SecretInside`) |
| 8 | kept and read back (stage 5) | a secret still |
| 9 | `set %form.password% = "short"` | the error as 2, `%form%` as it was |
| 10 | `uniqueItems` on two equal secrets, a list of them and inside rows (66) | the same, so a problem, that shows neither; two different ones fit |
| 11 | the short form, `{name: text, password: sensitive}`; `list of sensitive` | as 1; each row |
| 12 | an `if` or an `anyOf` that asks about a secret's field | answered on its characters, and no problem tells which way it went by showing them |
| 13 | an llm step whose schema has a sensitive field: `%review!RawResponse%`, `%review!Messages%`, debug's response, the kept answer, a query that continues it (168) | none of them shows the secret: each shows the answer with `****` at the field, the rest readable (178). The kept answer gives the field back (169) |
| 14 | the same with an answer that has the key twice; the field under a name the schema lacks; its letters as `\u` (169) | nothing of it shows anywhere |
| 15 | an answer that doesn't fit, or is no json, with a sensitive field in the schema (169) | debug shows `****` whole, and so does the error's detail |
| 16 | the model answers `****` in the sensitive field (178); a form sent with `****` there | taken, both, and the model is asked once; `%review.score%` is used; a step that uses the secret (a file, a hash, `==`) stops with `SecretHidden` |
| 17 | debug on, an answer that is refused and then one that fits (178): with a schema; with a validating goal and no schema | both are shown, each when it comes; a secret in either is masked as in 13 and 15 |

Row 2's last part is new: a file may hold a secret's own value in an `enum` or a `const`, and the message lists what is allowed today.

## Stage 8: the build

The build says no only when it is sure. A stop that is wrong is worse than one left to the run, so the rows that must stay quiet are as many as those that stop.

| # | Goal | Expected |
|---|---|---|
| 1 | a set with a schema, then `write out %form.phnoe%`: a file, the short form, `list of` by its row (`%orders[0].phnoe%`) | stops; the error names the field, the schema and the fields it has |
| 2 | the same in an `if`'s body, in an option, in a text with more in it, in a call's parameter, on the left of a `set` | stops, each |
| 3 | `%form.address.stret%`; `%form.count%`, a dict's own member; `%form.items.count%` | stops; builds; builds |
| 4 | a `foreach` over a `list of order`, the row's field misspelt in its own steps | stops |
| 5 | an llm step with a schema, then `%review.scroe%`; the set after it says no type, so the query is asked (168) | stops |
| 6 | no schema; a goal handed the variable; after a `call`; in an `on error` goal; in an event's goal | builds |
| 7 | `%form%` set again to something else, before; in one side of an `if` only | asks the last one; builds, since either may have run |
| 8 | a field only one part of an `anyOf` or an `if` has (a `dependentRequired` names only what `properties` has, 189) | builds |
| 9 | `"additionalProperties": true`; `dict of number` | a name the file doesn't have builds, since only the data says; any name builds |
| 10 | a field of `allOf`'s file (46) | builds; one neither has stops |
| 11 | a goal that hasn't changed, the file has | isn't built again (3); caught at the run |
| 12 | a step that names a schema's file that isn't there; one that isn't json; one with a mistake in it; one whose `$ref` names a file that isn't there (115) | the build stops, naming the step, the file and what is wrong with it, in the words the run uses |
| 13 | `as %file%`, the name in a variable; a step in a goal nothing calls | builds; stops as in 12 |
| 14 | `set %bills% = %body% as dict of invoice.schema.json`, measured over 20 builds (134); no test, the builder's measure, with the count in its report | the type is the dict with the file as its kind, never the file alone. Lost 4 to 7 of 20 before this stage, and the build says nothing |
| 15 | a built goal with a row whose type is `{name: "review.schema.json"}`, and one of `{name: "list", kind: "review.schema.json"}`; with no value (a tool's parameter), and with one (177) | refused when the goal is read, each: the error names the file and says that a row's type can't be a schema's file |
| 16 | with no schema at all (189): `set %x% = 5`, then a step that may make it a text, then a step whose option takes only a text. What may: `call Load`; `on error call Load`; `foreach %rows%, call Load`; an `if` with the set in its body, on the line and indented; `set %x% = %other%`. And the last three with a schema, then a field the new one has. The two `if`s the other way round too: a text before, the body makes it a number, and the option takes only a text; a createUser before, the body makes it an order, and the step reads a createUser's field | builds, each; today some of them stop a right build |
| 17 | the same with nothing in between that may change it | stops, as today |
| 18 | a goal built before: its set is changed to another schema, and a step below it, whose own words are the same, reads a field the new one lacks (189) | the build stops, naming that step |
| 19 | the words of the error at the run and at the build (189): a schema with 3 fields, one with 60; a plain dict | the 3; 20 and "40 more"; a plain dict's names are never listed |
| 20 | a text whose characters the build can't know (192): `read count.txt, write to %n%`, then an option that takes a number, `%n%`; the same with an option that is a choice; and what an llm or a web request answered | builds, each: "5" is a number when it runs. Not known whether it does today |
| 21 | `set default %x% = 5` (192): `%x%` handed in and not known; known as a text before; then an option that takes only a text | builds, both; a `%x%` known as a list before still stops where no list goes |
| 22 | the writer's request (194): an app with `order.schema.json` in a folder, `createUser.schema.json` in the root, and `line.schema.json` in two folders; an app with none; a file added between two builds; beside them a file in `.build` and in another folder whose name starts with a dot, one that itself starts with a dot, one whose name has a space, a line break, a carriage return, an escape, a letter nobody sees (U+200B, a tag character), or 100 letters; and `pöntun` and `my-order_2`, which are told (222, 226) | one line, `This app's schemas: createUser, line, order`; no line, and the request is as today, letter for letter; the new name is there at the next build; of the last ones only `my-order_2` and `pöntun` are told, and the line stays one line |
| 23 | `if %row% is order` in a goal that names no schema (194), 20 builds, and EachRowIsAnOrder; beside it `if %status% is "order"`, `if %status% is order` and `if %answer% is review`, where the value is a word; one of each in Icelandic. No test, the builder's measure | the first are type checks; the others compare the word. Today the first is `==` |
| 24 | the model's reply in `%!data%` (197): a schema with a sensitive field, the request going through http to a made-up server (a test's saved answers never send one, so they can't show it). An answer that doesn't fit, with `on error` writing `%!data%`; a good answer, with an event after `llm.query` writing it | the made-up secret is nowhere; `%!data%` is what the step before left |
| 25 | `read a.txt`, then a save of `%!data%` to a place outside the app that it has a permission for; the same through a signed http request with `%!data%` as its body (197) | the file, and the body, hold what `a.txt` holds |
| 26 | `read prompt.txt`, then a query whose message is `%!data%`, with `on error, retry 1 time`, the first answer one that doesn't fit and `limit.retry` 0 (197) | the second request says what `prompt.txt` says |
| 27 | an event before `file.save` that calls a goal which writes something out, and a save of `%!data%` after a read (197) | the called goal's first step reads the `%!data%` of the goal it was called from, so what was read (203); the file holds what was read. Seen red: it is empty. Not mended here (199), waits for its own branch |
| 28 | `read prompt.txt`, then a query whose message is `%!data%`, with `on error call Fix`, then a retry, where `Fix` writes something out (199) | the second request says what `prompt.txt` says. Seen red: its message is empty. Skipped with 27 |
| 29 | a field that `properties` declares, and an `anyOf` option that says more of it (212): `%form.pay.card%` read and written, in the codeanalyzer's nine shapes (a const that tells the options apart, under a `then` and the other way round, on rows, two levels down, a `$ref`'d field, `additionalProperties`); beside it a name that no option has | builds, every one, the last too; the run reads the first and stops the last |
| 30 | what the walk knows after `if %country% is "IS", set %vat% = 0.24, else set %vat% = 0.25` on one line (189, 200, 213): `%vat%`, and a variable the step didn't set | `%vat%` isn't known, the other is as before |
| 31 | a field handed on (216), with `%order%` set as a schema's: `foreach %order.items%, write out %item.nme%` on one line; `set %address% = %order.address%`, then `write out %address.stret%`; each beside it with the right name; both again where an `anyOf` option says more of the rows, or of the address, with a name only the option has | the build stops the wrong names, in the words the run has; every other one builds |
| 32 | a name in brackets (216): `%form["a"].phnoe%` beside `%form["a"].b%`, with `additionalProperties` in the file and without; `%form["nope"]%` where the file closes its fields; `%form[%key%].phnoe%`; `%form.items["0"].name%` | stops, as `%form.a.phnoe%` does; builds; stops; builds, since the key isn't known; what the run does |
| 33 | an empty text judged as the real one (217): a loop over a list of texts, with `range from 1 to %item%` in it; `join %digits%, write to %n%`, then `range from 1 to %n%`; `run "nproc", write to %n%`, then the same; beside them a list handed to a number | the first three build; the last still stops |
| 34 | a schema file whose schemas stand in each other 2,000 deep (218): `$ref` to `$ref`; through `items`, `additionalProperties`, `allOf`, `anyOf`, `not`, and `if`/`then`; the same across files; beside them 20 deep; and 2,000 deep through `properties` | refused, naming the file and the place, and `on error` catches it, at the build and in a run; 20 deep reads; through `properties` reads, and a value of it can be made and written |
| 35 | the step `add " world" to %note%` (219), answered with `Value="%note% world"`; with `"%note% friend"`; with `"%other% world"`; the step `set %name% = %first% + " " + %last%` answered with `"%first% %last%"`. And a plang test in words: `set %note% = "hello"`, `add " world" to %note%`, `assert %note% equals "hello world"` | taken; refused, naming the text; refused, naming the variable; taken; passes |
| 36 | a set from what the build can't follow (220): `set %row% = %rows[%i%]%` with `%rows%` known and `%i%` not; with neither known; `set %listed% = %!app.actor.current.task[%task.id%]%`; `set %x% = %rows[9]%` of a list written in the step above with two rows; beside them `set %n% = "abc" as number` | builds, every one, and the variable isn't known after it; the last still stops |
| 37 | a schema that names itself through a field, with 55 `not` or `if`, or 30 `anyOf` or `allOf` (as many as json takes), in each other at each level, and a value 58 deep (221), in a process of its own as row 34; beside it 5 at each level and a value 20 deep | the process never ends. `not`, `if` and `anyOf`: the value is checked, or refused saying it is nested too deep, which `on error` catches, by how much stack the machine has. `allOf` takes it, since those are one schema once read. The small ones are checked as any other |
| 38 | a value too deep to check, by every way a value is checked (225, 227), with security's schema: a field that a part says something of, with a `sensitive` field and `not` in each other. And security's very shape beside it (230): the `then` names `f` as the same node again, wrong at the bottom, as a sweep on the ordinary thread: 34, 44 and 54 `not`, each 30, 45 and 58 deep, and not one is taken, in Debug and in Release (231; `v32/TooDeepPartedWrite.cs` has the shape). The cases on a small stack show that the process doesn't end; they don't guard the hole, since they depend on the build. `set %x.f% = …`, with the part applying and not; a field no part names; a row set and a row added in a list; `as`; a json file read, then `as`; an llm's answer with that `Schema`. Both ways of being too deep: past 64, and out of stack, on a thread with a small stack so it is certain. And `if %deep% is node`, where `%deep%` is a plain value | the step stops each time, saying it is nested too deep, and `on error` catches it; `%x%` is as it was; no secret in the error or in what is shown. The file past 64 stops with the error of reading it. The file out of stack: a value wrong at the bottom is never taken, whichever of the two is told. `is` is false with no error, since nothing is checked |
| 39 | what the refusal costs (229): a schema that names itself through a field in 45 `not`, and a value 58 deep, out of stack; the step alone, in a process of its own as row 37 | refused, allocating under 500 MB: 25 MB today, 8,600 without the line that throws the error anew in `make`'s `Fit`. Bytes and not time, which moves with the load |
| 40 | what the build knows of a field, each seen red with its part of the check off (230): (a) a field only an `if` names, `write out %form.card%`; (b) a wrong name inside brackets, `write out %orders[%form.phnoe%]%`; (c) a field whose own schema is a file, the same one, `%node.next.next.s%`, and a wrong name there, `%node.next.next.other%` (233: a file that a schema names is read with it); (d) a list asked by a name and by a text in brackets, `%form.rows.first%`, `%form.rows["0"]%`; (e) a list's row by number, then a wrong field, `%form.rows[0].nme%`, and with the number as a text, `%form.rows["0"].nme%`, `%form.rows.0.nme%` if a step can write it; (f) the first row's field by its name, in brackets as in dots, where a row has an `address` with a `city`: `%form.rows["address"].city%`, `%form.rows.address.city%`, and `%form.rows["count"]%` (234) | (a), (d), (f) and `s` in (c) build, and the run reads the same in (f) by both; (b), (e) and `other` in (c) are refused, naming `phnoe`, `nme` and `other` with what holds them |


## The plang tests, in words (62)

One test for each thing `start.md` shows the developer, one behaviour in each, every step in words. The seven that exist are rewritten; the rest are new. The names are the test designer's. A step uses the wording it's most naturally said in, so the tests don't all say `as`.

| # | The developer writes | It shows | Stage |
|---|---|---|---|
| P1 | `set %form% = %request% as createUser.schema.json` | each field made its type, a field the file doesn't name left out, `%request%` as it was | 1, rewritten |
| P2 | the plan's own example: `age` 12 and no `email`, `on error` goes through `%!error.validation.list%` with a `foreach` and writes each field and message | both problems, in the plan's words; `%form%` isn't set | 2, rewritten |
| P3 | `write out` a text with `%form.phone%`, and `if variable %form.phone% exists`, not sent | empty; false | 1, rewritten |
| P4 | `write out %form.phnoe%` | stops, naming `phnoe` | 1, rewritten |
| P5 | `set default %form.phone% = "none"`, not sent and sent | written; left alone | 1, rewritten |
| P6 | `if %form% is createUser`, `is dict`; on a plain dict | true, true; false | 1, rewritten |
| P7 | `if %form!type% = "createUser"`, `is "createUser"`, `equals "createUser"`, and `is createUser` without the quotes (52). Only words can say the four apart: formal holds two of them | true, four times | 1 |
| P8 | `validate %data% as createUser.schema.json`, data that fits | `%data%` is a createUser, its `age` a number | 1 |
| P9 | the same with data that doesn't fit, `on error call ShowProblems` | the goal runs and reads what was sent; `%data%` as it was | 1 |
| P10 | said in other words, one of them in Icelandic (44) | the same as P8, each time | 1 |
| P11 | `set %orders% = %rows% as list of order.schema.json`, then a `foreach` over it | each row an order | 1 |
| P11a | the same with a wrong row | told by its place, `[1].count` | 1 |
| P12 | `set %contact% = %request% as {name: text, phone: text}` | the fields made, a missing one empty, a misspelt one stops | 1 |
| P13 | `set %price% = %rates% as dict of number` | `"3"` is 3, a missing name is empty | 1 |
| P14 | an address that wasn't sent: `write out %form.address.street%`, `%form.address.stret%` | empty; stops | 1 |
| P15 | `write out %form%`, and save it to a file and read it | the plain data, nothing about createUser. What was written out is looked at too, not only what was saved | 1 |
| P16 | a file with a `default` | filled in when not sent | 1 |
| P16a | a file with `"additionalProperties": false` | stops, naming the extra field | 1 |
| P16b | a file with `"additionalProperties": true` (69) | a field the file doesn't name is there, as it was sent | 1 |
| P17 | a rule of each kind in one file (`minLength`, `pattern`, `enum`, `minimum`, `format: email`) | each told by its field and what is allowed | 2, rewritten from the one with `adult` |
| P18 | `if %anna% is person`, an employee (46) | true | 2 |
| P18a | `set %p% = %anna% as person.schema.json` (46) | a person's fields only | 2 |
| P19 | a file with `if`/`then`: `pay` is `card`, so `cardNumber` is required | asked for when it applies, not when it doesn't | 2 |
| P20 | a `set` that wants the shape, said in three other ways than the one the LLM is shown (`set %x% = %y% as z.schema.json`, which the other tests use) | the same as P1, each time | 1 |
| P21 | `event.schema.json`: `if %x% is event.schema.json`, `if %x% is event` (73) | true; false | 1 |

The later stages:

| # | The developer writes | It shows | Stage |
|---|---|---|---|
| P22 | `set %form.age% = 12`, and `= 42` | refused, `%form%` as it was; written | 3 |
| P23 | `add %line% to %order.items%`, a right line and a wrong one | added; refused, the order as it was | 3 |
| P24 | `if %user.phone% is empty`, no `phone` and no schema | stops, and the error gives the ways out | 4 |
| P25 | `set default %user.phone% to empty`, then the same `if` | true, green before the stage too: it keeps what works (98) | 4 |
| P26 | `save snapshot, write to %run%` in a goal that has made %form% a createUser, then `resume %run%`; the resumed run writes out `%form!type%` and a field that wasn't sent (98: it asks no `is`, which a goal that doesn't name the schema can't build before stage 8) (91; a marker file ends it, as in `test/plan/snapshot`'s EditedStopPoint) | it is one, and the field is empty | 5 |
| P27 | an llm step with `schema: review.schema.json, write to %review%` | `%review.score%` is a number, and it is a review | 6 |
| P28 | the same with `write to %review% as review.schema.json` (33) | the same | 6 |
| P29 | an llm step with `schema: {sentiment: text, score: number}` | made; a misspelt field stops | 6 |
| P30 | an llm step whose schema is described in words | the answer as today | 6 |
| P31 | a file with `"format": "sensitive"`, `write out` the field and the whole | `****`, twice, green before the stage too: it keeps what works (98) | 7 |
| P32 | the same, sent too short, the problem written out | says what it must be, and nothing of what was sent | 7 |
| P33 | `if %form% is createUser` in a goal that never names the schema, called by one that made %form% (53, 98) | true, and built as `is` | 8 |

An answer that doesn't fit can't be had from a real model on demand, and a goal that must not build isn't a test that runs: stage 6's retries and stage 8 are C#'s. The llm's tests are recorded live by the builder.
