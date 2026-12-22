# identity — auditor v1, at 0e73722d9 (code as 1cdcb8770)

**Verdict: FAIL**, on finding 1. Findings 2 to 4 are small; 5 is the list for docs.

## Findings

1. **`permission.check` refuses what the gate allows, and then asks for it** (ran; medium).
   `module/permission/code/Default.cs:24-54` never asks whether the place is the app's own folder or the os folder. Only
   the path's `Authorize` does (`Standing`, `path/this.Authorize.cs:31-61`). So "may this app do this?" has two answers.
   A step `check permission to write <a file in the app's own folder>` fails with `PermissionDenied`, the shipped
   `PermissionDenied` event (bound on `permission.check`, 176) asks the app's own `HandlePermissionDenied`, and what it
   gives is stored. With the shipped handler the user is asked about the app's own folder.
   Against decision 9 (no permission in its own folder) and `check.description.md` ("ok when it has").
   `check.examples.md`'s first example, `check permission to write /data/report.csv`, is this case.
   Probe (not committed): no `on error` on the step, a handler that gives. Gate `Authorize` = ok; the step succeeded
   through the handler and `permission.exact` held 1 row for the app's own file. The os folder's read and execute is the
   same by reading, not run.
   No test asks the action about a place the gate allows.

2. **"Nobody is asked" is decided in two places, and only one says why** (read; low).
   `Path.Unasked` gives the message its reason. The app folder's legibility (198, 199) is a second test in
   `PermissionDenied.Request` (`error/PermissionDenied.cs:53`), and an app in such a folder gets a bare
   `Permission denied: read //x` with no reason.
   The reason the first one gives, "'give permission' gives one" (`:26`), points the refused app at a step that counts
   for nothing there (129). For a place the root holds, nobody can give it: the root's handler isn't run (`Unasked`) and
   the root runs no user step.

3. **A signed snapshot's end isn't asked at resume** (read; low, a question).
   `signature/this.cs:75-79` says a signature's time is a live fact "asked by whoever trusts a window".
   `module/snapshot/resume.cs:46-65` trusts the signer and never asks `Expired`, so a snapshot signed with an end, held
   past it, still resumes. The permission check and `verify` both ask. Rule it: resume asks too, or an end means nothing
   on a held snapshot.

4. **Nits** (read).
   - The public-key-only identity is built two ways: `permission/code/Default.cs:117` and
     `permission/type/permission/this.cs:31`.
   - The permission on a path's Data is read by the same expression twice: `permission/code/Default.cs:65` and `:83`.

5. **Docs and teaching that say what the code no longer does** (read, by grep; for the docs bot).
   - `os/system/modules/file/module.guide.md:20` and `file/start.md:23`: the y/n/a consent and per-actor grants.
   - `Documentation/v0.2/filesystem-permission.md`: the whole file (grants, `actor.Permission`, the question).
   - `Documentation/v0.2/module-reference-generation.md:182`: the same y/n/a paragraph.
   - `Documentation/v0.2/wire-serialization.md:11`: says `%MyIdentity.PrivateKey%` resolves. It does not (44, 83). `:252`
     (permission grants, trust on read; 167), `:275` (`ReadContext`, gone).
   - `Documentation/v0.2/bans.md:31-35`: `[Own]` `permission`, `Permission.Add`, `Identity.Public()`,
     `GetOrCreateDefaultAsync`.
   - `Documentation/v0.2/data-internals.md:23-29`: `IdentityData`, a stored `Actor.Identity`, `IsDefault`.
   - `Documentation/v0.2/apps.md:7` (the origin's `Identity`, `Hold`, `Register`), `:43` (roles standing grants).
   - `Documentation/v0.2/app-tree.md:120-124`: `actor/permission/`.
   - `Documentation/v0.2/callbacks.md:56`: "Grant verification".
   - `Documentation/v0.2/good_to_know.md:39-40, 107, 122`.
   - `docs/modules/identity.md:21` (`SetAsDefault`; the parameter is `Default`), `:46-47` (`isDefault`, `isArchived`).
   - `docs/modules/signing.md:232` (`verify` checks nonce, hash and signature; the read does, 167), `:238` ("saved grant").

## Decisions read against each other

- 145 to 191, as a set: 145, 146, 148, 149, 156, 173 are replaced and the table says so. 163/171, 164, 165/138, 175/192,
  176/173, 177/154, 178/169, 180, 188, 189/191 agree. The one loose end is finding 3 (153 and 167 on time).
- 192 to 201 against the older ones and `plan/start.md`: no collision between decisions. 176 with 9 is finding 1: the
  event is on an action that answers differently from the gate.

## What the three reviews assumed of each other

- Tester v18 ran at bfedd22e3, before 199 to 201 and the Cover fix. Codeanalyzer v99/v100 mutated those, and security v2
  probed 199 to 201. Nothing of substance was left unread by both.
- Security ran `PermissionCheckTests`, the tester tried the gate from outside: neither asked the `check` action about a
  place the gate allows (finding 1).
- No reviewer ran the full gate on the final code; it is the coder's run.

## What I did and didn't run

Ran: one probe class in `PLang.Tests/Modules` (finding 1), removed afterwards; the tree is clean. Not run: the gate (per
the brief), `plang --test`, the bench, mutations, anything live. I read the permission path, the signature check, resume
and the decision log, not every file the branch touches.
