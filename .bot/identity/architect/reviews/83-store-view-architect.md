# 83: the private key in the Store view — the architect's own read

Written before reading the codeanalyzer's, to compare.

## The chain

1. `TheIdentityThatSigns_WritesNoKey_InAnyView` goes red: it asserts no key in the Store view.
2. Under 83 the key is a `[Store, Sensitive]` member, and the Store view writes it (`View.cs:192-195`, "nothing is hidden from plang's own store"), on purpose: the identity row must hold it.
3. Why did the test assert no key in Store? It pinned 69, the key in no view at all.
4. Why would the Store view matter? Only if a step can make plang write a value in the Store view anywhere but plang's own stores.
5. Can it? From the code, the Store view is written only by:
   - the settings rows: `actor/setting/this.cs:219` → `store/sqlite/this.cs:295`;
   - the goal setup's step rows: `goal/setup/this.cs:135`;
   - the llm response cache: `llm/code/OpenAi.cs:453`;
   - the `.pr` format, the only `Format(Store = true)` (`goal/this.Item.cs:8`, read at `type/kind/this.cs:84`).

   Runtime2 has no db module. The cache module is in memory (`module/cache/Memory.cs`) and writes nothing. A step's own writes (file, output, channel, the serializer module) take Out, or Snapshot (`serializer/Snapshot.cs:12`).

**Root:** nothing to fix in the code. The test's Store case is the wrong expectation under 83. The llm keys (`[Store, Sensitive]` settings) already live by the same rule: the Store view is plang's own store, and a step never writes through it (44).

## The three

- **a, right in substance:** the test asserts the step-facing views (Out, Snapshot, Debug) hold no key, and the Store view holds it, because the identity row needs it. Not "left for later": no step-to-Store path exists.
- **b** adds "the setting's own row" to the locked serializer, for a path no step has.
- **c** makes keyless copies: a second form of the identity, and a pointer that writes differently from what it points at. Not needed.
- **What carries forward:** when a db module comes, a step's store writes in a step's view, never plang's Store view. That is 44 restated, and the place a future branch could break it.

To check against the codeanalyzer: the coder named `set %!cache%`. I found no cache that serializes.
