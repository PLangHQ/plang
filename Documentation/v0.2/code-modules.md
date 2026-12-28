# app.module.code — Pluggable Implementations

> Part of the App architecture notes — index in [`good_to_know.md`](good_to_know.md).

## Libraries Replaces ActionRegistry

`ActionRegistry` was replaced by `app.Module` (flat action registry). The key changes:

- **`app.Module`** — flat registry of all action handlers (module → action → type)
- **Resolution**: `Modules.GetCodeGenerated(module, action, context)` — case-insensitive lookup
- **External DLL loading**: `module.add` action lets PLang code load external DLLs at runtime (`add module mymodule.dll`). `module.remove` unregisters a module.
- **Two registration modes**: `Register(instance)` for shared/stateful handlers, `RegisterType(type)` for per-call instantiation (thread-safe)
- Handler discovery via `Modules.Discover(assembly, namespace)` scans for `[Action]`-attributed types (source generator adds `ICodeGenerated` — handlers don't implement it directly)

---

## %MyIdentity% and %Identity% — answered at the read

Both are system variables with a class each (`type/item/variable/list/system/myidentity.cs`, `identity.cs`), answered by the memory's read door as the identity itself, a new Data each read. Nothing holds a stand-in, so a copy, a `set` or a signature holds the identity, and a new default is seen by the next read.

- `%MyIdentity%` is the System actor's identity: the app's, from the identity rows in its own `.data`.
- `%Identity%` is the asker's actor's identity (`actor.Identity(context)`, its role answering): the System's asks the identity code, a User's is none until a request sets its signer.
- In a string either is the public key. The private key is the identity's `[Store, Sensitive]` member, which no step reaches.

---

## app.module.code — Pluggable Module Implementations

`app.module.code` (`app.module.code.@this`) is a named code-implementation registry — `ConcurrentDictionary<Type, ConcurrentDictionary<string, ICode>>`. Each interface type can have multiple named implementations. First registered becomes default.

Each module:
1. Defines a code interface (e.g., `ICrypto`, `ISigning`) under `app/module/<m>/code/`
2. Ships a default implementation under the same `code/` folder (e.g., `Default.cs`, `Ed25519.cs`)
3. Resolves at runtime via `app.Code.Get<T>(name?)` or `GetOrDefault<T>(fallback)`

PLang developers override by loading a DLL that implements the interface:
```
load code 'my-crypto.dll'
```
→ `code.load` discovers all `ICode` implementations, registers each for its derived interfaces.

**Design decisions:**
- **Type-keyed + name-keyed** — each interface can have multiple named implementations (e.g., "ed25519" and "rsa" both implementing `ISigning`).
- **First-registered-is-default** — no explicit default-setting needed for the common case.
- **Thread-safe** — `ConcurrentDictionary` for both levels. `SetDefault` sets the new default first, then clears old — avoids a window where `Get<T>()` finds no default.
- **No audit trail for replacement** — by design. Implementation swapping is a user-sovereign operation. The security review accepted this.
- **Generic methods delegate to non-generic** — single source of truth for all logic. Non-generic methods use `System.Type` for runtime-resolved types (needed by `code.load` which discovers types via reflection).

**API:**
- `Register<T>(T code)` — registers by name. First for a type becomes default. Returns error if name already taken.
- `Get<T>(name?)` — by name, or returns default if name is null/empty. Returns `Data<T>` with error if not found.
- `GetOrDefault<T>(T fallback)` — returns default implementation or the provided fallback instance.
- `SetDefault<T>(name)` — changes which implementation is the default for type T.
- `Remove<T>(name)` — unregisters by name. Cannot remove the default.
- `List<T>()` / `List()` — lists implementations for a type or all implementations.
- `Has<T>()` — checks if any implementation is registered for type T.
- `ResolveType(typeName)` — maps PLang type names ("signing", "crypto", "identity", "key") to CLR interfaces.

**Code interfaces:**
- `ICode` — base: `Name`, `IsDefault`, `IsBuiltIn`, `Source`
- `IKey : ICode` — `GenerateKeyPair()` → `Data<KeyPair>`
- `ISigning : IKey` — the algorithm's math only: `Sign(bytes, secret)`, `Verify(bytes, signature, identity)`
- `ICrypto : ICode` — `Hash(bytes, algorithm)`, `VerifyHash(bytes, hash, algorithm)`
- `IIdentity : ICode` — the app's identities: get, create, list, rename, archive, set default, export, `Default`

---

## Signing Module — Architecture

`signing.sign` and `signing.verify` attach and check the signature a `Data` carries.

**Signing is the identity's.** Signing needs the private key, which a signature can't hold: `identity.Sign(data, view, expires, contracts, context)` (`module/identity/type/identity.cs`) hashes the Data in the view it is told, builds the signature's fields and bytes, does its key's math, and the signature is born with its bytes on the Data it signs. The `sign` action, `permission.give`, a setting's save and the wire's sign-if-missing all ask the identity. `ISigning` holds only the algorithm.

**A signed Data holds a good signature.** The signature's check is private (`type/item/signature/this.cs`). The read that brings a signature sets it and checks it before it answers: time, data hash, the signer's math and, for one that arrived, its nonce once. A read whose signature fails gives nothing. `verify` then asks only the end and the contracts. A change to a signed Data (value, type or properties) drops its signature.

**A signature that is a value was checked by nobody** (`%signed!signature%`, saved and read back), so `verify` checks it itself (`signature.Check(context)`): the end its signer gave, the hash of the Data under it, and the signer's math. No nonce and no window are asked, since those are an arrival's, so it can be asked again and answers the same. The signature of the Data around it is never what is verified.

**Time and nonce come from the machine**, never `%NowUtc%` or `%GUID%`, which a program can set.

**Nonce replay.** The nonce of an arrival is presented once, with one atomic add to the app's cache, kept until the signature expires. Single-process only.

**Lifetime.** The signer's end, else the signing setting's `expiry` for a message; a file with no end has none. See `docs/modules/signing.md`, "Expiry".

**Contracts.** The signer names them; `verify` asks that the signature asserts the ones given.

---

## ILlm — LLM Implementation in app.module.code

`ILlm` follows the same `ICode` pattern as other module interfaces. Single method: `Task<Data> Query(query action)`. The implementation owns the full lifecycle: config resolution, message formatting, HTTP calls (via the http module), tool execution loop, caching, streaming, validation, and conversation continuity.

**Default implementation:** `OpenAi` (`app/module/llm/code/OpenAi.cs`) — works with any OpenAI-compatible API (configurable endpoint). Registered on `app.Code` during construction. Switchable via `code.setDefault`.

**PLang type name mapping:** `"llm"` / `"illm"` → `ILlm`.

**Config resolution:** the llm module's settings — `%!llm.setting.key%` (sensitive, never shown), `%!llm.setting.endpoint%`, `%!llm.setting.model%` — a saved value wins; when none is saved, the key and endpoint are the environment's (`OPENAI_API_KEY`, `OPENAI_API_ENDPOINT`), the endpoint else OpenAI's, the model `gpt-6-luna`. Both keys are asked the same way (`PLang/app/module/llm/setting/IKey.cs`, the one `Asked`): one held answers at once; none held, the user is asked once, secretly, and the answer is saved on the asking actor's row; with no one to ask the error names both ways to give one (`MissingLlmKey` 401 for `%!llm.setting.key%` / `OPENAI_API_KEY`, `MissingDeciderKey` 401 for `%!llm.decider.setting.key%` / `TYPESAFE_API_KEY`), and the ask's own error rides as its cause. The builder's decider has its own settings (`PLang/app/module/llm/decider.setting.cs`): `%!llm.decider.setting.key%` (env `TYPESAFE_API_KEY`), `%!llm.decider.setting.endpoint%` (env `TYPESAFE_ENDPOINT`, else `https://api.typesafe.ai/v1/systemone`) and `%!llm.decider.setting.model%` (`jev-latest`; `%!llm.setting.model%` is another service's, and never the decider's). `TypeSafe` asks for its key before any request, so a build with no key sends nothing (`code/TypeSafe.cs:26`).

**Tool execution loop:** Each tool is a `goal.call` action the step holds, and each call the LLM asks for starts it with the arguments the LLM gave, in a frame of its own (`OpenAi.cs`, `Call`). A tool's error is sent back to the LLM as tool result text ("Error: ..."), letting the LLM decide how to proceed. `limit.tool` is a hard budget: tool calls are sliced to what is left of it before any runs.

**Conversation continuity:** An answer carries its conversation in its `Messages` property, and its `Schema`; `Conversation={continue: %answer%}` puts those messages before the new ones. The messages are kept as they were before the format instruction was added, so format instructions don't compound across turns.

**Cache:** Persistent, in the app's store (table `LlmCache`). Hash of messages + model + temperature + top-p + token limit + schema + format. Skipped when tools are present. Cached results carry `Cached=true` property.

**Parallel tools:** The tools of one answer are called in order. A plain one runs to its end before the next is called; one whose `goal.call` is `Parallel` answers a task at once and runs on. The results go back in call order.

---

## IHttp — HTTP Implementation in app.module.code

`IHttp` follows the same `ICode` pattern as `ISigning`, `ICrypto`, etc. Registered on `app.Code` during app construction. `Default` (`app/module/http/code/Default.cs`) is the built-in implementation that owns `HttpClient`, config resolution, signing integration, streaming, and response parsing.

Full code-interface roster:
- `ICode` — base: `Name`, `IsDefault`, `IsBuiltIn`, `Source`
- `IKey : ICode`
- `ISigning : IKey`
- `ICrypto : ICode`
- `IIdentity : ICode`
- `IHttp : ICode, IDisposable` — HTTP transport, disposable because it owns `HttpClient`
- `ITemplate : ICode` — template rendering (default: `Fluid` using Liquid syntax)
- `ILlm : ICode` — LLM queries (default: `OpenAi`)
- `IBuilder : ICode` — build-time goal parsing, validation, merge, persistence (default: `Default` under `app/module/builder/code/`)

PLang type name mapping: `"http"` / `"ihttp"` → `IHttp`, `"template"` / `"itemplate"` → `ITemplate`, `"llm"` / `"illm"` → `ILlm`.

---

## IBuilder — Builder Implementation in app.module.code

`IBuilder` follows the same `ICode` pattern as other module interfaces. Owns all build-time logic — action records are thin one-line delegates. The default implementation under `app/module/builder/code/Default.cs` handles goal parsing, `.pr` file merging, action validation, and persistence.

**No per-action BuildingGuard.** Earlier revisions had a static `BuildingGuard(IContext)` called first in every method to gate builder actions on `App.Builder.IsEnabled`. That guard was deliberately removed (commit `4633674c`) — builder actions are callable at runtime as well as build time. The trust boundary is the goal signature: a signed `.pr` may legitimately invoke `builder.goals.save` and rewrite sibling `.pr` files, and the user is sovereign over which signatures to trust. `App.Builder.IsEnabled` is still consulted by the file module's default `IFile` on the read path for snapshot logic, but no per-action guard exists on the write path.
**Goal.Parse() + MergeFrom()**: The builder module adds two key methods to the Goal entity:
- `Goal.Parse(text, path)` — line-by-line parser for `.goal` text format. Produces `List<Goal>` with structural data (Name, Steps with Text/Index/Indent, Visibility, Comments). Supports multi-goal files, `/` and `/* */` comments, `\` escape, continuation lines.
- `Goal.MergeFrom(existing)` — matches steps by `Text`, delegates to `Step.Merge()` for LLM field transfer. Unmatched steps keep empty Actions.

**Step.Merge()**: Copies LLM-derived fields (Actions, Errors, Warnings) from source to target. Structural fields (Text, Index, Indent, LineNumber) are untouched. Only overwrites if source has data. Modifiers travel inside `Actions` — each action carries its own `Modifiers` collection.

**File I/O pattern**: All file operations go through `app.RunAction` with file module actions — consistent with how the LLM module uses `http.request`. No direct `System.IO`.

---

## ISettings → IConfig Rename

`ISettings` was renamed to `IConfig` across all modules. The rationale: "config" better describes what these classes are — configuration with defaults, not mutable settings. Files:

- `app/module/settings/ISettings.cs` → `app/config/IConfig.cs`
- `app/module/settings/ModuleView.cs` → `app/config/ModuleView.cs`
- `app/module/settings/this.cs` → `app/config/this.cs`
- Module `Settings.cs` files → `Config.cs` (archive, signing, http)

`app.Settings` → `app.Config`. `Settings.Apply` writes action properties to the scope chain via reflection.

---

## IConfigure\<T\> — Build-Time Defaults Pattern

`IConfigure<TConfig>` (in `app.modules`) marks a configure action and links it to its `IConfig` class. The builder uses this to reflect on `TConfig` for filling defaults instead of reflecting on the action record itself.

```csharp
[Action("configure", Cacheable = false)]
public partial class configure : IContext, IConfigure<Config> { ... }
```

This separates the configure action's nullable properties (only non-null values are written to the scope chain) from the Config class's non-nullable defaults.

---
