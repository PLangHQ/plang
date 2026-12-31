# v1: signature-bytes, first piece (0f86c3973..ab5c38ab5): PASS

A `variable` from outside never reads ours. Both production files read whole, one mutation, no bench, no full run.

## The rule
Holds. A read of bytes that aren't the build's never resolves a name: a row standing in what holds it stays unread, and every opening of it ends at a wire, which is refused. A plain source opened (`source.cs:306`) answers the unread text, and that is refused one step on.

The reads with no source (`format/item/reader.cs:38`, `type/this.cs:494`, `kind/json/this.cs:201`) do resolve, but only on a conversion the program asks for. No record has a `variable` member, so a sender can't pick one.

## `source is wire` (asked)
No existing owner tells "being opened" from "standing in what holds it": `ITypeReader.Reads` gets the token, not the source, and `Source` carries nothing else that says it. It stays.

## Mutation (reverted)
Every name resolved, as before: the top of a message, a dict entry, a list row, a run's body and somebody else's file go red (5 of 569 `encrypting`). The property row stays green, as a pin: it stops at the hash. `SignedSnapshotTests` 46 green.

## Small, none stops it
1. **One concept, one birth method** (pattern 10). `serializer/Reader.cs:32` makes a `wire.text` itself; `wire/text.cs:10` says only `type.Make` does. That line was already untrue (`type/this.cs:608`). Fix the comment.
2. **Comment.** `serializer/Reader.cs:17` still says a name is "never captured as content to parse later". For bytes that aren't the build's it now is.
3. **Deletion test.** `code/Property.cs:57`, the new error answer, is asked by no test I found: Eve's property row never reaches it. The coder's, if wanted.
4. **Readability.** `code/Property.cs:54` mixes `&&` and `||` without parentheses.

## Seen by reading, not tried
Writing a received message that holds one as json (output, not only send and save) should stop with the same error.

## Minutes
Mutated build and run 2.5. Whole review about 6.
