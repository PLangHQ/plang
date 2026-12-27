# auditor v1 — permission-gate, at d221702b8

**PASS. Nothing from the audit blocks the merge.** Two other gates are still open and do block it until they answer:
the tester's verdict on the fixed head (its v1 is at cfc2f2c5d, before 49), and the codeanalyzer's bench (its v5
verdict is still `fail`, answered by 74, not yet measured). Next: architect.

By reading only. Nothing built or run, so no behaviour here is checked by running.

## Previous reviews

- **security: agree.** v5 ran the races on a9c694df2. 73 and 74 came after it; see below.
- **codeanalyzer: partial.** 68 to 73 pass. After v2 its reports don't list the new members in locked folders, which
  245 (`schema`) says it does.
- **tester: not finished.** v1 is from before decision 49.
- **docs: agree,** with the small mismatches below.

## 115db7de7 (the cuts of 74)

It changes code on the gate's path, so I read it whole: `Holds`, `IsStore`'s early answer, `Relative`, the byte compare
in `IsAt` and `IsThere`, `Stat`'s use of `Attributes`, and the two opened-by-hand answers. Each answers as before, or
refuses where it might have accepted. No finding.

## Findings (all minor or nit, none blocking)

1. **(minor, security, decision 70 partly built)** `IsFile`, `IsFolder` and `Link(file)` still ask by name, with no look
   (`filesystem/this.cs`). Listing a path that is a file answers from `IsFile(top)` alone
   (`path/file/this.Operations.cs:149`, and `IsFolder` at :155), after the gate judged it. A link put in between tells
   whether a private file is there: the kind 70 closed, "one rule for all of them". `Tree` reads link text the same way
   (`place/this.cs:46`). missed_by: security (its list runs took folders). Suggest `Stat(top)` in `List`, now or backlog.
2. **(minor, doc)** `filesystem-permission.md:26` and `CLAUDE.md`: the disk "takes a place and nothing else". `IsFile`,
   `IsFolder`, `Link(file)`, `Add` and `Remove` take any file path. PLNG007 keeps outside code off them.
3. **(minor, cross-file, 35/60 against 15/19)** A link leading outside whose question got a no is in `skipped`, and the
   five messages that report `skipped` give only "can't be read, or leads back" as the cause
   (`build/goals.cs:25`, `build/unreached.cs:33`, `build/code/Default.cs:85`, `test/report/this.cs:72,87`,
   `type/schema/list/this.cs:229`).
4. **(minor, older, touched file)** A single-file `pack` answers `PackNeedsBundle` from `IsFolder` before the gate is
   asked (`this.Operations.cs:304`), so it tells that an outside path is a folder.
5. **(minor, record)** `Look` is `protected` on the filesystem (on the surface golden). 52 showed it to Ingi as
   internal; his yes in 55 was asked about `place`. I count it as covered, since a replaceable filesystem needs it. Name
   it in the merge note so it is on record. `List`'s new `entry` parameter is covered by 16.
6. **(nit, doc)** `filesystem-permission.md:10` says `LinkLoop` is 403 at every door; an unpack making a link answers
   400. `bans.md:86-88` exempts `MarkdownTeaching`, which PLNG002 doesn't know and I found no such type; `bans.md:79-84`
   allows `System.IO.Path.*` calls the diagnostic allows only in `PathHelper` (both older).
7. **(nit, dead or stale)** comments name `IsInRoot`, which is gone (`goal/setup/this.cs:48`,
   `this.Operations.cs:117`); unused alias `FilePath` (`terminal/code/Sandbox.cs:3`); `AuthGate` in
   `doc/decisions/system-io-through-path-verbs.md:5` and `doc/contributor/rules.md:12`; `permission/give.cs:17` still
   says "that path alone", which `give.notes.md` dropped.

## What held

- **Decisions:** every one of 1 to 75 that isn't deferred is built, but for 70 (finding 1). 74 says the yes is made
  once; the base still makes one the file's override replaces (nit, the bench's to judge). No two collide in code.
- **Locked core:** the golden's changes each trace to a yes (6, 10, 16/17, 20, 22, 52, 55); see finding 5.
- **Docs and teaching:** none that would mislead a developer about security, and none states a replaced decision.
- **Dead code:** no unused error key, no leftover `AuthGate` or `Clear` helper in code.
