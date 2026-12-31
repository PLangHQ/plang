# Change of shape: who signed, who closed, who sent (decision 56)

It changes `shape-signature-list.md`; what isn't named here stands. **Built on `encryption-shape`, 13d8322db.** Where the build differs: `Data.Sender` only reads, from `signature.list`; `With` is named `Under`; only the outermost's nonce counts (decision 57); every signature inside an encryption is over the data as it crosses. The points under OPEN are ruled (decisions 56 and 57).

```
%x!signature%            who signed the data: the first
%x!signature.list%       all who signed the data, from it outwards
%x!sender%               whose signature the message or file came in (name for now)
%x!encryption.identity%  who closed it, for a friend's key
```

## The one new member, on `data`

```csharp
/// <summary>The signature the message or file this Data came in was sent under — <c>%x!sender.identity%</c> is who sent it.
/// Null for one made here. It says nothing of who stands behind the data: that is Signature. The read that brought it
/// checked it before it answered; a change to the Data drops it.</summary>
[JsonIgnore, LlmIgnore]
public global::app.type.item.signature.@this? Sender { get; internal set; }
```

- Cleared in `Changed()`, beside `_signature`. Carried by `Copy`, `Carry` and `Take`, as the signature is.
- `!sender` gets the guard `!signature` has (`variable/code/Property.cs`): never answered by a property that came with the message, or a stranger names his own sender. A file and a url answer it from their content, as `!signature`.

## The write (`Encode`)

- **A message, a channel, a `.plang` file**: `identity.Send` puts one of the app's over `Signature`, whatever stands there, with a new nonce and its own time. It opens nothing of a `sign` step's.
- **What stands on the data must still hold where it arrives**, so when there is one, a secret inside stops the write (`SecretInside`), on a channel too. Today my build writes `****` under a signature made over the characters.
- **Plang's own store and a snapshot**: kept, not sent. Written as held: under `Sender` when it lies over what the Data now holds, or under the one signature there is. Else (two or more by `sign` steps, or none) the app's goes on top. So a settings row and a permission keep the bytes they have.

## The read

- The outermost is `Sender`; those under it are `Signature`. When it is the only one, it is both: that is "keeps its first sender's as its own", and it needs no mark on the wire.
- The order of the check stands as built. The outermost has the window and the nonce, one under it only its named end.
- 256 are those on the data; the reader takes one more, the outermost, and refuses the next before anything is hashed.

## Encryption

- `encrypt` always signs, over whatever is there, with the key's contract.
- `Open` checks it, the key's contract and the writer first. Then `Decrypt` takes it off if one lies under it; else it stays as the writer's.
- The opened Data has the `Sender` of the closed one, by itself or by a `decrypt` step.
- Somebody who signed the *closed* value by a `sign` step isn't in the list once it is open: they signed the closed bytes, not the data. (55 had them there.)
- **`%x!encryption.identity%`** for the app's own key or a password: it isn't there, as today. The layer names nobody, so before it opens nobody can say. After it opens, `encrypt`'s own is `!signature` when nobody else signed; when somebody did, who closed it isn't kept. With the app's own key it can only be the app or one it trusts; with a password, anybody who knows it.

## Who asks what

| Place | Asks |
|---|---|
| `verify`, a permission, a setting's row | the first in `Signature`, as built |
| `resume` | `Sender`, and every one in `Signature`, the app's; the first asserts no contract |
| `Secret.Opens` | `Sender`, and every one over the encryption, the app's or trusted, with no contract |
| `XWing.Opens` | neither `Sender` nor the writer the layer names is the app's |
| the cache's key | every one in `Signature`, and `Sender` |

## What goes

- `list`: `_over`, `Over`, `Last`, `Made`, and `Without`'s contract. `Without(identity)` stays for the `sign` step alone.
- `identity.Send`: the contract, the end, the `Expired` at the send. `crypto` `Save`'s taking off of `encrypt`'s old one.

## OPEN

**1. Saving what somebody sent makes it the app's own. (security)**
- Eve caught a snapshot the app had saved, and sends it in. It is read as: signed by the app, sent by Eve. `resume` refuses it.
- A goal saves what came to a `.plang` file. Eve's comes off, the app's goes on. Read again it is signed by the app and sent by the app, and `resume` goes on with it.
- The same for a value the app closed for itself: it opens after such a save.
- It is only for data the app itself had signed. Otherwise Eve's is the data's own, and stays.
- **I suggest**: when the top one on the data is one of the app's and the sender isn't the app, the sender's stays under the new one. It is the one place a send asks whose they are. `resume` and `Secret.Opens` then refuse, since they ask every one.
- The other way: leave it, and a goal that saves what came vouches for it.

**2. The same signed data sent twice to one place is refused the second time. (Ingi, by the architect)**
- `sign %offer%, expires in 1 hour`, then two posts to the same app: the inner signature is the same in both, and names an end, so its nonce counts once (54). The second is `NonceReplay`. A retry after a lost answer is that too.
- Until now the send made it anew. With no end named it isn't so.
- It follows from 54 and 56 together. Is it meant?

**3. A `sign` step on what somebody sent**: `Sender` stays on it in memory, since it is still true. In a row it no longer lies on top, so the app's goes there. A goal that signs what came does vouch for it.
