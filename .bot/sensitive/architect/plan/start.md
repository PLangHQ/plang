# sensitive

A secret is used as what it is, or the step stops. It is never used as `****`. The branch is cut from runtime2 d200c5ae4.

**Status, 2026-12-24:** the rulings are made (the architect's, security is delegated to the architect). What a request sends waits for Ingi (stage 2). Tests first.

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

## Stage 1: hash, compare, sign

| | Today | After |
|---|---|---|
| `hash %password%` | the hash of `****` | the hash of its characters, the same as the same text's |
| `verify %password% against %hash%` | true for every password | true for the right one only |
| `hash %form%`, a dict holding a secret, however deep | the hash of a dict with `****` in it | the step stops, and says which field to hash by itself |
| `if %password% == %again%`, both asked secretly, the same answer | false | true |
| `if %password% == "Abc"`, the password `abc` | stops, can't be compared | false: a secret's letters count as written, capital and small apart |
| `contains`, `starts with`, `ends with`, with a secret on either side | false, whatever it holds; true for every password when the text holds `****` | the step stops: a secret answers only whether it is empty and whether it is equal |
| `%passwords%` (a list) `contains %password%` | false for an equal one | true for an equal one |
| `if %password% < "b"` | stops | stops: a secret has no order (two equal ones answer `<=`, as two equal dicts do; left so) |
| `sign %password%`, or a value holding one, in its rows, its properties or a failed result's error data | a signature that covers `****` | the step stops |
| a signed message whose secret's characters were altered on the way | refused | refused, and pinned: it holds by how the digest reads an unopened value |
| what plang signs itself when it sends a value that shows `****` | covers what is sent | the same: the signature covers what the other side gets |

- An error never says the secret, nor how long it is.
- Two secrets are compared in constant time.
- A hash made before this branch from a secret is the hash of `****`. It stops verifying, which is right, and the password has to be set again. The docs say so.

**Plang's own store** signs and checks over the real characters, so a changed secret is refused there (security, by reading: `../security/v1/sign-ruling.md`). The test designer runs it once.

### Two parts

- **1a, now:** a secret by itself: `hash`, `verify`, `==`, a list that contains it. Only `sensitive`'s own overrides of members every value has.
- **1b, waits for Ingi:** a value that holds a secret, `sign`, and `contains` / `starts with` / `ends with`. Each asks a value for its bytes or its text in the way a log does, so nothing in them can tell a use from a showing. What is missing is that difference: a way to write a value for use, the same as for others to see, but where a secret stops the write. It is one more `View`, and the serializer is locked, so it is Ingi's. It needs no walk, no second pass and no check of the type anywhere.

## Stage 2: what a step sends (waits for Ingi)

Today a header, a body, a query, a saved file and a text built from a secret (`"Bearer %key%"`) hold `****`. The step succeeds, and the service gets four stars. Security's wish and mine: a step that names the secret sends its characters, and a text built from one is a secret itself, so it is used whole and shown as `****`. Nothing is built here until he has said.

## The surface

1a adds nothing: overrides on `sensitive` only, and the surface pin moves with them (decisions 2 and 3). 1b waits for the one addition above. No type check for a secret outside its own class, and no `ToString()` as a value's characters.

## The order

Test designer (red tests from the table above and security's) → coder → codeanalyzer → security runs its table again → tester → auditor → docs → merge on Ingi's go. No teaching changes, so no builder step, but for the llm tests' one live run before the merge (plang-builder).
