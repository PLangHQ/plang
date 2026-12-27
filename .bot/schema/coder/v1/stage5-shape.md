# Stage 5: the shape

Nothing here is built, and nothing in it was run: it is from reading the code. It builds on `stage5-places.md` and decisions
122 and 123.

No new member on a locked class. The new members are on this branch's own: `schema`, `schema.list`, `schema.file`,
`schema.file.place`, `schema.make`.

## 1. Which object each decision is about

| Decision | Object | How |
|---|---|---|
| Where a type is said | `schema` | its `Place`, given at birth: the file and the place in it |
| Whether two types are one | `schema` | same file and place; for the short form, the same fields |
| What an unopened one may answer | `schema` | its place, its name, a yes for itself. Anything else throws |
| Which file may be opened for a kept type | `schema.list` | one read before, or one the app may read without asking |
| Whether a type's schema is written | the view | `View.Shows` of the member `Schema`, which is `[Store]` already |
| Whether a row names its file | the row type's `schema` | a row of that very type is written without it |
| What a row read back is of | `schema.make` | it puts the list's row type on a row that names none |

## 2. A place is a birth fact

`file.place` has a file and a field as a program writes it (`address.zip`, `rows[]`). It will hold the json pointer instead
(`/properties/address`), and say the program's form from that in its errors, so it is one fact and not two.

`whole` and the reader have the place in hand where they make most schemas. A schema takes it in its constructor, in place of the
path it takes today; `Path` is then the place's file. A type that two fields share is one schema with one place, the first. One made for a single
value (`Said`) has the place of what was written.

- **A value two parts apply to** has the place of the field in the file.
- **`$ref` to a name** has that name's place (`#/$defs/bank`).
- **Written form:** `/users/createUser.schema.json#/properties/address`. `/` and `~` in a name are `~1` and `~0`, as in any
  pointer, and `#` and `%` are `%23` and `%25`. So the last `#` divides, when what stands before it ends in `.schema.json`.
  A folder with `#` in its name works. The one that can't be told apart is a folder whose own name ends in `.schema.json#`; a
  whole file under such a folder is written with a `#` and nothing after it.

## 3. An address

A kept type is read into a `schema` that has a place and nothing else.

- It answers its place, its name, and `Is` with a yes for its own word, path or place.
- `Property`, `Rule`, `All`, `Nullable`, and a `no`, throw a plain C# exception.
- `type.Takes` answers no for it already: a type with a schema is shaped. That sends the write to where it is opened.
- `Open(context)` answers the real one, from `schema.list`. A schema that isn't an address answers itself.

**Opening**, in `schema.list`:
1. A file the app has the right to read without asking (`Standing`, asked of where the path really lands, so a link out of the
   folder is outside): as `Load` does today, read again when it changed.
2. Any other file, if it was read since the app started: the one that was read, with nothing looked at on the disk. Even
   asking whether it changed would need the permission.
3. Else an error: the schema `X` hasn't been read since the app started.
4. The file is gone: the error names it. The place is gone: the error names the file and the place.

## 4. Who opens

| Who | Now | Then |
|---|---|---|
| `dict.Get`, `dict.Field`, `null.Get`, on a miss | `Schema.Unsent` | open, then ask |
| `dict.Set`, `list.Set` (they are `ValueTask`) | `Field`, `Of`, `Is` | open, and the changed value keeps the opened type |
| `schema.make`, for a value it writes into and for what is sent | `Said`, `Field`, `Is` | open both at the start |
| `item.Is(name)` | `Schema.Is` | a yes at once; for a no, open and ask again |
| the error for a name that isn't there, `variable/this.cs:158` | `Property.Count` | open first |

`dict.Set` has to open for itself: in `set %x.address.zip% = 1` the inner write is checked, and the outer one is then put back
with nothing asked, straight into `dict.Set`.

## 5. `type.Is(type)`'s callers

It looks at a schema only when the type asked **for** has one.

| Caller | With an address |
|---|---|
| `variable/set.cs:192, 239, 251` | never: each asks `IsShaped` first and stops there |
| `variable/set.cs:261` | never: `IsShaped` answers before it |
| `list.Add`, `list/this.cs:821` | never: a shaped list goes to `make`, and a list that isn't has no schema to ask for |
| `type.Takes`, `type/this.cs:180` | never: it has said no for a shaped type |
| `item.Is(type)` from `item.Is(name)` | never: the types it finds by a word have no schema |
| `list.Set:520`, `dict.Set:296` | yes: they open their own type and the value's first |
| `make:607`, a default | both from an open file |
| `text`, `bool`, `binary`, `base64`, `Create` with a type | `make` calls them, after it opened what was sent |

So `type.Is(type)` stays as it is and not async. An address that gets there unopened throws, and a test shows it.

## 6. Writing

- `type.Identify` (private) adds `schema` when the writer's view shows that member: the address, or the short form's fields,
  each written as its own type.
- The snapshot's `Record` writes a typed value bare only when it has no schema: one more condition.
- **Rows:** `list.Write` and `dict.Write` hand each row to `Type.Element?.Schema`, which answers it without the schema when it
  is of that very type, and as it is otherwise. No view is asked: no other view writes a schema. A list without one asks
  nothing more than that null.
- An employee in a `list of person` is of another type, so it writes its own address.

## 7. Reading

- `type/serializer/Reader.cs`: a `schema` that is a text gives an address, one that is an object gives the short form, only
  when the reader's view shows the member `Schema` and the source isn't the build's. Everywhere else it is as today.
- `wire.Read`: a value read under a type with a schema takes that type from `schema.make`, and the rows of a list or a dict of
  one type take theirs, when they say none. One pass over the rows when the list is first read, which makes an object for each
  row already. Nothing for a list without a schema. No file is opened.

## 8. A row that isn't its list's type (row 22)

**A shaped list can't hold one.** Every change goes through one private method, `list.Change`, and it takes the schema off the
list. Only three put it back: `make`, which made or checked the row; `list.Set`, when the value `Is` the row's type; and a
removal. A dict is the same through `Put`.

So after a change nobody checked the list has no schema, each row writes its own type, and a plain row is read back as plain.

## 9. What it costs, and what I'd like you to see

- **A list of lists of orders** names the file once in each inner list, since an inner list writes its own type. Taking it off
  there too would need the inner list's kind made anew for each. I'd leave it.
- **Two readings of a changed file** are one type (123). Between them `Is` says yes without comparing fields.
- **A value kept and not opened** holds the address for as long as it lives. Each miss on it asks `schema.list`, which looks
  whether the file changed: one stat for each file it names. A fresh value asks nothing. The value can't change itself, so the
  other way is a cache on the address. I'd leave it until somebody measures it.

## 10. The commits

1. The place as a birth fact, and types equal by place (row 23). Nothing is kept yet.
2. The address: written, read, opened (rows 1 to 7, 13 to 15, 17, 21, S207a).
3. The rows (rows 16 and 22).

Each with its tests red first. A gate for the piece.
