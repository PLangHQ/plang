## architect — encryption, stage 1 — 2026-12-30
**Target:** /CLAUDE.md, "No name is accepted from outside"
**Why:** its last sentences say the code doesn't hold this for an identity yet. From stage 1 on it does. And "they are shown the public key" reads as if the permission's question were wrong, where Ingi settled that it names the app by its folder (`identity` 199, 2026-12-22): I read it that way myself and had it changed, against his decision.
**Proposed change:** in place of "Where a person is asked to trust somebody, they are shown the public key." write:

```
Where a person is asked to trust somebody, they are shown the public key; an app that asks for a permission is shown by the folder it is in, which it can't make up (never by a name it chose, nor by its bare key, which tells a person little).
```

and in place of the sentences from "The code does not yet hold this for an identity" to the end write:

```
An identity's and an encryption key's `Name` is `[Store]`, never `[Out]`: kept in the app's own store, and in nothing a step sends or saves to a file.
```

## architect — encryption, decision 42 — 2026-12-30
**Target:** /CLAUDE.md, "OBP Shape Smells", the list of patterns under "Patterns before smells"
**Why:** `Documentation/v0.2/obp-patterns.md` has a new pattern, 13. I proposed a new type for `save`'s encryption option where the setting class was the answer, and Ingi asked that the pattern be noted down so that it isn't made again.
**Proposed change:** add to the end of the list in the parentheses, after "one question, one answer, on the element":

```
; another module's options are its setting class
```

## architect — encryption 60 — 2026-12-30
**Target:** /CLAUDE.md
**Why:** Ingi decided that what is about a value (`!`) stays in the app, so the wire shape named there is no longer right.
**Proposed change:** in "Data is not enveloped", in place of `Data IS the wire shape — {name, type, value, properties, signature}`:

```
Data IS the wire shape: `{type, value, property}`, inside its signatures. What is on the value (`%x.note%`, `property`) is signed and sent. What is about it (`%x!note%`, `properties`) stays in the app: written and read only in plang's own store, a saved run and a value closed with the app's own key; anywhere else a `properties` field is skipped, never believed.
```
