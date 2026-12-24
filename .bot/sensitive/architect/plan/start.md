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
| `if %password% contains "123"`, `starts with` | false, whatever it holds | asked of its characters |
| `%passwords%` (a list) `contains %password%` | false for an equal one | true for an equal one |
| `if %password% < "b"` | stops | stops: a secret has no order |
| `sign %password%`, or a value holding one | a signature that covers `****` | the step stops |
| what plang signs itself when it sends a value that shows `****` | covers what is sent | the same: the signature covers what the other side gets |

- An error never says the secret, nor how long it is.
- Two secrets are compared in constant time.
- A hash made before this branch from a secret is the hash of `****`. It stops verifying, which is right, and the password has to be set again. The docs say so.

**To find out, by running:** a signed value holding a secret, saved in plang's own store and read back. By security's reading it may refuse to read. If the secret in the store can be changed and the signature still passes, that is this branch's too.

## Stage 2: what a step sends (waits for Ingi)

Today a header, a body, a query, a saved file and a text built from a secret (`"Bearer %key%"`) hold `****`. The step succeeds, and the service gets four stars. Security's wish and mine: a step that names the secret sends its characters, and a text built from one is a secret itself, so it is used whole and shown as `****`. Nothing is built here until he has said.

## The surface

No new view, no new writer member, nothing public on a locked type. `sensitive` answers for itself through the members every value already has. If that turns out not to be enough, stop and tell the architect.

## The order

Test designer (red tests from the table above and security's) → coder → codeanalyzer → security runs its table again → tester → auditor → docs → merge on Ingi's go. No teaching changes, so no builder step, but for the llm tests' one live run before the merge (plang-builder).
