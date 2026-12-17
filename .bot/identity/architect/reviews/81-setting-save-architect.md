# 81: a failed first save, and the coder's Setting.Save proposal — the architect's own read

Written before reading the codeanalyzer's, to compare.

## The chain, from the code

1. The next ask finds the unsaved identity: `Get<T>()` serves the instance built at this version (`actor/setting/this.cs:366-381`), and Default wrote into that instance. The coder is right.
2. Default writes into it (`Default.cs:348-355`, `:204`) against `Get`'s contract, "read-only; a caller that changes one changes its Copy" (`:329-334`). It did so before this branch, for every identity change. Right.
3. A failed save leaves it served: `Save` returns at `:219-220`, before `Rows()` and `Move()`, so the version stays and `_built` keeps the written instance. Right.
4. Why must the rows in memory show the made identity during the save? Because the save's signing asks "who is this app?" (the wire, `wire/kind/plang/this.cs:43-46`, signs every Data that crosses with the app's identity, and after 81 that is the identity code's answer), and on a first run the app's identity is the one being saved.
5. Why does the first identity row's signing ask a global answer at all? Because the write side asks someone other than the row's own setting. The read side already asks the setting: `IsOwn` is a virtual on the setting (`type/item/setting/this.cs:131`), and the identity setting answers it from its own rows (`identity/setting/this.cs:28-33`). Nothing asks the setting who signs it.

**Root:** the first identity row's signer can't exist until that row is saved, and the save asks the global answer for it, when the row's own setting holds it. Not "the settings have nowhere for being-saved-now": that is what the signing would need only because it asks the wrong one.

## A, B, and a third

- **A** (Save commits the row to memory and moves the version before `Store.Set`, puts the old row back on failure) gives every setting save a pending state that readers see, and a put-back that can undo a concurrent save made in between. That is machinery in every save for one setting's need.
- **B** is the patch-around.
- **C, at the root:** the setting answers who signs its row, the mirror of `IsOwn`. The base answers the app's identity (the identity code); the identity setting answers its own first identity, in hand on the copy being saved. `Save` signs the row with that answer before `Store.Set`, so the wire's sign-if-missing finds it signed and skips. Default changes a Copy (Get's contract kept, the boy scout fix both A and C need). A failed save changes nothing in memory, so nothing is put back, and no reader ever sees a pending row.
- C's cost: one internal virtual on the setting, beside `IsOwn`; and `Save` signs its own row, where CLAUDE.md says the wire signs ("owners do not sign at egress"). Save is the setting's owner writing its own row with the signer the row names, not a generic egress; still, that is the point to put to Ingi.
