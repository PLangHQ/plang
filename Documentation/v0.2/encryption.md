# Encryption

For a developer who writes goals.

```plang
Start
- set %order% = {"total": 42}
- encrypt %order%, write to %secret%
- save %secret% to 'order.plang'
- read 'order.plang', write to %back%
- write out %back.total%
- write out %back!encryption.algorithm%
```

This writes `42` and `xchacha20-poly1305`. The file holds the order encrypted with the app's own key. Where the app reads it again it is open, with no `decrypt`, and `!encryption` says that it came encrypted.

## The four ways to close a value

```plang
/ for the app itself
- encrypt %order%, write to %secret%
- decrypt %secret%, write to %back%

/ with one of the app's keys, by its name
- create encryption key 'work'
- encrypt %order% with key 'work', write to %secret%

/ for a friend: at the friend's app
- get my encryption key, write to %key%
- save %key% to 'friend.plang'
/ and at yours
- read 'friend.plang', write to %key%
- if %key!signature.identity% is %anna%, call SendToAnna

/ with a password
- ask "Password?" secretly, write to %password%
- encrypt %order% with password %password%, write to %secret%
- decrypt %secret% with password %password%, write to %back%

SendToAnna
- encrypt %message% for %key%, write to %secret%
- post %secret% to %url%, header Content-Type: application/plang
```

`decrypt` gives back the value as it was: an order an order, a decimal a decimal.

A step that saves can encrypt in the same step:

```plang
- save %report% to 'report.plang', use encryption
- save %report% to 'report.plang', use encryption with key 'work'
- save %report% to 'report.plang', use encryption with password %password%
```

Only a `.plang` file holds encryption. Asked of any other file or of a url, the step stops with `PlangFileNeeded` and nothing is saved.

## What is encrypted, and when

- What is encrypted is the value that is saved. A report made from an encrypted order is open, unless its step says `use encryption`.
- What you take out of an encrypted value is a value of its own and isn't encrypted. After `set %total% = %order.total%`, saving `%total%` writes it open, unless that step says `use encryption`.
- What came encrypted opens by itself where it is read: a file of the app's, and a message a friend encrypted for the app. Changed and saved to a `.plang` file, it is encrypted again with the app's default key.
- Saved to `.json` or sent to a url, it goes out open. The step said to send it.
- Don't append to a `.plang` file. What is appended lies open after the file's content, and the app can't read it back.
- The encrypted value says nothing of what is in it. Its length shows.

`decrypt` is needed for:

- a value closed with a password;
- `%secret%` as `encrypt` just made it;
- a value closed with one of the app's keys given as a variable (`create encryption key 'work', write to %work%`, then `encrypt %x% for %work%`), since that is how a friend's key is used;
- a closed value that sat in a saved run;
- the second layer of a value encrypted twice;
- a value that couldn't be opened when it was read, and was saved again.

`decrypt` also takes the encryption off a value that opened by itself, so the next save is open. `decrypt` of something never encrypted is the error `NotEncrypted`.

A value that can't be opened where it is read stays encrypted, and that is no error: an app may only be passing it on. `decrypt` of it then says why it can't.

A signed value is encrypted only when it can be opened again. A message whose signer wrote it otherwise than plang writes it stops the step with `SignedFormNotKept`, and nothing is written; `on error` is where a goal answers that. A plang sender can meet it too, by the fault below.

**A known fault: json sent on unread loses the file it is saved in.** Bob gets json from an api and sends it on without reading it. Anna saves it to a `.plang` file, and her next run can't read that file (`DataHashMismatch`). With `use encryption` her save stops with `SignedFormNotKept` and nothing is written. Until it is fixed, Bob uses the value before he sends it, or signs it with a `sign` step, which reads it, and sends what that step gives.

## The app's keys

```plang
- create encryption key 'work'
- set 'work' as default encryption key
- rename encryption key 'work' to 'office'
- list encryption keys, write to %keys%
- archive encryption key 'office'
- unarchive encryption key 'office'
```

- A key has a name for people, and one is the default. With no key yet, the first `encrypt` makes `default`.
- A key's name never leaves the app. `get my encryption key` answers the public half alone, and a key that arrives has no name.
- A renamed or archived key still opens what it closed. An archived key closes nothing new.
- There is no delete: what a deleted key closed would be lost for good.
- The only key in use can't be archived. The default is archived only with force, when another is in use.

## Passwords

- The app never saves a password.
- A password proves nothing of who wrote a value. Where somebody else signed the data, who closed it with the password isn't known once it is open.
- A password written in quotes is in the goal, in its `.pr`, in what `--debug` prints and in what the builder sends to the llm. Ask for it with `ask`, secretly.
- What a password costs to try is `%!crypto.setting.argon2id%`: `memory` (64 MiB, from 19 MiB to 1 GiB), `passes` (3, from 2 to 10) and `parallel` (2 passwords worked out at once). A value says its own numbers, and an app opens one that asks for up to four times its setting. So an app that lowers the setting may have to raise it again to open its older files.
- A container with a memory limit may kill the process rather than answer `PasswordNoMemory`.
- A goal that decrypts what strangers hand it does up to 256 MiB of work for each one, with the setting as it ships.

## Signed, sent and encrypted

These are three facts about a value:

| | What it says |
|---|---|
| `%message!signature%` | who signed the data first |
| `%message!signature.list%` | everyone who signed the data, at most 256; each has `identity`, `created`, `expires`, `contract` and `expired` |
| `%message!sender%` | who sent it: one, the last, with no history |
| `%message!encryption%` | that it came encrypted: `algorithm`, and `key` (the app's own) or `identity` (who encrypted it for the app) |

Every message and every `.plang` file is signed by the app that sends or saves it. That signature is the sender's. A `sign` step puts a signature on the data itself, which stays when the data is sent on. Data nobody signed with a `sign` step keeps its first sender's as its own.

- Who sends a message on is only its sender. Who wants to stay on it signs it first (`sign %message%, contract 'approved by Bob'`), and stands in `%message!signature.list%` until the message is changed. A change takes every signature off.
- A goal that acts for somebody compares `%message!sender.identity%` with `%message!signature.identity%`, or the writer names an end (`sign %order%, expires in 5 minutes`).
- A signature says which app a message is for, never which goal. A message Anna meant for `/pay`, sent by Eve to `/refund`, opens there and says that Anna wrote it.
- "Anna wrote this to me in secret" is asked with `%message!encryption.identity%`. `!signature` says only who signed what is inside.
- A signature names a key, not a person.
- Three who must sign: look at the whole list, since `!signature` alone is the first. Many who each sign their own copy: keep the copies side by side, as rows in a table. Keep the paper, never its list alone.
- A message that is only sent becomes a paper of its writer's when somebody sends it on, with no end of its own. A signed update can be sent again after a newer one, and only a version inside it tells them apart.
- A message's nonce is good once, for whoever comes in first. Somebody who caught Anna's message can send its bytes as they are, once and within the five minutes, and then the real one is the repeated one.

## A late or repeated message

An encrypted message that is past its end, or was seen before, is the error `Expired` or `NonceReplay` at the step that reads it, as any message is. It stays encrypted, and the error holds it:

```plang
- get %url%/message, on error key 'Expired' call goal Open, write to %order%

Open
- decrypt %!error.data[0]%, write to %opened%
- return %opened%
```

An app that answers this error to the sender tells them that the message was for this app, and whether it was seen before.

## `!` stays here, `.` goes along

`%x!note%` is about the value and stays in the app: it is neither signed nor sent, and a `.plang` file doesn't keep it. `%x.note%` is on the value, and is signed and sent.

```plang
- set %answer.cost% = %answer!cost%
```

An llm answer read from a `.plang` file can be continued only when it was saved with `use encryption`.

## Settings

| Setting | What it is |
|---|---|
| `%!crypto.setting.encryption.algorithm%` | `xchacha20-poly1305` (ships), or `aes-256-gcm`. One step says its own with `encrypt %x% with aes-256-gcm` |
| `%!crypto.setting.argon2id%` | what a password costs to try |
| `%!crypto.setting.max%` | the biggest encrypted value made or opened, 100 MiB |
| `%!crypto.setting.lock%` | what closes the keys' own secrets when they are saved: `none` |
| `%!crypto.setting.trust%` | public keys whose signature over an encrypted file is let through besides the app's own; empty. A file signed by one of them opens by itself however old it is |

A value says its own algorithm, so it opens whatever the setting says now.

## What it doesn't protect against

- An older encrypted file put back in place of a newer one opens, since it is genuine. A goal that saves received bytes as a file can put one back.
- The app's keys lie open in its store, behind the lock `none`. Whoever can write the store can also take the encryption mark off a saved row, and the next save is then open. When a closed value in a row is opened, a `!` on the row takes the place of one with the same name inside.

## A saved run

- A goal that edits a saved run and signs it vouches for all of it, whoever wrote it. An edited run must be signed before it is saved, or it won't go on.
- `verify` with no contract on a saved run says only that the signature holds. Who signed is `!signature.identity`.

## Errors

| Key | Cause |
|---|---|
| `DecryptFailed` | none of the keys, or the password, opens the value |
| `PasswordNeeded` | the value was closed with a password and the step gives none |
| `NotEncrypted` | `decrypt` of a value that never was encrypted |
| `KeyAndPassword` | one step names both |
| `PasswordEmpty` | the password holds nothing |
| `PasswordTooCostly` | the value asks for more than four times `%!crypto.setting.argon2id%` |
| `PasswordNoMemory` | the machine couldn't give the memory |
| `PlangFileNeeded` | encryption asked of something that isn't a `.plang` file |
| `EncryptionTooBig` | bigger than `%!crypto.setting.max%` |
| `SignedFormNotKept` | somebody else's signature wouldn't hold on what is read back |
| `AlgorithmNotSupported` | this machine can't do the algorithm |
| `LockNotLoaded` | the lock the setting or the key names isn't loaded |

## Moving an app made before this

A signature's word `contracts` is now `contract`, and nothing reads an old signature. So start fresh:

- Move two stores aside: the app's (`<app>/.data/setting/data.sqlite`) and the machine's (`~/.local/share/plang/.data/root/.data/setting/data.sqlite`). Each error names its own.
- After that there is a new identity, permissions are asked again, and a saved setting is its default.
- An old `.plang` file answers `SignatureInvalid` until it is made again.

The new binary changes nothing old: the stores and the files stay as they were.

Also new: an identity's name no longer goes out and none is taken in, the only identity or key in use can't be archived, and `%x!note%` stays in the app. A [variable that comes from outside](../../doc/variables.md#a-variable-that-comes-from-outside) is never read.

One known fault comes with it: [json sent on unread](#what-is-encrypted-and-when) can't be read back from the file it is saved in.
