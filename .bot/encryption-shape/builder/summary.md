# builder — encryption-shape — v1

**What this is.** Stage 2b of encryption: the one `Encryption` option on `encrypt` and `save`, and signatures that lie over each other (`%x!signature%` who wrote it, `.list` all who signed, `%x!sender%` who sent it).

**What was done.**
- Teaching for `Encryption` (`os/system/modules/crypto/encrypt.*`, `file/save.*`) and for `Contract` on `sign`/`verify` (`os/system/modules/signing/`, the `on.error` example, `os/system/type/signature/type.description.md`).
- The stage's goals built under `test/plan/encryption` and `test/module/signing`; rows in `Tools/Build/record.md`.
- Last run: 43 tests, 42 pass, 1 timeout.

**Open.**
- `AMessageSentOnSaysWhoWroteItAndWhoSentIt` fails with `DataHashMismatch` when the parent reads a message forwarded unchanged. The built steps are right; sent to the coder.
- `set %!crypto.setting.…% = …` inside a long goal often gets no first answer from the decider (backlog, architect).
- `test/.data/setting/data.sqlite.before-decision55` is the old settings store, set aside, not committed.

**Pattern of the change.**
```
- sign %paper% with contract 'I accept', write to %paper%
  => signing.sign(Data=%paper%, Contract=["I accept"]); variable.set(Name=%paper%, Value=%!data%)
```
