# codeanalyzer v1: error-type-name

Judged `c55d8523b` against `runtime2` (`27b9d542d`). **PASS**, next: tester.

## Findings by pattern

**The value answers** (`Type.Name`): all three messages do. Nothing to fix.

## Checks
- **Production diff:** `goal/list/this.cs`, `type/item/source.cs`, `module/condition/code/Default.cs`, message text only. No key or member changed, nothing added to a public or protected surface, `surface_golden.txt` not in the diff.
- **Test runs** (`./dev.sh test <Class>`, all 0 failed): PrLoadTests 15, GoalReaderTests 3, DefaultEvaluatorTests 72, CompareHandlerTests 5, IfHandlerTests 45, OperatorTests 42, MaterialiseErrorPathTests 6, ReadFailureTests 2, JsonMalformedMaterializeFailedTests 1. No full sweep, plang tests, `.goal` build or bench.
- **Mutation** (announced, reverted): with `GetType().Name` back in `goal/list/this.cs` and `Default.cs`, `APrThatReadsAsAText_IsRefused_NamingItsPlangType` and `AComparisonThatOverflows_NamesEachSidesPlangType` each failed, and only they. Tree clean afterwards.

## The `source.cs` message: the conclusion mostly holds, one reason is wrong
True for everything plang ships:
- `dict/serializer/Reader.cs` and `list/serializer/Reader.cs` answer their own type or a typed null.
- A plain source never holds null (`source.cs:67` refuses it, `format/value/reader.cs:53`), and the wire paths take null out first (`type/this.cs:621`, `schema/make/this.cs:124`, `snapshot/serializer/Reader.cs:46`, object only).
- `dict` is sealed and no `[Kinds]` family.

Wrong: the coder says `list` is no `[Kinds]` family. It is (`type/item/list/this.cs:20`). So a `code.load`ed assembly with a `list` kind that ships a reader has it registered under `("list", kind)` (`module/code/this.Load.cs:24` → `type/list/Registry.cs:409`). If that reader answers something that is no list, this message is what the developer reads. A throwaway C# probe that registered such a reader through `Reader.Register` got:

`failed to read %cfg% as list: it materialized to a non-container (text) — round-trip loss`

So the new word is right there. Only a broken third-party reader reaches it, so I don't fail the branch for the missing test. A test is possible through `app.type.list.Reader.Register`, if the architect wants one. The sentence in `coder/summary.md` should not be taken as true for `list`.

## Older notes (don't fail the branch)
- `type/item/source.cs:133-139`: two `<summary>` blocks stacked on `IsFinal`; the first describes another member (38a888522).
- `type/item/source.cs:5-12, 19-21`: the comments name `Mint` and `Ready`, which I found no member of; lines 19-21 sit stranded above `_format`'s own comment.
