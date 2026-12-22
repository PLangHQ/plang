# identity — coder summary

**Version:** v18. Decisions 192, 193, 195, 196 and 197 built, the verb bug in `give permission`, and pins for each
condition of the permission check. v17's summary (181 round 2, 186-191) is in git history (before 56ec85c61).

## What this is
Permissions decide what an app may do outside its own folder. This version closes the ways one could give more than was
asked for, or be asked for as something else than what is kept.

- **192:** an app's stores are in `.data`, the root app's in the user's app data folder; a link in their place is refused.
- **193:** an app at the top of a drive reads `/system/` from the os folder only, and has no `/shortcut/`.
- **The verb bug:** `Verbs=["write, delete"]` gave *execute*: `Enum.Parse` adds up the numbers of several names. Every
  choice of an enum had it.
- **195:** a person is never asked about a path with a wildcard. In a URL only a `*` before the query is one.
- **196:** a person is asked about the address that is judged, signed and kept: `https://trusted.com@evil.com/x` is asked
  for as `https://evil.com/x`.
- **197:** Ingi's yes to `filesystem`'s constructor parameter `store` → `parent` in the pinned core surface. His yes to
  http's `override Relative` is in 196.

## What was done
- 192 (56ec85c61), 193 (2ae10e569), the check's pins (a2048dee2), `named` and `*` pins (5c9f46176).
- The verb bug (9027555c7): `choice/set/member/this.cs` answers one member by name or number; `permission/give.cs` reads
  each verb as a `choice<verb>`. UnknownVerb is gone, ChoiceInvalid answers.
- 195 (a9fad6c6e): `error/PermissionDenied.cs` (`Request`, and the message from birth), `path/Glob.cs` `rest`,
  `path/http/this.cs` `Glob`; the set keeps its members by symbol.
- 197 (6b83b79b2): the re-pin alone.
- 196 (074eef93d): `path/http/this.cs` `Relative`; `permission/code/Default.cs` refuses with `place.Relative(context)`,
  and a store with StoreDenied.
- Security's three (9ccc6a5c4) and `IsUnder` (3640856aa): an IPv6 host in its brackets, a glob's query is the address's
  whole query, `path.Comparison` (as written; a file's as the disk names it).
- 198: a person is only asked about a place they can read. `path.Unasked` says why nobody is asked (a wildcard, or a
  character that isn't seen); `PermissionDenied`'s message and `Request` read it. An IPv6 address with a scope is no URL.
  `TheAppsDatabaseALink_IsRefused` fails after 30 s where it hung: a store not refused as one is asked a permission for,
  which is read from that store. Touched classes only; no full gate since 3640856aa.
- An identity in text is its public key, never its name (aaeddfb47).
- 200 (8f3bd366a): a signature's created, expires, `expired` and nonce, how long a nonce is remembered, and an identity's
  created are the machine's (`DateTimeOffset.UtcNow`, `Guid.NewGuid()`), never `%NowUtc%` or `%GUID%`, which a program can
  set. Tests sign `Earlier(ago)` (`PLang.Tests/Shared/SignatureExtensions.cs`) where they moved the clock.
- 199 (f33d23d33, 2b9c4c71f, built in 14864f290): the question names the path first, then the asking app's folder, each in
  quotes. `path.Full` is a file's place from the top of the disk; `path.IsLegible` says whether a person reads a path's
  text as it is (a `"` isn't), for the path and the folder.
- 201 (e37b6a433): `permission.request` hands the holder's goal the asker's public key alone; it handed the private key.
- Cover (fca6ce942): a quoted text with a `"` and a variable was refused whatever the model answered (`source.Holds`).

From the auditor's v1 (side branch `identity-check`):
- 202 (d1349d372): `check permission` in a step is ok where the gate is, in the app's own folder and the os folder (read,
  run). A path that stands as written is asked about where the gate finds it (`Spot` for a delete, else `Location`); any
  other as it is, never landed, since the gate hands a move's link entry. Pins: `CheckOwnFolderTests`.
- The auditor's 2 (9c3c2f1f2): the refusal no longer points at `give permission`, and an app in a folder that isn't
  legible is told why; a program reads it at `%!error.list[0].message%`.
- 203 (5aacf9cd0): `resume` refuses a snapshot whose signature is past its end, key `Expired`.
- Nits (c82209568, 4676b666b): `Identity.Create` for the public-key identity, one private `Permission(path)` in the
  provider, a refusal's message written once.
- Resume (fcdaa8efb): a restored variable shares its value (`variable/list/this.Snapshot.cs`); `Clone` copied its type and
  all it reaches. The first resume in a process: 59-82 ms, from 3.0 s (the codeanalyzer's v102). `Copy(_context)` stays:
  a row written with its type is read back as the restoring actor's.
- No production code calls `Data.Clone()` now; it is a base virtual, so it stays until Ingi says (the backlog).

205, from side branch `identity-file` (merged): the 5-minute window is for messages. A signature read from a file whose signer named
no end has none.
- `path.Window(setting, context)` (internal virtual) answers: the base the signing setting's window, a file no duration.
  `Decode`'s `origin` rides `Wire.Location` → `json.Reader.Location` → `Arrival`, which asks it once, so the read,
  `verify` and `resume` hear one answer. With no location: the setting's window.
- Such a nonce is added to the cache with no settings (`ICache.TryAddAsync`, `CacheSettings?`): held while the cache lives.
  The entry is made with the app's System context, so it holds nothing of the reader (`ANonceWithNoEnd_LetsItsReaderGo`).
- Pins: `SignedFileTests`, three in `SignedSnapshotTests`, `TryAddAsync_WithNoSettings_IsHeld`.
  `IgnoreNonce_AnExpiredSignature_Fails` is now past its signer's own end; `IgnoreNonce_KeepsTheAppsExpiry` reads a url.

## Code example
```csharp
// refused in the form it is kept under (Key), so that is what a person is asked for and what is signed
return context.Error(new global::app.error.PermissionDenied(place.Relative(context), asked.Value));
```

## Gate
Full gate on 3640856aa: Modules 1736 (1 known red), Types 1091, Wire 688, Data 934, Generator 195, Runtime 1457 (1 red:
`NavigableFactsTests` did not name http's `Relative`; named in the next commit, that class rerun, the gate not repeated),
plang 332: 331 pass, 1 skipped.
200, before it went on top of three architect commits: all six C# suites, the known red alone (Data crashed once in
`Thread.StartCallback`, no plang frame, and ran whole on the rerun; not explained), plang the same.
a4c0d3ef1 (199, 201, Cover): the full gate, the known red alone; plang 332: 331 pass, 1 skipped.
`identity-check`: 48 touched classes and `plang --test` (331 pass, 1 skipped); no full sweep.
a3a33c7c9 (205): the full gate, the known red alone: Modules 1792, Types 1092, Wire 688, Data 938, Generator 195, Runtime
1462; plang 332: 331 pass, 1 skipped. After it only one test was added (`AMessage_WithNoEndAndNoWindow_IsRefused`; its
class rerun, 12 green).

## Next / open
- 205: a packed value (`pack %x%`) saved inside a `.plang` file still expires: unpacking decodes its bytes with no
  location, so 6 minutes later it is `Expired`.
- 205: a read's own `Signature={expiry: …}` says nothing for a file (the teaching offers only `ignore nonce`).
- A step's check on a link outside the app that leads into its folder is refused, where the gate lets a read through it:
  the check can't tell it from a place the gate hands it (202).
- Cover compares a quoted text's characters, not what its quotes mean: `"a\nb"` answered `\\n` passes with no variable in
  it, and a single-quoted text with a `"`, a variable and a backslash is refused (the architect's backlog).
- To come: a step of its own that asks for a whole folder (Ingi).
- An "always" kept for a URL typed in another form is asked for once more; no migration.
- By reading, not changed: `kind/reflection/this.cs:254` and `actor/serializer/Snapshot.cs:20` parse enums loosely
  (the architect's backlog).
- An old root key at `<app data>/plang/setting/data.sqlite` stays on disk as an ordinary file.
- With the architect/Ingi since v17: one member on `data<T>` for the optional-slot form (data is locked); the same hole
  in ~20 other files (`on/error.cs:147-149` among them).
- Known red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root reads a mode-0 file).
