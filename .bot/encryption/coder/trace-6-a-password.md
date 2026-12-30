# Trace 6: stage 4, with a password

Read at 548b342c0 (decision 37 as fixed with v14). Marked **run**: throwaway tests here and a small program outside the repo, all deleted or in scratch. The rest is reading. No production code.

## What doesn't hold in 37

**1. On a machine with no ICU, NFC is not done, and nothing says so. (run)**
The same program, with ICU 70 and with `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` (what .NET's small container images set):

| Password | With ICU | Without |
|---|---|---|
| `ð`, `á` as one character | as typed | the same |
| `a` + U+0301 | `C3A1` | `61CC81` |
| `o` + U+0308 | `C3B6` | `6FCC88` |
| Hangul in parts | `ED959C` | as typed |
| two marks on one letter, in either order | one and the same | two that differ |
| Å (the angstrom sign) | `C385` | `E284AB` |
| half of a pair | throws `ArgumentException` | goes through, and becomes U+FFFD |

So a file closed there with `a` + U+0301 never opens elsewhere. `IsNormalized` is no help to ask. What tells is whether `a` + U+0301 becomes `á`.
I suggest: a machine that fails that question takes any password whose characters are all below U+0300, since those are never changed by NFC, and refuses any other by an error of its own. `á` and `ð` as one character still work there.

**2. A recent character is no test vector.** What it becomes depends on the machine's ICU, so the test would be green on one and red on another. U+105D2 + U+0307 is left as it is here (ICU 70); by Unicode 16's tables, as I know them, it composes (not run: no newer ICU here). Take one that Unicode 14 has or older.

**3. Password as `text` can't take a secret. (run)** `ask "password?" secretly, write to %pw%` gives a `sensitive`, and in a `text` option that is `TypeConversionFailed: Cannot bind a sensitive to text`. So the step in the plan fails with the one kind of password a program should use. The option has to be `sensitive`:

| `Password=` | as `text` (today) | as `sensitive` |
|---|---|---|
| `%pw%`, a secret | refused | its characters, shown `****` |
| a text, in a variable or in quotes | its characters, shown | its characters, shown `****` |
| `"a%pw%b"` | refused | whole, shown `a****b` |
| `1234` with no quotes | refused | refused |

It moves two lines of the surface golden (`crypto.encrypt`, `crypto.decrypt`: `Password : text`), and the action's page. The module isn't in the core, the golden is, so I ask.

**4. `encrypt` needs a ceiling as well as a floor.** With `memory` set to 2 GiB, or 12 passes, it would make a value that every plang calls malformed, this one too. The same 1 GiB and 10 passes, the same error as the floor's.

**5. Lowering the setting closes the app's own old files to it.** Closed at 512 MiB, setting put back to 64 MiB: it asks for eight times the setting. The error names the setting, so it's mended by one line. For the docs.

**6. "Memory that can't be had" is an error only when the machine says no. (run)** With too little allowed (`ulimit -d`), NSec throws `CryptographicException: The password-based key derivation failed.`, which is caught and answered. In a container with a memory limit, Linux as a rule grants the memory and kills the process when it is used, and no code can answer that (not run). It is one more reason for the setting, and for the docs.

**7. `DecryptFailed` for all, and `PasswordNeeded`, can't both come out of `Decrypt` as it stands.** The value's `Decrypt(context)` turns every failure into the one error. Three must get past it: `PasswordNeeded`, too costly for the setting, no memory. See below.

## `encrypt %x% with password %pw%`

1. **`Encrypt.Start`**: `Password` is there → `new Password(secret)`, else as today.
   - A variable that holds nothing: the option is there and its value isn't, so it is refused, never the default key. Today it stops (the 501), so it has to be kept so. **(run)**
   - `Password=null` written in the step itself reads as "not said", as for every option, and the default key is used. **(run)** Only the builder writes that. I'd leave it.
   - `Key` and `Password` together: today the password is looked at first and the key says nothing. I suggest an error: someone asked for two who can open it, and gets one.
2. **`Data.Encrypt(key, algorithm)`** as it is: no change in its body. It asks the key its view and its contracts, signs, writes, and hands the bytes over.
3. **`key.Encrypt`** as it is: supported, closed, not over the size. The class's own `Closed` does the math.

### The key: `key/Password.cs`, a class beside `Public`

Named `Password`, born in `Start` with the secret, held by nobody after the step.

| Asked | Answers |
|---|---|
| `View` | `Send` |
| `Contracts` | the one, `plang encryption with password` |
| `Closed` | the floor and the ceiling, a salt, the work, the value |
| `Decrypt(Argon2id value)` | the work, `check`, the bytes; null when it doesn't fit |
| `Decrypt(Secret)`, `Decrypt(XWing)` | null |
| written, in any view | an error: it is never written |

- `Contract` on the key is the hash of its public half today. It becomes virtual, since a password has none.
- `Decrypt(XWing)` on the base opens `PrivateKey!`, which a password has not. The base answers null when it has none, and `Id` is empty, so `Secret` says no already.
- The base key answers `Decrypt(Argon2id)` with null, so nobody asks which kind of key it is.

### The value: `encryption/Argon2id.cs`, beside `Secret` and `XWing`

`Memory`, `Passes`, `Salt`, `Check`. `Opens` is always no. The reader reads `memory` and `passes` as it reads `v`: a number, no sign, no fraction, no leading zero.

## `decrypt %secret% with password %pw%`

`Data.Decrypt(key? key)`, and the value's `Decrypt(key, context)`:

| The value was closed with | No password | With one |
|---|---|---|
| the app's own part, or for a friend | the app's keys, as today | `DecryptFailed` |
| a password | `PasswordNeeded` | the password's |

- With a key, only that key is asked and the app's own are not: a wrong password never falls back to them.
- **An open value that says it came encrypted** (`%order%` out of a file): today `decrypt` takes the mark off. With a password I suggest `DecryptFailed`. Nothing a password closed is ever open and marked, so the password there proves nothing, and the step believes it did.
- **To let the three errors out (7):** the value's `Decrypt(key, context)` answers either the opened Data or the error to say, `(Data?, Error?)`, as the key provider's `Setting` does, and neither of them means that it didn't open. It can't be told by the Data's own `Success`: a friend may have closed a failed result, and then his error would be read as the step's.
- The order in 37 stands on this code: the reader has the lengths and the hard limits; then the size; then four times the setting; a place; the work; `check`; the value; the signature and its contract.

## Where the characters go

| Where | Today | With `sensitive` |
|---|---|---|
| an error's words, and the error written as out, debug or store | not there **(run)** | the same |
| the error's own list of options (`Params`), in C# only | a password in quotes is there **(run)** | `[Sensitive]` on the option masks it as well |
| `--debug` | reads the options as the step holds them: a variable by its name, a password in quotes as it stands in the goal (read, not run) | a variable the same; quotes the same, since the step's own text is printed |
| `%secret!encryption%`, the layer | never there | never there |
| the `.goal` and the `.pr` | what the developer wrote in quotes | the same: for the docs |

**What can be wiped:** the password's bytes and what Argon2id gives, and the derived key and check, all arrays of our own. NSec writes into a span we hand it, and .NET 10 composes into one too (`TryNormalize`), so the composed form never becomes a string. **What can't:** the `sensitive` itself, a .NET string, which lives as long as its variable. A hidden one (`****` in its characters) stops by itself (`SecretHidden`).

Bytes are made with a strict UTF-8: the default one turns half of a pair into U+FFFD **(run)**, so many broken passwords would be the same one.

## `%!crypto.setting.password%`

A settings class of its own inside crypto's, as `%!math.setting.equal%` is: `module/crypto/setting/password/this.cs`.

| Member | Type | Default |
|---|---|---|
| `memory` | size | `64 MiB` |
| `passes` | number | `3` |
| `parallel` | number | `2` |

`parallel` is the test setting's word for the same thing. The layer counts whole KiB, so a size that isn't one is refused, never rounded.

**Who counts.** The key provider (`module/key/code/Default.cs`): it is an instance, one for an app, and a sub app reads its maker's, so they share the two places. Nothing static. A setting can't count, as it is read anew per actor, and a kind can't, as it is shared by all.
- Not a `SemaphoreSlim`: its size is fixed at birth, and the setting may change in a run, or differ between two actors. Instead a count of those at work and a line of those who wait, and each waits until fewer work than **its own** setting says.
- The wait stops when the run is cancelled; the work can't be stopped once begun.
- The work is taken off the thread it was asked on (173 ms at 64 MiB and 3 passes here).
- The door is one new member on `IEncryption`, which is the key module's: it takes the password's bytes, the salt and the two numbers, and answers the 32 bytes or an error. A DLL that replaces the provider then counts for itself.

## The numbers in NSec 26.4.0 (run)

| | Takes | Else |
|---|---|---|
| salt | 16 bytes and nothing else | `ArgumentException` |
| memory | from 8 KiB, any whole number of KiB (9 gives another key than 8) | `ArgumentException`; 7, 0, -1 and 4 TiB all did |
| passes | from 1 | `ArgumentException` |
| lanes | 1 and nothing else | `ArgumentException` |
| an empty password | yes, so plang must refuse it | |
| memory it can't get | | `CryptographicException` |

| Memory and passes | Time here | |
|---|---|---|
| 64 MiB, 1 | 75 ms | |
| 64 MiB, 3 | 173 ms | |
| 1 GiB, 1 | 1.2 s | |
| 1 GiB, 10 | 7.3 s | the process at 1,056 MiB |

One run of each, on a machine others were using.

## What it would touch

- **In the locked core:** `Data.Decrypt` takes a key (decision 20), and `data/schema/encryption.cs` reads a third part, a body.
- **Not in the core, but in its golden:** `Password : sensitive` on the two actions, and the new setting's type.
- **New names:** `Password` (the key), `Argon2id` (the value), `setting.password` with `memory`, `passes`, `parallel`, and one member on `IEncryption`, unnamed so far.

## To decide

1. A machine without ICU: refuse what it can't compose (1).
2. `Password` as `sensitive`, with the golden (3).
3. `Key` and `Password` together: an error?
4. A password on a value that is open already: `DecryptFailed`?
5. The ceiling for `encrypt` (4).
