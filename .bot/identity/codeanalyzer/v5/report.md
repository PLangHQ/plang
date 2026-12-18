# codeanalyzer v5 — identity 87, 89, 90 at 24c1987cf (f4429e279), against 9e9bfb3f2

Decisions: architect `summary.md` 87, 89, 90; plan at a30b442ea. Files read whole: the diff's 25 production files; each touched method in full; callers upstream (`Variable.Get`, `GetAll`, `Role.Identity`, the sign callers).

## Verdict: FAIL — two findings, both with a known small fix. Coder next.

## Numbers
| | coder | mine |
|---|---|---|
| C# sweep | Modules 1510 (1 red), Types 1049, Wire 656, Data 882, Generator 191, Runtime 1518 (1 red) | same: Modules 1 red = baseline `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`; Runtime 1 red = `AFailedUseTests.AVariableWhoseUseFails_IsReadAgainAtItsNextUse`, the 88 test committed red on purpose |
| `plang --test` | — | 324 total, 323 pass, 0 fail, 0 stale, 1 skipped |
| surface golden | — | no golden moved, none changed in the diff |

Bench: see the last section.

## Patterns first
- **11 lazy / first asker loads it** — 89 is the pattern done right: `%MyIdentity%` is asked at its read (`variable/list/this.cs:318-323`), never stored or pushed. Finding 1 is the same pattern missed one place over.
- **12 one answer** — who an actor acts for is one question, answered on the element: `role.Identity(context)` (`role/this.cs:19`), the system's asks the code, the user's none. No `is`/type switch. Finding 2 is where a second small answer (name → which actor) sits outside the element.
- **8 the value answers** — signing asks `System.Identity`, one door. Finding 3 is a type test on what it hands back.

## Findings

### 1. (11, lazy) A ui template's model is prepared by enumerating every variable up front — blocker
`module/ui/code/Fluid.cs:183-186`:
```csharp
foreach (var kvp in action.Context.Variable.GetAll())
    fluidContext.SetValue(kvp.Key, FluidValue.Create(await kvp.Value.Value(), options));
```
**Why-chain**
1. A template can't read `%MyIdentity%` / `%Identity%`: they are not in the model.
2. The model is `GetAll()` (`variable/list/this.cs:398`), which yields held rows and `_system.All`; the asked two are left out (`system/this.cs:85-91`).
3. `GetAll` is sync and an asked variable needs an `await` (`Ask`, `system/this.cs:555`).
4. So the sync shape is the *symptom*. The root is that the render **asks every variable at render start**, `await kvp.Value.Value()` on all of them, whether the template reads them or not. That is eager placement: it materializes every variable on its first *render*, not its first *use*. A file variable no template names is read; one that fails is read to a silent empty. Before 89 it also asked the identity code (a store read) on every render for `%MyIdentity%`. That contradicts Ingi's "variables are only materialized on first use, `.Value()`" (88).
5. Fluid asks a name only when the template reads it: its `options.Undefined` delegate runs for a top-level name the context doesn't hold.

**Root, one line:** the model is filled before the template says what it reads; it should be asked at each name's first read.

**Fix as code** (the delegate's exact signature in Fluid 2.40 — `ValueTask<FluidValue>` or sync — I did not probe; check it first):
```csharp
options.Undefined = async name =>
{
    var variable = await action.Context.Variable.Get(name);
    return variable.Success ? FluidValue.Create(await variable.Value(), options) : null;   // null → Fluid's own undefined
};
// the GetAll loop goes
```
`GetAll` then has no production caller (its callers are tests: `VariablesTests.cs:584,599`, `BirthTests.cs:63,67`, `ContextVariableTests.cs:62`): "no runtime code for tests", remove it with them, or keep it only if a plang member reads it. Add one test: a template `{{ MyIdentity.publicKey }}` renders the key; and one that a variable the template never names is never read (a file variable whose file is gone, template doesn't name it, renders).

### 2. (12, second answer) `Ask` is a name switch beside the held cells — blocker (small)
`variable/list/system/this.cs:557-559`:
```csharp
var actor = Is(name, Reserved.MyIdentity) ? context.App.actor.list.System
    : Is(name, Reserved.Identity) ? context.Actor
    : null;
```
The registry decides, by name, which actor each variable asks; the same two names are listed again in `Names` (`:73-74`) and the held cells' names live in their classes (`now.Called`…), the asked ones in `Reserved`. Adding a third asked variable is three edits in the registry; the variable's own class holds nothing. CLAUDE.md: a type-switch in a registry is misplaced behavior; push it onto the element.

**Fix as code** — each asked variable is a class like `now`, with its name and its one answer:
```csharp
internal abstract class asked
{
    internal abstract string Called { get; }
    internal abstract actor.@this Whose(actor.context.@this context);
    internal async ValueTask<data.@this> Read(actor.context.@this context)
    {
        var answer = await Whose(context).Identity(context);
        return answer.Success ? new data.@this(Called, answer.Peek(), context: context) : context.Error(answer.Error!);
    }
}
internal sealed class myidentity : asked { internal override string Called => "MyIdentity"; internal override actor.@this Whose(actor.context.@this c) => c.App.actor.list.System; }
internal sealed class identity   : asked { internal override string Called => "Identity";   internal override actor.@this Whose(actor.context.@this c) => c.Actor; }
// registry: private static readonly asked[] Asked = [new myidentity(), new identity()];
//   Ask  => Asked.FirstOrDefault(a => Is(name, a.Called))?.Read(context)   (null for any other name)
//   Names => ...Asked.Select(a => a.Called)
```
Answer to "one answer or a fork?": *who an actor acts for* is one answer (the role). The name → actor mapping in `Ask` is a second, name-keyed answer: fork, small.

### 3. (8 / 5 deletion) `Ed25519.Sign` wraps to unwrap, and holds a branch nothing reaches — should fix
`signing/code/Ed25519.cs:24-30`:
```csharp
var signer = action.Identity is { } named ? action.Context.Ok<Identity>(named)
    : await action.Context.App.actor.list.System.Identity(action.Context);
if (signer.Peek() is not Identity identity)
    return signer.Success ? action.Context.Error(new error("Nothing signs: …", "NoIdentity", 404)) : signer;
```
- A named `Identity` is put in a `Data` only to be `Peek()`-opened one line later.
- The `NoIdentity` arm: `System.Identity` is the system role's, which answers the identity code's `Default` — an `Identity` or an error; `action.Identity` is typed `Identity`. A success that holds no identity can't come back. Deletion test: no test names `NoIdentity`/"Nothing signs" (the grep hits are test *names* containing the word); delete the arm, nothing fails.
- Fix: 
```csharp
var signer = action.Identity is { } named ? action.Context.Ok<Identity>(named) : await System.Identity(action.Context);
if (signer.Peek() is not Identity identity) return signer;
```
(or keep the named one out of the Data by branching: `identity = action.Identity ?? …`). One line either way.

### 4. Open, not a finding: nothing can set a request's `%Identity%`
`actor/this.cs:94-105` lost the setter; the doc comment says "a user's is none". 90's decision says `%Identity%` "is set only by a request, its signer". Nothing in `PLang/` sets it now (the only `.Identity =` is `Default.cs:334`, a list). Before this stage the only setters were the two local starts that 90 removes, so no request path ever set it either. So today `%Identity%` is none for everyone. The door a request will use is the next decision: where does a request's signer land (a field on the actor, or a variable the request sets on the user's memory)? Record it so it is not read as done.

### 5. Nit: rebuilt fixture binaries
`PLang.Tests/Shared/Fixtures/dlls/TestProvider.dll` (5632 → 5120 bytes) and `NoCtorProvider.dll` changed. They follow `ISigning.Sign`'s new signature; I did not rebuild them from source. The coder says they are rebuilt; confirm the source for them is in the repo.

## What is clean (explicit)
- Return early: `Ask`, `Get`, `Sign`, `Default` — no body nested in an `if`.
- Creative / glued / verb+noun names in the diff: `Ask` is a verb alone; `Whose` (above) is mine, not the coder's. None found.
- Comments narrating history or tasks in the diff: none ("a local start sets none" etc. say what is).
- The 87 callers: four copies of the lookup (`sign.cs`, `this.Snapshot.cs`, `wire/kind/plang/this.cs`, the setting base) are one place now; `Default` asks as the System itself (`Default.cs:227`), so no caller spells `actor.list.System.Context`.
- 90: `Executor.cs`, `test/list/this.cs` no longer set the User's identity; the plan test `IdentityIsNoneLocally` replaces `IdentityIsMyIdentityLocally`.
- The v4 review's fixes: `Identity.Created` is a plang datetime (no `.Clr`), the rename copies the identity (`Default.cs:132`), the hand reader `serializer/Reader.cs` is gone (the identity reads by its tags): the sweep is green around them.
- 88's test is committed red as the coder said; it is the only new red.
- The role's answer: `role.Identity(context)` is the one answer. `actor.Identity(context) => Role.Identity(context)` is a one-line door the plang-visible `%Identity%` needs; not a middleman finding.

## Bench
(see the bottom of this file once the run ends)
