# identity — coder summary

**Version:** v2 (stage 1 of `test/plan/identity/start.md`, after the codeanalyzer's v1 review and Ingi's 77/78)

## What this is

Stage 1 of the identity plan: the Identity answers for itself. It compares by its public key, its private key is no
written member (held in memory, kept in a key row of its own), an actor holds who it acts for (`%Identity%` has no
fallback to the app), `%MyIdentity%` is the System's identity, and the app's identities are a list with the first the
default and the archived ones inside.

## What was done in v2

- **77 — fixed once loaded** (`PLang/app/module/identity/type/identity.cs`): the selected identity (born
  `selected: true` by the System role) holds no actor and no context. It loads once, on its first use through an async
  door (`Key`, `Order`, `Write(IWriter)`, `Get(parent, key)`), asking the identity code's `Default` as the asker's app's
  System; then it is fixed. A sync member read before it loaded throws `InvalidOperationException` (plang broken).
- **A new selection drops it** (`code/Default.cs`): a new default, set default, the default renamed or archived set
  `System.Identity = null`; the next ask answers a new one. Whoever held the old one keeps it.
- **78 — the first identity is the default** (`Default.cs` `Take`): a create on a fresh app, or the make on first use,
  becomes the System's identity, its key kept before its row (review #8), no 'default' beside it.
- **Review #7:** identities compared by their own compare (`At`), never by reference.
- **Review #4:** each system variable's name is a `const Called` in its class; `this[name]` and `Names` read it;
  `Contains` asks `Names` and makes no variable.
- **origin.Identity is async:** the actor origin loads its identity (and its key) in its own app, so a sub app never
  loads its maker's identity in the sub's context. A sub app signs with its maker's key until stage 2, as before the
  branch (the plang test runner's sub apps rely on it).
- **Tests:** three new (set default, the first create, the selected identity's doors); the sub-app tests write the
  identity in four views; the test signer gives each pair its own public key; the report-masking plang tests mask the
  decider's key instead of the removed `privateKey`.

## Still open

- The three changed/new plang goals are unbuilt: no store in the workspace holds the decider's key (checked by row
  name only). Waiting on the architect.

## Code example

```csharp
// identity.cs — one load, through an async door, with the asker's context
internal async ValueTask<error?> Load(context context)
{
    if (!_selected) return null;
    var load = _load ??= From(context);
    var error = await load;
    if (error != null) _load = null;
    return error;
}
```
