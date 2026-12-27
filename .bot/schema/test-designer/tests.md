# schema: stage 1's tests, as seen

C#: `PLang.Tests/Modules/App/Modules/schema/` (`SchemaMakeTests` rows 1-20, `SchemaFieldTests` 21-34, `SchemaNameTests` 35-45, `SchemaFileTests` 46-57, `SchemaStaysTests` 58-60, `SchemaSecretTests` 20a, 20b, 45h, 45k). The method name starts with the row (`S27_…`; `Mine_…` for added ones).
plang: `test/plan/schema/`, 6 goals and `start.goal`. No `.pr` yet: `plang --test` says 6 could not load.

## Now (decisions 26-28), runtime2 merged in with `sensitive` (a2c9b29a6), no schema code

**123 C# tests, 110 red, 13 green.** (`./dev.sh test Schema` says 129: it also runs 6 older tests with "Schema" in the name.)

**What moved with the merge:** one. Row 59's write allocates 4024 bytes a row (was 3896), with no schema code, so the pin is re-measured: read 872, write 4024, rows 3885 against the pin's 3887 (four runs alike). Every other red fails with the same words as before the merge.

**New rows** (`SchemaSecretTests`, and 18a in `SchemaMakeTests`):

| Row | Today |
|---|---|
| 18a | `createUser` red (unknown type); `dict` green: `MaterializeFailed`, the variable as it was |
| 20a | red: unknown type. A problem that says it is a secret (27, corrected) |
| 20b | red: unknown type |
| 45h (2) | red: stays a dict |
| 45k | green, must stay: `set %t% = %password% as text` stops and %t% is not set (27, corrected) |

## Stage 2 (`SchemaRuleTests` 1-6, `SchemaShapeTests` 7-12, `SchemaRefTests` 13-20), on 218e54b27

**After decision 30 (rows 4a, 4b): 118 tests, all red** (of mine 241: 228 red, 13 green). The `"cat.gif"` right case is gone. 4a's "never read" is seen only from outside: the set is refused and neither the error nor the output holds the file's bytes. 4b also asks that the message says `read` (30), and takes `{name: "list", kind: "file"}` as a field too (mine); mine also: a `path` may be a field's type (red: a text today). No stage 1 test has `file`, `url`, `directory` or `image` as a field's type (row 43's file is a schema file).

**After decision 31 (closed list):** of mine 290: 276 red, 14 green. Stage 1 gains rows 44a (10 red) and 44b (9 red, `text` green) in `SchemaClosedListTests`. Stage 2's 4b is now every type of 44a as a `format` at five depths (35) and a file's name for an `image` in the short form; 4a gains a url (mine). `Mine_APath` is gone: `path` is a 44a case. The two `S45h` tests are changed by the coder to `sensitive` (32).

The first run, before 30: **104 tests, all red**, each because a schema type is unknown today, so nothing past the set is shown to work or fail yet. A row about a broken file also asks that the error is not `UnknownType` (without that, a message that only names the file passed today). One plang test: `module/variable/set/ABrokenRuleIsAProblem`.

| Row | Read as (say if it's the other) |
|---|---|
| 1 | the problem's message holds the allowed value (`18`, `Green`, the pattern); for `uniqueItems` nothing is asked of the words. Fields of `items` and `additionalProperties` are `v[1]`, `v.a` |
| 4 | `uuid` makes a `guid`; `email` and `uri` stay `text`; `sensitive` is left to stage 7. `image/gif` is row 4a (decision 30) |
| 14 | the problem is at `b.a.n`, `children[0].children[0].name` |
| 15 | the message holds `$ref` |
| 17, 20 | answered within 10 s; the two states are milliseconds and hours |
| 18 | 60 deep is made and 65 refused, as a `ValidationError`, so the test doesn't hang on how 64 is counted |
| 19 | 100,000 rows within 60 s (the row says so now) |

Added (mine): the words read and not used are taken; a field with no `type` gets it from its words, only `enum` takes any, words of two types are an error; a `default` that breaks its field's rules; an unknown `format`.

## With the coder's part A (bed37b28b)

Of mine 324: 295 red, 29 green. Turned green: 45b, 45e (3), 45f (3), 45g (6), 45h (2), 45j. Turned red: 44b's `text`, and rightly: every short form now stops with "a type has no 'schema'" until part B, where before `schema` was dropped. 45h, read after the coder's change to `sensitive`: still says the row.

## Rows 43a, 45l, 34b (decision 34), on 0a21443ce

Of mine 333: 302 red, 31 green. 43a (2) red. 45l: the dict with the short form's fields is red (the field stays a text: held in a variable, `schema` is still dropped without a word); the file as `kind` of a list and as a field's type red (the step succeeds); the file as a text and as the `name` are green today (an unknown type) and must stay so. "Isn't read" is seen as: the file holds a word no schema has, and the error doesn't name it. 34b (2) red; it waits on decision 35, with 34a.

## Row 45m (`SchemaAsTests`, decision 36), on f8886113b

9 tests: the three images `as text` red (the step succeeds); path, directory and csv table as text, and the three "it isn't that type" stops, green since part A. Of mine 342: 305 red, 37 green. Decision 35 changes no test of mine: none names how a missing field is held.

## Row 45n, and two fixes (3cf655650)

Of mine 347: 310 red, 37 green. 45n is red throughout: `as base64` on an image stops today (before part A it did nothing and said nothing). S49's schema was broken json (one brace too many). S53's app is now a root of its own: a sub app's question goes to the parent every test shares, where no test can answer it.

## Rows 57a and 57b (decision 37), with part B (a) in (c98db475d)

Of mine 349: 250 red, 99 green. 57a green. 57b red: its server's answer has neither length nor date, and the second set only asks HEAD and keeps the old schema. The short-form rows read again: each still red fails because no value is made yet (the field stays what was sent); 44a, 44 and the file-in-a-variable rows of 45l are green. `image` in the short form is "no type a field may have" until stage 2.

## Fixes the coder found, once values are made (not pushed then)

A whole number shows as `number<long>`, so a field's type is asked with `StartsWith("number")`; `list.add` takes `ListName`; `dict of number` shows `dict<number>`, as `list<order>` does (red until the coder's commit). Added (mine, the coder's idea): a file named by a text holding a variable stops and isn't read; green today, as an unknown type. Of mine 350: 251 red, 99 green.

## Rows 45o-45s (decisions 39-41)

45o (`SchemaAsTests`), 45p (`SchemaDepthTests`), 45q (`SchemaNamedTests`), 45r and 45s (`SchemaSaidTests`). 45r: 7 red, `kind` beside a schema already refused. 45s: the unknown word's test goes red with `type.Create`'s refusal taken out. The build one does **not** go red with `Data<T>.IsSelected` answering `T.IsSelected`: the generator's `!Success ||` (same commit) reports a literal that fails either way; no build difference found. The same "30s" case is also in `StrictValidateBuildTests`. Decision 42: the `IsSelected` change goes out again, and the build test is dropped.

## Rows 45t and 45u (decision 43), on the pushed part B (b)

45t (`SchemaChangedTests`): 17 red, `as` takes the changed value unchecked. 45u: the list's null row red, the dict's null green. 45p "set again" no longer asks the same value: the type `%x%` shows and the fields (green). The type's name is part (c), so 45p "made anew" stays red on its name until then, with the fix in.

Stage 3 will refuse 45t's change steps at the write; they'll need another way to an unchecked change then, or go.

## On the coder's fix (2c6e70478), decision 45

45p-45u green, for their reasons (45q stops with "named by the step itself"), but 45p "made anew" (3), which fails only on the schema's name, part (c). 45u: a schema's list field with a null row is a problem; a plain `as list of number` is set, and a wrong row says so when read.

## Stage 2, rows 16a-16d (decision 46, `SchemaBuildsOnTests`)

19 tests, all red: `allOf` and the other words aren't taken yet. Beyond the rows: the nearest default wins, and a named `$defs` built on is one. The two file errors ask the message for the field's name (types that can't both hold) and the other file's name (two that build on each other).

## Stage 3 (`SchemaWriteTests`, rows 1-9), on 8baa5133d

**34 tests, all red**: the file types are unknown today, and in the two short-form ones a write isn't checked.

| Row | Read as |
|---|---|
| "the error" | one `ValidationError`; the field is the path from the value written to (`age`, `items[2].count`, `address.street`) |
| 3 | "to empty" is `Value=null` |
| 4 | the made address holds only `street`; `city` reads empty though required |
| 6 | insert is `list.add(At=)`, set at `list.set`, sort is `list.query(order)` written back; "a new row is checked" after reverse, remove and sort by adding a wrong one |
| 9 | the other variable is `set %y% = %form%`, or a list taken from it |

Added (mine): removing a required field is emptying it; a refused write into an absent address makes none; a list of texts and a whole list written; a condition and `minItems`/`maxItems` aren't asked of a write (12); a short form and `dict of number` check writes too.

## Before the merge (after decisions 18-20), on ca35f0bab

**116 C# tests, 105 red, 11 green** (rows 45g, 45i, 45j added: 45g's six values stay a dict or list today, 45j's `md` succeeds (`yaml` taken out: `as yaml` is an item of kind yaml, and valid), 45i is green: the step stops, "'dict' and 'text' values cannot be compared").

Before those rows: 108, 98 red (row 45f added: `as sensitive` on a dict, a list and a hash succeeds today, all three red for that). Before 45f: 105, 95 red (row 34a added: its four cases stop at the set; run once on a plain dict, `is empty`, `exists` and the default behave as the row says and the write out stops, as E13 does today). Before 34a: 101, 91 red (row 45e added: its three cases are red, the set succeeds today; `as text` on a dict is pinned neither way, decision 21). Green: row 38, row 58 (5), row 59 (2), row 60, row 45d's `{name: "dict", kind: "number"}`.

How the reds fail today:
- a type that is a file (`"createUser.schema.json"`): `Unknown type` at the set, so nothing after the set is shown to work or fail yet;
- the forms that are not refused today (`schema:` is dropped, a list kind on a dict is kept a dict): the row runs on and fails where it looks (rows 15, 20, 33, 35, 42-45c).

No row fails for a reason that isn't its own.

**`as <any type>` on a plain dict succeeds and stays a dict** (no schema): `{name: "list"}`, `{name: "list", kind: "text"}`, `"list"`, `{name: "number"}`, `{name: "text"}`. The same for `[1] as {name: "dict"}`, which stays a list. A bug of its own, older than the branch.

## Findings from the first run (1-4 are ruled, 18-20)

1. **The short form can't be told from a type's own written form.** `Type={name: "text", phone: "text"}` succeeds today and `phone` is dropped: it is read as the type `{name: text}`. The plan's own example `as {name: text, phone: text}` has a field called `name`, and `kind`, `strict`, `template` collide the same way. The tests write it as a quoted string, `Type="{name: text, age: number}"`. What the builder writes needs a decision.
2. **Row 44 could pass without the work.** Today's `Unknown type '{name: txet}'` holds both words. The test also requires that the message doesn't quote the whole list.
3. **The type's name is lowercased:** `Unknown type 'createuser.schema.json'` for `createUser.schema.json`. On Linux the file path must keep its case, and `%form!type%` is `createUser` (row 35).
4. **A type the builder can't mean is accepted today:** `Type={name: "list", kind: "u.schema.json"}` on a dict succeeds, and it stays a dict.
5. `Type="createUser.schema.json"`, `"list<order.schema.json>"` and `"dict<number>"` all get past the formal reader and are refused as types. `"json"`, `"text/md"` and `"image/gif"` as quoted strings are `UnknownType` today; they are written `{name:…, kind:…}` (row 58).
6. "Today" on a plain dict (probed): write out and `"Call %d.phone%"` stop with `VariableNotFound`, `isempty` is true (row 26); `exists` is false and `set default` writes (rows 31, 32); `where phone is empty` with no row holding it is `FieldNotFound` (row 33). Rows 31 and 34 say green, but with a schema they are red like the rest.

## Where I read a row one way (say if it's the other)

| Row | Read as |
|---|---|
| 15 | the field is `[1].id` |
| 18 | "no field" is an empty `field` |
| 20 | the message holds "more" |
| 3 | the message holds "whole number" |
| 24 | the error names the file and `default` |
| 54, 57 | "read once": the file is rewritten with the same size and time, and the old fields are still used |
| 56 | two starts at once are both right; "one read" isn't observed |
| 59 | read 872, write 4024 (3896 before `sensitive`), 3887 per row (two fields), the same over three runs; each may grow by less than 24 |

## Added (mine)

| Behaviour | Test |
|---|---|
| a value of one schema set as another is checked by it | `Mine_ASchemaValueSetAsAnotherSchema_…` |
| the schema stays with a value set to another variable (plain, `as dict`, the same file), put in a dict, or in a list | `Mine_AValueMoved_…` (5) |
| a goal handed the value knows its fields | `Mine_AGoalHandedTheValue_…` |

Not started: the stage 4 list.

## Stage 1 at c22fafd64, and stage 2 row by row

Stage 1: red only 28a (1 of 4), 28b, 45z. Stage 2 has a test for every row; `SchemaWordListTests` fills what rows 1 and 4 asked and no file had (oneOf with none fitting, bool, unknown words, `format: sensitive` and `text/md`). Later rows: 3a, 4a (uri, email) and 19a in the files of rows 3, 4 and 19; 45ab-45ac `SchemaHeldTypeTests`, 28c `SchemaUnsentListTests`, 35a `SchemaTypeWordTests`. 45ac's 10,000 and 45x run in a process of their own (`SchemaFixture.Alone`): one would end the suite, the other measures the process's bytes. Row 17 bounds at 10 seconds (a stall, not a fast answer), where the row says well under a second.
