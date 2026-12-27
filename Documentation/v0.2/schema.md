# Schema

For someone writing a step. A schema says which fields data has and what each may hold.

## The step

```plang
- set %form% = %request% as createUser.schema.json
```

`createUser.schema.json` is a json schema file, found from the goal's folder as every file a step names:

```json
{
  "type": "object",
  "properties": {
    "name":  { "type": "string", "minLength": 1 },
    "email": { "type": "string", "format": "email" },
    "phone": { "type": "string" },
    "age":   { "type": "integer", "minimum": 18 }
  },
  "required": ["name", "email"]
}
```

Each field is made its type (`"42"` becomes 42), then the rules are checked. `%request%` is left as it was.

| Step | What happens |
|---|---|
| `set %form% = %request% as createUser.schema.json` | `%form%` is a createUser |
| the same, with `age` 12 and no `email` | one error: `it isn't a createUser: age must be at least 18; email is required`, and `%form%` is not set |
| `write out %form.phone%`, not sent | empty |
| `write out %form.phnoe%` | an error: a createUser has no `phnoe` |
| `if variable %form.phone% exists`, not sent | false |
| `set default %form.phone% = "none"`, not sent | written |
| the data has a field the file doesn't name | left out; kept as sent with `"additionalProperties": true`; an error with `false` |
| `set %form.age% = 12` | the same error as above, `%form%` unchanged |
| `add %line% to %order.items%` | the line is checked before it is added |
| `if %form% is createUser`, `if %form% is dict` | true, true |
| `if %form!type% = "createUser"` | true |
| `validate %data% as createUser.schema.json` | `%data%` becomes a createUser, or the step stops and `%data%` stays as it was |
| `set %orders% = %rows% as list of order.schema.json` | each row is an order |
| `set %contact% = %request% as {name: text, phone: text}` | the short form: fields and types, no file |
| `set %price% = %rates% as dict of number` | any name, each value a number; a missing name is empty |
| `write out %form%`, a saved file, an http body | the plain data, nothing about createUser |

The wording of a step is free: `make sure %first% is a valid createUser.schema.json`, `check that %second% fits createUser.schema.json` and `staðfestu að %gögn% passi við createUser.schema.json` are the same step. The builder's model reads what the step means; no code looks for a word in the step's text.

The behaviour on this page is what the plang tests in `test/plan/schema/` run; its `start.goal` lists them.

## When data doesn't fit

There is one error for all the problems, `ValidationError` (400). Each problem is a `field` (`items[2].count`), a `rule` (the schema's word) and a `message`.

```plang
Start
- set %request% = {name: "Jon", age: 12}
- set %form% = %request% as createUser.schema.json, on error call WriteProblems

WriteProblems
- foreach %!error.validation.list%, call WriteProblem item=%problem%

WriteProblem
- write out "%problem.field% %problem.message%"
```

It writes `email is required` and `age must be at least 18`.

- No problem says what was sent: it could be a password.
- All problems come at once, 100 at most, and the message then says there are more.
- A value that can't be read (an http answer whose json is broken) is the read's own error, not a problem of the schema, and the variable is as it was.
- A value nested deeper than 64, or too deep to check, stops with `ValidationError`. A json file nested deeper than 64 is an error of reading the file.

## A missing field

A field the schema has and the data doesn't is **empty**. A field neither has is an **error**, `VariableNotFound`, in every step. The same holds for data with no schema: see [variables](../../doc/variables.md#a-field-that-is-not-there).

`default` in the file fills a field that wasn't sent. The field is then there like any other: it exists, it is written out, and `required` is satisfied. Inside an address that wasn't sent, nothing is filled: `%order.address.street%` is empty and `%order.address.stret%` is an error.

A field that a `then` or an `else` names is empty when it isn't there, whichever side applied. A field of an `anyOf` option that wasn't taken stops the step.

On a list only a number is a row, in dots and in brackets. Any other name is the list's own (`count`), then the first row's field.

## Later writes

`set %form.age% = 42` and `add %line% to %order.items%` check what is written, the field or the row, by its own type. A required field can't be emptied, and a field the file doesn't have is refused.

The rules about the whole (`if`, `anyOf`, `dependentRequired`, the counts) are checked when the whole is made, not at each write: two fields that depend on each other could not otherwise be set one after the other. `validate %form% as createUser.schema.json` checks the whole again. A change that nobody checked never keeps the schema.

## The words a file may use

| About | Words |
|---|---|
| any value | `type`, `format`, `default`, `enum`, `const`, `allOf`, `anyOf`, `oneOf`, `not`, `if`/`then`/`else` |
| text | `minLength`, `maxLength`, `pattern` |
| number | `minimum`, `maximum`, `exclusiveMinimum`, `exclusiveMaximum`, `multipleOf` |
| list | `items`, `minItems`, `maxItems`, `uniqueItems` |
| dict | `properties`, `required`, `additionalProperties`, `dependentRequired`, `minProperties`, `maxProperties` |
| parts | `$ref`, `$defs` |
| read and not used | `$schema`, `$id`, `$comment`, `title`, `description`, `examples`, `deprecated`, `readOnly`, `writeOnly` |

Every other word is refused, naming the word and where it stands.

- **No `type` given:** the words say it (`minLength` a text, `properties` an object). With only words for any value (`enum`, `const`), the field takes any value.
- **`integer`** is a whole number as large as `long` holds. `42.0` is one, `42.5` isn't.
- **A text field** takes a text, a number or true/false. A dict or a list sent there is a problem, and so is a secret unless the file says `"format": "sensitive"`.
- **`enum`, `const`, `uniqueItems`** compare letters as written, capital and small apart.
- **`format`** takes `date-time`, `date`, `time`, `duration`, `uuid`, `email`, `uri`, `sensitive`, and a content type (`image/gif`, `text/md`); no other word. An image's text is the image itself, in base64, never a file's name: data that is sent never names something for the app to open. A `uri` stays a text.
- **`anyOf`, `oneOf`** become the first type in the list that the value fits, so the strictest goes first. `oneOf` works as `anyOf`: a value that fits two is not an error. "A text or empty" is `"type": ["string", "null"]`. `not` only refuses.
- **`$ref`** is a file, from the schema's own folder, or `#/$defs/line`. A web address is refused: reading a schema never makes a request.

A schema builds on another with `allOf` and `$ref`. An employee has a person's fields and rules and its own, `if %anna% is person` is true, and `set %p% = %anna% as person.schema.json` makes a person with a person's fields only.

```json
{ "type": "object", "allOf": [ { "$ref": "person.schema.json" } ], "properties": { "salary": { "type": "integer" } } }
```

The short form takes `text`, `number`, `bool`, `date`, `datetime`, `time`, `duration`, `guid`, `binary`, `image`, `sensitive`, `list of` one of these, fields of its own (`{address: {street: text}}`) or a schema file (`{address: address.schema.json}`). None of its fields is required.

## What you have to know, since nothing stops it

- **Any scheme is a `uri`**, `javascript:` and `file:` too. For a web address only, the file says `"pattern": "^https?://"`. It matters when the address ends up in a link on a page.
- **An `anyOf` or `oneOf` whose options say nothing that tells them apart** (no `required`, no `const`): the first that fits is taken. A later write can make an earlier option fit, and a value that was kept may then be of another option than before. Give each option a `const` or a `required`.
- **An object that is kept by itself**, taken out of a form, knows what the file says at its place and nothing of the form it came from. When it is written into one again, that one asks.

## Names

A schema goes by its file name without `.schema.json`: `%form!type%` is `createUser`. `is createUser` answers yes for a value of any `createUser.schema.json`. A word the step wrote is looked for in what the app has read, then in the goal's folder, then anywhere in the app; a word from a variable is never looked for on disk. No such file is an `UnknownType` error.

A file may be named as one of plang's own types (`event.schema.json`). The word alone stays plang's: `is event` asks for plang's own event and is **false** for a value of your file, with no error. Say `is event.schema.json`, which is also what `%x!type%` says.

## An llm step

```plang
- ask llm, system: "Review what the user says about a book", user: "I loved it, the best I read this year", schema: review.schema.json, write to %review%
- ask llm, system: "Judge the sentiment", user: "I loved it", schema: {sentiment: text, score: number}, write to %answer%
- ask llm, system: "Judge the sentiment", user: "I loved it", schema: {sentiment: "one word, positive or negative"}, write to %answer%
```

The first two are checked: the answer is made that type. The third describes its field in free words, which are sent to the model and not checked. `write to %review% as review.schema.json` means the same as `schema: review.schema.json`.

An answer that doesn't fit is asked for again, the model told what is wrong, as often as the query's `Limit.retry` allows (1). After that the step stops with `ValidationError`, and nothing is set.

**The file is sent to the model whole**, with its descriptions and comments, so a secret written in a sentence there goes with it. A file with a `default`, `const`, `enum` or `examples` on a field that can be sensitive, or on anything that holds one, stops the step before the model is asked. A test that asks the llm keeps the request and the reply in a committed file, so a test of a schema with a secret uses made-up input.

When the builder builds, its model is told the names of the app's schema files (names made of letters, digits, `-`, `_` and `.`), never what is in them.

## A sensitive field

`"format": "sensitive"` makes the field a secret: shown, it is `****`, and a step sends it only when it names it ([secrets](../../doc/secrets.md)). In an llm's answer the text shows `****` for it. The secret is whole in three places, on purpose: an event after `http.request` sees the raw reply; a secret the model puts in a tool's argument is that goal's parameter like any other; and one that you write into a message yourself is plain.

## Kept and sent

`write out`, a file and an http request get the plain data. Plang's own store and a snapshot write the type with its schema's file, so a createUser resumed is still one. Reading it back checks nothing and doesn't open the file until something is asked that only the file can answer, such as a field that isn't there. It opens a file it has read before, or one the app may read without asking; otherwise the step stops with `SchemaUnread`. Data from somebody else never brings a schema, and json that looks like plang's form is plain data. An answer in plang's own format (`application/plang`) does bring the types of its values; it is only taken when the request was signed.

## The file, and the build

The name ends in `.schema.json`. The file is read with the program's own permission. A file that a step names, as in `as createUser.schema.json`, and that is missing (`NotFound`) or is no schema plang can use (`SchemaInvalid`), stops the build at its step, and at run time it is the step's error. The error names the word and the place, and nothing else of what is in the file.

The build also stops on a field the schema doesn't have, where it can follow the variable through the goal. It is left to the run for data with no schema, a goal handed the variable, the steps after a `call`, and a field only some options of an `anyOf` have.

## In the code

A schema is one more fact of a type, beside its kind: `{name: dict, schema: createUser}`, so a createUser is a dict. `PLang/app/type/schema/` holds the schema, its reader and the app's list of them; `PLang/app/type/rule/` is what every rule is, and each rule is a class under the type it is about (`type/item/text/rule/`, `number/rule/`, `list/rule/`, `dict/rule/`). Every value is made in `type.Make`, so every value is checked there.
