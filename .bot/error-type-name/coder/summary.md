# error-type-name: coder

**Version:** v1

**What this is.** Three error messages named a value by its C# class, which for most plang values is `this`. They now say its plang type.

**What was done**
- `PLang/app/goal/list/this.cs:162`: a `.pr` that reads as something other than a goal.
- `PLang/app/module/condition/code/Default.cs:62-63`: a comparison that throws.
- `PLang/app/type/item/source.cs:248`: a dict or list that reads as something else. No test, see below.
- Tests: `PrLoadTests.APrThatReadsAsAText_IsRefused_NamingItsPlangType` and `DefaultEvaluatorTests.AComparisonThatOverflows_NamesEachSidesPlangType`, both seen red first.

**Example**
Before: `read produced this, not a goal`. After: `read produced text, not a goal`.
Before: `'0.5' (this) > '0.25' (this)`. After: `'0.5' (text) > '0.25' (number)`.

**The source.cs message can't be brought out** (from reading the code)
- The dict and list readers answer a dict, a list or a null, or throw, and a throw takes another message.
- They answer the null only for a json `null` token. `type.Read` (`type/this.cs`) turns a null slot into a typed null before a wire is made, `schema.make.Entry` returns null for one, and the snapshot reader makes its app's wire only from an object. A plain source's reader never holds null.
- A loaded assembly registers readers only for choices and for kinds of a `[Kinds]` family; dict and list are neither.
- A test could reach it by registering its own dict reader (`Reader.Register`), but production never does that for a dict.
- If a null ever did get there, its `Type.Name` is the type it was declared, so the message would say `as dict: … non-container (dict)`.

**Tests after the change**, all with 0 failed: PrLoadTests 15, GoalReaderTests 3, DefaultEvaluatorTests 72, CompareHandlerTests 5, IfHandlerTests 45, OperatorTests 42, MaterialiseErrorPathTests 6, ReadFailureTests 2, JsonMalformedMaterializeFailedTests 1. By the task's limits: no full sweep, no `dev.sh full`, no plang tests, no `.goal` build.

**Next:** codeanalyzer.
