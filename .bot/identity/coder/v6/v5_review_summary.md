# v5 review (codeanalyzer a88381687 FAIL, architect 87a2fdaae)

1. **Pattern 11, blocker.** The ui render filled its Fluid model from `Variable.GetAll()`, opening every variable at render start. A template should ask each name when it reads it.
2. **Pattern 12, blocker.** The system variables had two doors, `this[name]` (held cells) and `Ask` (the two identities), each a name switch. Fix: one class per system variable, one array, one door `Ask`. `Find` stops reaching the system. Each class answers its Data whole, never `Success` then `Peek` then a rebuild.
3. `Ed25519.Sign` wrapped a named Identity in a Data only to Peek it, and its `NoIdentity` arm was unreachable.
4. Nothing sets a request's `%Identity%`: that is for stage 3, not this round.
5. Confirm the rebuilt fixture DLLs come from repo source.
- Nit: `computed.Value` lost its doc line.
- Added in this round: decision 93 ("a variable should only be loaded when needed"). `GetAll` goes, with its tests, and the surface golden is re-pinned.
