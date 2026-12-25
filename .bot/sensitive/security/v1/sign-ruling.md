# The sign ruling (decision 4): no way through found

Probed on runtime2's code (d200c5ae4), made-up values.

## Plang's own store: no way through (by reading, not run against the store)

- The store's signers sign in `View.Store`, where the digest covers the characters: a saved setting (`actor/setting/this.cs:268`), `permission.give` (`give.cs:67`), and the encode's sign-if-missing, which signs in the view it writes.
- A signature made in `View.Out` over `****`, over real characters in the store, is checked in `View.Store`: it mismatches and the read is refused. It fails closed.

## A received message: holds, but only because the value is unparsed when checked (run, on `.plang` files)

A signed file with `"****"` replaced by other characters is refused (`DataHashMismatch`): the secret signed bare, inside a list, and inside a dict. The digest pastes an unparsed slice's bytes (`type/item/wire/this.cs:80-83`). A sensitive value that is parsed before the check writes `****` into the `View.Out` digest, and any characters would pass. I found no such path in those three shapes; a network receive was not run.

**Pin it:** "a signed message whose secret's characters were altered is refused", for a bare value and a nested one. It holds today by how the digest happens to read, and the coder's work is on this type.

## For the coder: `sign` must look in properties too

`set %doc!pin% = %secret%`, then sign `%doc%`: the digest covers properties, and the secret is written `"properties":{"pin":"****"}`, with no type (run). "Is or holds a secret" has to include properties (and a failed result's error data).

## For my re-run (by reading, not probed)

An unparsed slice is pasted whatever the view. A secret read from plang's store (which keeps characters) and sent on unopened would go out with its characters. I'll try it with the callback and snapshot sinks.
