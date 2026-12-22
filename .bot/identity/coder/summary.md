# identity — coder summary

**Version:** v17. Decisions 181 (round 2), 185, 186/187 and 188 built, plus the http clients race and a test of the
shipped permission goal. v16's summary (169/178, E/179, 180) is in git history (before 3803ae91e).

## What this is
- **181 round 2:** a type's word (`signing.setting`) was read for every class of options at a type's birth and kept in
  fields on every type; root birth grew ~37 KB. Now the class's facts answer the first asker; birth is back to its
  figure before 181 (~2,190 KB).
- **186 / 187:** the builder and `llm.query` default to `gpt-6-luna`; Temperature has no default and is sent only when a
  step gives one (Luna takes only its own); a query with tools sends `reasoning_effort: none` (Chat Completions takes
  tool calls only with it from GPT-5.4 on).
- **188:** an option a step gives and that doesn't read was taken as left out: a permission "for a week" whose end
  didn't read was signed with no end (for ever). Every such option in signing, permission and identity now fails its
  action with its own error; one left out stays left out.
- **http clients:** the shared http provider filled a plain `Dictionary` of clients with no lock; first requests at
  once corrupted it (the builder's parallel llm recording crash).

## What was done
- 181 round 2 (f4c70e19a): `type/this.cs` `Word => _list != null && ClrType is {} clr ? _list.code[clr].Word : null`;
  `_word`/`_wordRead`/`_worded` gone. Cause of HEAD's remaining ~27 KB not isolated (fields or an ask at birth).
- 186 (3803ae91e): `llm/setting` Model, `query.Temperature` optional, `OpenAi.cs` request/cache key/price row; pins;
  `settings_golden.json` re-pinned. Review (f70c7cbaf): TopP read once like temperature; cache pin; llm.md.
- 188 (db6e3024f): `identity.Sign` (Expires, Contracts), `signing.verify` (Contracts), `permission.give` (Run, Verbs),
  identity provider (Get/Create/Archive options; every Name in f70c7cbaf). Idiom: `slot is { IsInitialized: true } ?
  slot.Use(f) : f(null)` — a left-out optional slot is an empty carrier, not C# null. 12 pins, each red without its fix.
- http (73c2a24bf): `http/code/Default.cs` clients a `ConcurrentDictionary<redirect, Lazy<HttpClient>>`; pin
  `FirstRequestsTests`.
- Permission goal test (be5fe66b4): `HandlePermissionDeniedTests` runs `/system/permission/HandlePermissionDenied`
  from its `.pr` (n / y / a), the user's answers typed a line each on the root System's input, what it shows kept
  from its output, the llm a stub. 189 (5ba73cc09): an answer in words goes to the llm for a length or "no"; an end
  that doesn't read fails the give (DurationParseFailed). 191 (cc2d45236): the user is shown the length and only y
  gives — "no, not for 10 minutes" read as 10m is refused; an input that ends is the ask's ChannelEof, nothing given.
- LlmIntegrationTests answers re-recorded on Luna (22f0fca34).

## Code example
```csharp
// an option given is read whole; one left out stays left out
return expires is { IsInitialized: true } ? await expires.Use(Contracted) : await Contracted(null);
```

## Next / open
- The codeanalyzer reviews 189 and 191; then the tester starts.
- With the architect/Ingi: one member on `data<T>` for the optional-slot form (data is locked); the same hole in ~20
  other files (`on/error.cs:147-149` among them).
- Known red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root reads a mode-0 file).
