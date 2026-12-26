# schema v4: the rest of stage 1, and stage 2 part 1

**Verdict: NEEDS WORK.** Stage 1's two holes are taken (decision 57, not yet in). Stage 2 part 1: a `uri` takes a
trailing newline. Reviewed: b84178151 (c), 950220cc3 (d), c22fafd64 (47), 989654a40 (48, 49), 266bbcac3 (50),
babc6ea24 (51), 4204810e4 (part 1). Probes were throwaway C# tests with no key, deleted after.

## Stage 1

### 1. A type held in a variable gets round the closed list (major, taken: 57)
`%t% = {name: "dict", kind: {name: "path"}}`, then `set %x% = {k: "hidden"} as %t%`: `%x.k%` is the path `/hidden`.
`type.Create` (266bbcac3) builds `dict.kind.element` with any element; `type/serializer/Reader.cs` and `schema/field`
both ask `field.Takes`. With `variable`, `file`, `goal`, `url`, or a value that doesn't fit a `path`, the walk dies on
`KeyNotFoundException` in `field.Must`.

### 2. A nested kind overflows the stack (taken: 57)
A variable's type nested 10,000 deep (a loop of `set %t% = {name: "list", kind: %t%}`) ends the process. 3,000 is
taken. A json file is stopped earlier by its reader's depth.

### 3. A list action on a list field that wasn't sent (open)
`list.count`, `first`, `join`, `contains` on it, or on a nullable one holding null, say `'tags' is a list, not a list`.
`%form.tags% is empty` is true and `list.add` works. `%form.tags.count%` and `%form.nick.length%` say the variable holds
nothing.

### Holds
- (c), (d), 47, 48, 49: unsent fields through twenty steps; a named type saved and read back; a word from a variable
  never searches the disk, also through `list.any`; NaN and no end are refused by a schema, not by a plain number.
- A field read costs the same bytes as before the branch (`variable.exists %x.a%` 2,632 B both). A `set` costs 16 B more
  with or without a field, so that is `set`'s own.

## Stage 2 part 1

### 4. `format: uri` takes a trailing newline (open)
`"https://example.com/a\n"` is taken. `Uri.IsWellFormedUriString` passes it. A uri has no whitespace or control
character: refuse them first (`text/rule/format.cs`, `uri.Fits`).

### 5. For the schema's author, not defects
- `uri` takes `javascript:alert(1)` and `file:///etc/passwd`, as json schema does.
- `email` takes `"a b"@example.com`, `jon@localhost`, and an address a megabyte long (RFC 5321 allows 254). Line
  breaks, tabs, a name around it, two addresses and comments are refused.

### 6. `make.Made`'s shape (the architect asked)
It asks by name what the type should answer: `image` (made of bytes or base64, never a path), the rule whose word is
`format` (only a text is admitted), and whether a number can be written. The first two are one question, "what may this
be made of", and the rule list can answer it: a rule asked before the making (`Admits(item)`, true by default) covers
`format` and an image without a locked member, with the image's as a rule the reader puts on an image's schema. That
does not cover `{schema: {v: "image"}}` written in a step, which has no rules today. `type.Schema?.Rule.Any(...)` also
runs LINQ for every leaf value.

### 7. Cost of rules, Release, 10,000 rows of 5 texts, nothing wrong

| Fields' rules | bytes a field | total |
|---|---|---|
| none | 664 | 32,397 KB |
| `minLength` | 880 | 42,944 KB |
| `pattern` | 816 | 39,819 KB |
| both | 880 | 42,944 KB |

The first rule costs about 150 to 220 B a field; a second adds little or nothing. Times (150 to 230 ms) are within the
noise at load 17.

### `same.cs` and `number.Exact`
Two unread file references with the same content are caught by `uniqueItems`, and `const` matches one: no way found for
an unread value to be compared unread. Large integers against a decimal compare without throwing.

## Birth, the last question
Release, one root app after another in a fresh process, three runs each, parent a9fe0e380 against 4204810e4.

| KB | parent | branch |
|---|---|---|
| 1st birth | 7,121 / 7,143 / 7,121 | 7,185 / 6,817 / 7,190 |
| 2nd birth | 2,098 / 2,084 / 2,097 | 2,100 / 2,089 / 2,105 |
| median 201-600 | 2,053 / 1,980 / 1,985 | 2,024 / 1,997 / 2,122 |

The first birth is typically about 65 KB more, once per process. The second is +5 KB; later medians swing by about
80 KB run to run, so they show nothing finer. The part not told (~25 KB of the bench's +40) does not appear after the
first birth here. The bench's own reading of +40 (its median of births 2 to 101) is not reproduced by this harness, and
I don't know why.

## Sweep
4204810e4: Modules 95 red of 3732 (rows of later parts, the known `ATeachingFileThatCantBeRead`); five suites green.
Red that was green before: `S201_OneOf_WithNoneThatFits_IsAProblem`, a later part's row.

Not done: no mutation on part 1's rules; no bench on 4204810e4.
