# sensitive

A secret is used as what it is, or the step stops. It is never used as `****`. The branch is cut from runtime2 d200c5ae4.

**Status, 2026-12-24:** every decision is made. Ingi said yes to the two additions and to one rule for every step that sends or saves. Nobody uses plang yet (Ingi), so this is an ordinary branch with no hurry in it. Tests first.

## Why

```
- ask "Password?" secretly, write to %password%
- verify %password% against %hash%, write to %ok%
```

`%ok%` is true for every password. `hash` and `verify` read a sensitive value the way a log does, so both hash `****`. plang-security ran it: two different passwords give the same hash (`.bot/sensitive/security/v1/result.md`, with the whole table). It is in runtime2 today, in every app that asks for a password `secretly` and hashes it.

The cause under it: **showing and using are asked in one way.** Writing a value for others to see gives `****`, and that same writing is where a value's own bytes come from, and what a comparison has nothing better than.

## The rule

**A step that uses a secret gets its characters, or stops and says why. Only a showing gives `****`.**

A showing is `write out`, a log, debug, an error, a trace. Those stay as they are.

## Stage 0: a stored secret that goes out unread

A value holding a secret, read from plang's own store and written out before anything opened it, shows the real characters (the coder, run on the encoders: in a dict, a dict in a dict and a list, also after the outer value is opened; a bare one until it is opened). The unread bytes are pasted as they stand, whoever the write is for (`type/item/wire/this.cs`, its two `Write`s).

**The rule:** unread bytes are pasted only into a write for the view they were written for. Any other time they are read, and the value writes itself. A received message still goes on byte for byte, so its signature holds. There are three such writes: json, plang's format, and a bare text in formal (`wire/text.cs`).

**The coder checks as it builds:** a value signed for others, kept in the store, read back and sent on, still verifies.

**Which steps reach it** (security, run on runtime2, High: `../security/v1/leak.md`): a secret saved in the terminal's environment setting or the http default headers, read in the next run and not opened, shows its characters in `file.save` (json and plang), an http body (json, and to another app), a saved snapshot and `--debug`. Each is a test, and a callback is probed when it is built.

**Two views are the same only when they are the same object.** The snapshot view is made from the store's class, so asking by class would paste stored bytes into a snapshot.

First of all in this branch, on its own tests, and before 1c: from then on the rows that keep the keys hold secrets. The bench is watched: a step's own literal comes from the `.pr`, which is the store's view, so writing one out now reads it first.

## Stage 1: hash, compare, sign

| | Today | After |
|---|---|---|
| `hash %password%` | the hash of `****` | the hash of its characters, the same as the same text's |
| `verify %password% against %hash%` | true for every password | true for the right one only |
| `hash %form%`, a dict holding a secret, however deep | the hash of a dict with `****` in it | the step stops, and says which field to hash by itself |
| `if %password% == %again%`, both asked secretly, the same answer | false | true |
| `if %password% == "Abc"`, the password `abc` | stops, can't be compared | false: a secret's letters count as written, capital and small apart |
| `contains`, `starts with`, `ends with`, with a secret on either side | false, whatever it holds; true for every password when the text holds `****` | the step stops: a secret answers only whether it is empty and whether it is equal |
| `join %parts%`, `group %users% by password`, `%users[%password%]%`, with a secret | works with `****`: two secrets give the same text, the same group, the same entry | the step stops (34) |
| `sign %text%, contracts [%alice%]`, then `verify` with `[%bob%]` | verified: both are `****` | the step stops (42) |
| `set %t% = %form%, type=text`, a secret inside, then `hash %t%` | `%t%` is still the dict, so its hash is that of a dict with `****` in it | the step stops, as `hash %form%` does (40) |
| a template file with `{{ password }}` in it | a plain text with `****` in it | the same: shows as today, a use stops. A filter or a condition that reads the secret stops the render, and so does a json template with one in it (35) |
| `base64` of a secret, or of a value holding one | the base64 of `****` | the step stops (36) |
| `%passwords%` (a list) `contains %password%` | false for an equal one | true for an equal one |
| `if %password% < "b"` | stops | stops: a secret has no order (two equal ones answer `<=`, as two equal dicts do; left so) |
| `sign %password%`, or a value holding one, in its rows or its properties | a signature that covers `****` | the step stops |
| a signed message whose secret's characters were altered on the way | refused | refused, and pinned: it holds by how the digest reads an unopened value |
| what plang signs itself when it sends a value that shows `****` | covers what is sent | the same: the signature covers what the other side gets |

- An error never says the secret, nor how long it is.
- Two secrets are compared in constant time.
- A hash made before this branch from a secret is the hash of `****`, with quotes, and the plain text `"****"` still matches it (security, run). So `verify` stops when the hash it is given is the mask's own, with or without quotes, in any kind of hash: "this hash was made from a hidden secret, not from the password; set the password again". The hash answers that about itself.
- An old hash of a text or a dict that had `****` inside it (`"%salt%%password%"`) can't be told from any other. The docs say it plainly: every password that was asked for secretly and hashed before this version is set again.

**Plang's own store** signs and checks over the real characters, so a changed secret is refused there (security, by reading: `../security/v1/sign-ruling.md`). The test designer runs it once.

### A secret that was hidden on the way

A message from another app holds its secret as `****`. Read here, that becomes a secret whose characters are the four stars, so two different passwords from two messages would be equal, and hash the same.

**The rule:** a secret whose characters contain the mask was never received (a built text arrives as `Hello Jón, your code is ****`). `hash`, `verify` and `==` with it on either side stop, and the message says what it saw: the value is `****`, which is how a hidden secret looks, so whoever sent it didn't send the real one. `is empty` stays false for it. It writes itself as `****`, as now, so a relayed message is unchanged. It needs no mark on the value: the characters say it, also when it was saved and read back. A real password with four stars in a row is refused the same way.

**What this doesn't close:** a sender that writes plain json sends the text `"****"`, with no type, so here it is an ordinary text. `verify` against its hash stops (above), but two such texts are equal. Only the sender can stop that, and does in stage 2: sending `%form%` with a secret inside stops the step.

Inside something bigger (`hash %msg%`) the hidden secret stops too, whether `%msg%` was opened before or not. So in a write for use, a value received and not yet read is read first to find a secret, and then its own bytes are written, so what `sign` covers is what is sent. That is 1b.

### Parts

- **1a, now:** a secret by itself: `hash`, `verify`, `==`, a list that contains it. Only `sensitive`'s own overrides of members every value has.
- **1a, too:** `%password% contains "x"` stops (an override of a member every value has). A secret on the right side is 1b's.
- **1a, too:** the hidden secret above, by itself.
- **1a, too:** `verify` against the mask's own hash stops (above).
- **1d, after 1a and before 1c:** a text built from a secret is a secret (Ingi's answer on requests, decision 7). Today `hash "%salt%%password%"` hashes the salt and `****`, the same for every password (security, run).
  - It is used whole: `hash`, `verify`, `==` read the salt and the real password together.
  - It shows as today, piece by piece: `write out "Hello %name%, your code is %code%"` prints `Hello Jón, your code is ****`. A showing doesn't change.
  - A text built from something that only holds a secret (`"Got %form%"`) shows as today too, and a use of it stops.
  - A step that takes a text and is given such a secret stops until stage 2 gives it the characters. It never gets `****`.
  - The writer that wrote the text answers it, a text or a secret, through one internal member (33).
- **1c, after 1d:** the keys are secrets. `write out %!llm.setting.key%` prints the llm key today (security, run), because the key is a text whose setting leaves it out when written whole. The llm key, the decider's key and an identity's private key become `sensitive` values (`llm/setting/this.cs:22`, `IKey`, `llm/decider.setting.cs:23`, `identity/type/identity.cs:51`), as app-systems 681 planned. A key saved as a text is read as a secret, and a key asked for secretly is kept as it came (today `set %!llm.setting.key% = %secret%` is refused, "Cannot bind a sensitive to text": the test designer, run). A saved key that is `****` counts as none, so the user is asked again. `ISigning.Sign` keeps taking the private key as a text, which the identity makes at the call: a signer from outside plang (`code.load`) can't read a secret's characters. A text built from a key (`"Bearer %!llm.setting.key%"`) holds `****` from 1c until stage 2, so the branch isn't merged between them. `[Sensitive]` stays on the three, so a setting written whole looks as it does today; removing the attribute touches `View` and is not in this branch.
- **1b, after 1c:** a value that holds a secret, `sign`, and `starts with` / `ends with` / `contains` with a secret in them. Each asks a value for its bytes or its text in the way a log does, so nothing in them can tell a use from a showing. `View.Use` (NEW, Ingi's yes) is that difference: it writes a value as `View.Out` does, but a secret stops the write, and the error names the field ("form.password is a secret, name it by itself"). It never gives the characters: a step that names a secret holds the secret itself, and the secret gives them. No walk and no check of the type anywhere, and a second pass only for a received value not yet read (above).

**What a value's letters are, when a step works with them** (`starts with`, `ends with`, `contains` of a text and a dict, `join`, the field a list is grouped by, an index), is asked through `ToString()`, where a secret says `****`. They ask one internal member of `item` instead: by default what `ToString()` says today, so no other value changes; a secret stops there, and so does a dict or a list that holds one. The new view isn't used for it: a list and a number would be compared by their json, which changes what programs get today.

**`sign`:** a failed result's error data is never written, so no signature covers it and nobody receives it (the coder, by reading). It is out of the table.

## Stage 2: what a step sends

Today a header, a body, a query, a saved file and a text built from a secret (`"Bearer %key%"`) hold `****`. The step succeeds, and the service gets four stars.

**One rule for every step that takes a value out of the program** (Ingi, 2026-12-24: "yes when step defines it", then "ok" to the rest):

| The step | What goes out |
|---|---|
| names the secret: `%key%`, `%form.password%`, `"Bearer %key%"` | the real characters |
| names something with a secret inside: `%form%` | nothing: the step stops and names the field |
| writes it itself in something bigger: `{password: %password%}` | the real characters: the step named it (51) |
| uses a setting that names it: the http default headers, the terminal's environment | the real characters: the setting was written for it (53) |
| only shows it: `write out`, a log, debug, an error, an llm message | `****`, as today |

**An llm message is a showing** (41, Ingi's yes): `****` for a named secret, for one inside `%form%`, in a prompt a template file made and in a tool's answer the llm is given. It never stops for a secret. The message is written in `View.Out`, so the view does it. Two different secrets make the same message, so they may share a cached answer.

The steps: an http request (address, query, headers, body, form), `file.save`, the terminal (parameters, environment, input). The codeanalyzer's table of every such place (37, `../../codeanalyzer/v4/report.md`) adds `file.save` to a url, which follows the same rule. Three more places stop for a secret, named or inside something bigger, and the error says what does take one (45): `archive.pack` of a value, a message or a call's arguments to a window's page, and the link between an app and its parent, a call and its answer both ways. Each is a test.

**What plang keeps about it still shows `****`:** the request kept on the answer (`%response!Url%`, `%response!RequestHeaders%`; `module/http/code/Default.cs:518-524` copies them as plain text today), a process's own text, an error, a trace, and a test's saved llm answers (`X.test.llm.json`, committed with the test, and the lookup must still find its answer).

**The coder reads before it builds:** a named secret sent to another plang app (`application/plang`). It should arrive as a secret with its real characters, and its signature must hold there, but the signature covers `****` today. If that can't be done without changing a locked surface, that one case stops, and the architect is told.

## The surface

On the locked core, all with Ingi's yes: `View.Use` and one internal member on `item`, a value's letters (decision 19), `View.Send`, which a request, a file and a program are written in (decision 51), and `IWriter.Sensitive` takes the secret itself instead of its characters (decision 25). The rest is overrides on `sensitive`, with the surface pin moving with them (decisions 2, 3, 10 and 16), and the type of three members the modules own (decision 11). Anything more on a locked surface goes to the architect first. No type check for a secret outside its own class, and no `ToString()` as a value's characters.

## The order

Stage 0 → 1a → 1d → 1c → 1b → 2, each: red tests (test designer) → coder → codeanalyzer. plang-builder builds the goal tests in `test/plan/sensitive/`. Then security runs its table again → tester → auditor → docs → merge on Ingi's go. No teaching changes. The llm tests run live once before the merge (plang-builder).
