# kept-values v3 — a kept file is its value (decisions 5 to 17)

| Part | Where |
|---|---|
| A file or a url is opened as its record begins, and written as the value it opens to, with that value's type. The writer holds what was opened until the record ends; the program's Data is left as it was. A dump and a paused run keep the reference | `PLang/app/type/item/wire/kind/plang/writer.cs`; `View.Content` and its three overrides are gone |
| A template is opened in the Data's own context, so the store fills it in with the program's variables | same |
| An opened csv is a `table` with no kind, written `{"headers": […], "rows": [{…}]}` in plang's format | `PLang/app/type/table/this.cs`, `table/serializer/Plang.cs`, `csv.cs` |
| A signature that is a value reads back as one. Nobody checked it, so the Data it is over holds no signature: `verify` answers `NoSignature` | `PLang/app/type/item/signature/serializer/Reader.cs` |
| Two signatures are equal when the claims, the bytes and the digest of the Data under each are | `signature/this.cs`, `Order` |

New classes, both internal: `table.serializer.Plang`, `signature.serializer.Reader`. No new member; two overrides, pinned under 15 and 16.

No test that was there before v3 was changed. `KeptFileTests` has 141 cases.

## Known, left

- A template whose text differs at each read (`%numbers.random%`) is signed as one text and written as another, so its read answers `DataHashMismatch` (backlog).
- What is read from a `.plang` file is a `file` until something opens it (a member, `==`, `if`). Setting it, writing it out or putting it in a text doesn't.
- Two images with the same bytes are never equal (backlog).
- After switching between branches, one test (`PickOptionTests`) was red twice on the binaries of the first build and green after the next build, with no code changed.
