# auditor v1 — sensitive: PASS

Code d6cefe3c5 (head 842f3560d adds only a test fix and codeanalyzer v17). Parent runtime2 d200c5ae4.
Next: docs, then the merge question. Finding 2 should be settled before the merge; it needs no code unless the answer is no.

I found no way a secret leaves that the decisions close.

## Findings, most serious first

### 1. Minor, new: nothing tests that a url error hides the secret — run

`PLang/app/module/http/IAddressed.cs:27` and `PLang/app/module/http/code/Default.cs:250`. With both taken out, the whole
C# sweep stays green, and:

```
http.request(Url="ftp://x.test/?k=%password%")   → InvalidUrlScheme: ... got 'ftp://x.test/?k=<the characters>'
http.request(Url="http://%password%.invalid/")   → HttpError: Name or service not known (<the characters>.invalid:80)
```

As committed both show `****`. `plang --test` was not run on the mutation. Two test rows close it.

### 2. Minor, new: locked core additions with no yes from Ingi that I can find — by reading

- `View.Bare` (`View.cs:39`, decision 45) and the private `View.Whole` (`View.cs:48`). Decision 51 says "A new view
  adds to the locked core", and Ingi's yes is recorded for `Use` (19) and `Send` (51) only.
- `channel.type.stream`: `Sends` and `HoldsSecret` (`channel/type/stream/this.cs:54`, `:57`). `channel` and `stream` are
  locked. No decision names them.

All are internal or private, so the surface golden doesn't see them. For the architect to take to Ingi, or to say why
they need none.

### 3. Note, on your question 1: a new sender that forgets to judge sends `****` with no error — by reading

`View.Judge` answers the data as it is by default (`View.cs:77`), and a stream judges only when `Sends` is set. So:

- a new **format** written in `View.Send` that doesn't judge stops with an error (61): holds;
- a new **sender** that never asks for `View.Send` writes in `View.Out`: the mask goes out, nothing says so.

It fails closed (no leak), but it is the silent wrong value this branch ends. I found no current sender that does it.
Docs should say what a new sender must do.

### 4. Note, older: `.pr` and `application/plang-goal` are written in the store's view, which judges nothing — run

```
file.save(Path="a.pr", Value=%form%)                                   → ok, the file holds "%form%"
http.request(..., Body=%form%, Content={"mime": "application/plang-goal"}) → ok, the server gets "%form%"
```

No secret leaves: the store's view writes the value as the step wrote it. It would write characters if handed a secret
already read out of its variable; no step I ran does that. The step sends a variable's name and answers ok, which is
wrong but not this branch's. Backlog.

### 5. Nit, new: two lines no test misses — run (mutation)

- `View.cs:134` (the `property` check in the scan of unread bytes): sweep green without it. I did not establish whether
  it is needed (a typed row under `property` is also seen by the `type` check).
- `View.cs:234` (an unread option stops): sweep green without it, with a test for an unreadable option present, so
  `:241` most likely already answers it. One of the two can go.

### 6. Nit, new: `View` has two members called `Entry` answering different questions

`View.cs:82` (why a secret in an entry stops a send) and `View.cs:316` (write a list's or dict's entry).

## Your questions

1. **`View.cs`.** Each view is needed: Store and Snapshot are what is kept, Out what is shown, Use what is used, Send
   what goes out, Bare where a secret can't stay one (45), Whole what an arriving signature was made over, Debug the
   dump. The mask is written in one place (`sensitive`). A new write: see 3.
2. **Every send or save.** http (url, headers, body, form, upload, a save to a url), file channel, program input,
   environment, parameters and pipe, window, parent link, archive, llm message, template, hash, sign, settings: each
   judges, stops or masks. Outside: 4.
3. **Locked core.** `item.Letters`, `View.Use`, `View.Send`, `IWriter.Sensitive(secret)` and the two `Plain` overrides
   match 19, 25, 51 and 100. The rest: 2.
4. **Late files.** The `!` write (`variable/code/this.cs`), plain bytes to a file and `set.cs` behave as 94, 98-103 say.
5. **Tests.** 1 and 5.

Also run: `set %x% = %password%` as text, number, bool, binary, base64, path, list, dict, datetime, duration, guid,
url, file and image. Each stops, or (list) holds the secret and shows `****`. None prints or silently converts it.

## Previous reviews

- codeanalyzer (v13-v17): agree. The fix for 103 is one line and pinned (v17).
- tester (v1 and rerun): agree; its mutation table did not include the url error paths (1).
- security (v2, v3): agree. v2 lists errors for a bad url and an unreachable server as held: they do, and are untested.

## Gate at d6cefe3c5, no keys in the environment

- C#: 7,609 tests, 1 red (`ATeachingFileThatCantBeRead...`, known).
- `plang --test`: 346, 345 pass, 0 fail, 1 skipped.
- Not run: the bench, a live llm, a build from words, anything against a real server, the parent's suites.

Mutations (all reverted, tree clean): 6. Red: the terminal pipe (4 tests), the origin-only error on a redirected save
(1). Green: findings 1 (two) and 5 (two). Temporary probe tests were deleted.
