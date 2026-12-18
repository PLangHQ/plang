# 87, 89, 90 at 24c1987cf (f4429e279): the architect's own read

Read before the codeanalyzer's review. The diff against e4d72721d, the touched methods whole.

## Pattern 12, one question, one answer

1. **Two doors for one question, "what does this system name hold?"** `variable/list/system/this.cs`: `this[name]` (sync, the held cells) and NEW `Ask(name, context)` (async, the two identities), each a name switch. The memory's `Get` asks one, then the other (`variable/list/this.cs:318-323`). It's my own sketch's shape, which Ingi saw. Its visible cost is the coder's OPEN 1: `GetAll`/`All` are sync, so they no longer list the two identities, and a ui template built from `GetAll` can't read them. The fix is one door, `Ask`, for every system name, held cells included; `Find` stops reaching `_system`. `Peek(name)` (sync, the `!data` diagnostic, never awaited) then answers nothing for a system name. To weigh against the codeanalyzer's pick.

## Data flows

2. `Ask` opens the answer to rebuild it: `asked.Success ? new data(name, asked.Peek(), context) : context.Error(asked.Error!)` (`system/this.cs:61-62`). The answer is passed on whole or copied under its name through the existing door (`Copy(name, context)`, as `Settle` does, `data/this.cs:151`), never cracked into `Success` + `Peek` + `Error`.

## Pattern 11, lazy

3. `module/ui/code/Fluid.cs:183` builds a template's model by enumerating every variable up front (`GetAll()`). That is the root of OPEN 1, not `GetAll`'s sync shape: a template should ask each name at its first read. Fluid 2.40 has `TemplateContext.Undefined`, a delegate called with the name of a value the template uses and the model doesn't hold (`Fluid.xml:648`, `TemplateOptions.UndefinedDelegate`; its async shape to verify). So the memory's `Get` answers each name the template reads, when it reads it. Fluid.cs isn't touched by the branch, but 89 is what breaks it, so it is the branch's.

## Pattern 2, decided at birth

4. The actor's identity is now only its role's answer (`actor/this.cs:126-127`); a User's is always none (`role/user.cs`). That holds for 90. But "a request: whoever signed it" (8) needs a place to hold the signer, and nothing can set one now (the coder removed `AnActorWithAnIdentity_ActsForIt_…`). No request path set it before this commit (only `Executor.cs:46` and `test/list/this.cs:187`), so nothing breaks today. Stage 3's web door decides it: a request's actor is born holding its signer (pattern 2), not set afterwards. To add to stage 3 in the plan.

## Smaller

5. `computed.cs:33`: the revert dropped `Value`'s doc line. A one-liner back.
6. `role/system.cs` asks `code.Default(context)` with the asker's context (a User's for `%MyIdentity%` read by a User). Access follows the app (19), and the tests pass; noted, not a finding.

## What holds

- `Self`, the two cells, the local copy: gone, by grep. `IIdentity.Default` is asked only by `role/system.cs` (and the identity code's own `Get`).
- 87: the signer works out who signs once (`Ed25519.cs:26`); `sign.cs`, `this.Snapshot.cs` and the wire only say what to sign.
- The coder's numbers equal 9e9bfb3f2 apart from 88's red-by-design test.

## Compared with the codeanalyzer's v5 (a88381687): FAIL, 2 blockers

| Its finding | Mine | Ruling |
|---|---|---|
| 1 (pattern 11) Fluid fills the model from `GetAll` and opens every variable at render start | my 3, the same root | agree: `TemplateContext.Undefined`/`TemplateOptions.Undefined` asks each name the template reads; its signature in 2.40 to check first. `GetAll` is then left with only test callers, and it is on the locked surface (`surface_golden.txt:2985`): its removal is Ingi's |
| 2 (pattern 12) `Ask` is a name switch beside the held cells; fix an `asked` class per variable, one array | my 1, two doors for one question | both: every system variable is its own class answering its read in the asker's context, a new Data each read, one array, one door (`Ask`); `Find` no longer reaches `_system` (its only sync caller, `Peek`, asks `!data` alone, `app/this.cs:135`). The held cells go: they computed at each read anyway |
| 3 `Ed25519.cs:24-30` wraps a named Identity in a Data to `Peek` it a line later; the `NoIdentity` arm unreachable | missed | agree |
| 4 nothing sets a request's `%Identity%` | my 4 | agree: stage 3 |
| 5 the rebuilt fixture DLLs: built from repo source? | missed | agree, the coder confirms |
| missed | my 2: `Ask` opens the answer to rebuild it | folds into 2: each class answers a Data whole |
| missed | my 5: `computed.cs` lost its doc line | a nit, with the rest |

## The coder's fixes at 5d29d503a: my read (the codeanalyzer on hold)

- 1 done another way: Fluid's undefined delegate drops member access (`{{ user.name }}` rendered the dict), so the memory is the template's model (`Fluid.cs`, `Memory : ObjectValueBase`), asked per name as read. Good.
- 2 done: one array of system variables, one door `Ask`, each class its own `Read`. Good.
- Mine, small: `Memory.GetValueAsync` lets a NotFound read pass as a value (`Status.IsNotFound: false`), so a file variable whose file is gone renders empty instead of failing the render; "there but unreadable fails" should hold for NotFound too, unless NotFound means the variable isn't there (already caught by `IsInitialized`).
- Mine, small: `myidentity.Read` copies then stamps `Name` (late stamp); the `Copy(name, context)` door exists (`data/this.cs:151`).
- The coder's OPEN 1: Fluid's `variable.Value()` on the stored Data is one more of 88's hops; stage 8 covers it.

## v6, the codeanalyzer (5d29d503a): PASS, nits

Agrees on 1, 2, 3, 93; the DLLs the coder already compared (same members and IL, build IDs differ). Its nits: `Memory` sits between `Item`'s doc comment and `Item` (`Fluid.cs:295-307`); the class `variable` shadows its own namespace. Its watch: a Data per `%Now%` read, a closure per `Ask`: the bench decides, run when the load falls below 3. It missed my two (NotFound passing as a value in `Memory`, the late `Name` stamp in `myidentity`); both go to the coder with its nits.
