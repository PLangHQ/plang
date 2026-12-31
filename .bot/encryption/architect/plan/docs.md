# encryption, stage 5: what the docs and the teaching must say

For plang-docs and plang-builder. Only what holds now: `start.md` has older lines that a later decision replaced (its "Replaced" table). The number is the decision. Where a line here and the code disagree, the code was not read closely enough: ask me, don't write either.

## For the developer who writes goals

One page, `Documentation/v0.2/encryption.md` (NEW), from "What the developer sees" in `start.md`, with these beside it.

**What is encrypted, and when**
- What is encrypted is the value that is saved. A report made from an encrypted order is open, unless its step says `use encryption` (42).
- What came encrypted opens by itself, from a file of the app's and from a friend over the wire, and says so with `%order!encryption%`. Changed and saved to a `.plang` file it is encrypted again (18).
- Saved to `.json`, sent to a url, or appended, it goes out open (44). The step said to send it.
- `decrypt` is needed for: a value closed with a password; `%secret%` as `encrypt` just made it; one of the app's keys given as a variable; a closed value that sat in a saved run; the second layer of one encrypted twice; one that couldn't be opened when it was read, and was saved again (61). It also takes the encryption off, so the next save is open. `decrypt` of something never encrypted is an error.
- The encrypted text says nothing of what is in it. Its length shows (rule 6).
- A signed value is encrypted only when it can be opened again: a message whose signer wrote it otherwise than plang writes it stops with `SignedFormNotKept` (64). `on error` is where a goal answers that.

**Passwords**
- A password proves nothing of who wrote a value. Where somebody else signed the data, who closed it with the password isn't known once it is open.
- Written in quotes it is in the goal, in its `.pr`, in what `--debug` prints and in what the builder sends to the llm. Ask for it with `ask`, secretly.
- An app that lowers `%!crypto.setting.argon2id%` may have to raise it again to open its older files. A container with a memory limit may kill the process rather than say no. A goal that decrypts what strangers hand it gives each one up to 256 MiB of work.

**Who signed, and who sent** (56 to 58)
- `%message!signature%` is who signed the data first, `%message!signature.list%` everyone who did, at most 256. `%message!sender%` is who sent it: one, the last, with no history.
- Who sends a message on is only its sender. Who wants to stay on it signs it first (`sign %message%, contract 'approved by Bob'`), and stands in the list until the message is changed. A change takes every signature off.
- A goal that acts for somebody compares `%message!sender.identity%` with `%message!signature.identity%`, or the writer names an end. The signature inside says which app a message is for, never which goal: Anna's message meant for `/pay`, sent by Eve to `/refund`, opens there and says that Anna wrote it.
- "Anna wrote this to me in secret" is asked with `%message!encryption.identity%`: `!signature` says only who signed what is inside.
- A signature names a key, not a person.
- Three who must sign: look at the whole list. Many who each sign their own copy: keep the copies side by side, as rows in a table. Keep the paper, never its list alone.
- A message that is only sent becomes a paper of its writer's when somebody sends it on, with no end of its own. Who means it for five minutes signs it so. A signed update can be sent again after a newer one, and only a version inside it tells.
- Whoever comes in first uses the nonce. Somebody who caught Anna's message can send its bytes as they are, once and within the five minutes, and then the real one is the repeated one.

**A late or repeated message** (52)
- It stays encrypted, and the step that reads it stops with the reason (`Expired`, `NonceReplay`). The message is in `%!error.data[0]%`, for a goal that opens it anyway with `decrypt`.
- An app that answers this error to the sender tells them that the message was for this app, and whether it was seen before.

**`!` and `.`** (60)
- `%x!note%` is about the value and stays in the app: neither signed nor sent, and not in a `.plang` file. `%x.note%` is on it, and is both.
- To send one, put it on the value: `set %answer.cost% = %answer!cost%`.
- An llm answer read from a `.plang` file can be continued only when it was saved with `use encryption`.

**What it doesn't protect against**
- An older encrypted file put back in place of a newer one opens, since it is genuine. A goal that saves received bytes as a file can put one back.
- The app's keys lie open in its store for now, behind the provider `none` (10). Whoever can write the store can also take the mark off a row, and the next save is then open. When a closed value in a row is opened, a `!` on the row takes the place of one with the same name inside.

**A saved run** (61)
- A goal that edits a run and signs it vouches for all of it, whoever wrote it. An edited run must be signed before it is saved, or it won't go on.
- `verify` with no contract on a saved run says only that the signature holds. Who signed is `!signature.identity`.

## For who works on plang itself

- `data-spec.md` (Properties), `variables.md:179`, `callbacks.md`, `architecture.md:356`, `app-tree.md:158`: `properties` is no part of what crosses; signatures lie over each other; the sender's is on top (55, 56, 60).
- `snapshots.md`, "What resume checks first" and "Signed, in its own view": the word `plang snapshot` in the first signature, and the one question on the snapshot (61).
- `wire-serialization.md`, `sensitive.md`: the encryption layer, and that what a value came encrypted with is outside the hash (15, 61).
- Whoever adds a gate that takes the app's own signature for enough asks for the sender too.
- What is closed with the app's own key is signed over the form it reads back in (64).
- `/CLAUDE.md`: three proposals of mine in `.bot/encryption/claude-md-proposals.md`.

## The release notes

- Start fresh: a signature's word `contracts` is now `contract`, and nothing reads an old signature. Two stores are moved aside, the app's (`<app>/.data/setting/data.sqlite`) and the machine's (`~/.local/share/plang/.data/root/.data/setting/data.sqlite`), and each error names its own. After that there is a new identity, permissions are asked again, a saved setting is its default, and an old `.plang` file answers `SignatureInvalid` until it is made again. The new binary changes nothing old.
- An identity's name no longer goes out, and none is taken in.
- The only identity or key in use can't be archived.
- `!` stays in the app.

## Teaching (plang-builder)

- `resume.description.md` against decision 61. `sign`'s description: a run's first signature stays (plang-coder has the C# summary).
- Type pages for `encryption` and `encryption.key`, as `identity` has: a description, and a note on each member a goal may read.
- Read the whole rendered prompt before a sentence is added. The pins follow (`build-checks.md`).
- The tests move: `test/plan/encryption/module/…` to `test/module/…`, each `.pr` rebuilt by the builder. `start.goal` stays as the plan's record.
- The llm tests once live, on the last commit before the merge into runtime2.
