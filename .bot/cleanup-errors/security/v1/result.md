# cleanup-errors security v1 — 88ab26fa2 (parent e2d4485ee)

**FAIL**: three findings to fix here (1-3). I know of nothing here that is worse than runtime2; each is a place this
branch's claim ("no wrong answer with no error") doesn't hold yet.

## Findings

### 1. Medium — a cached action that reads a variable by name is keyed by the name only
`goal/step/action/this.Fingerprint.cs:59-60`: an option typed `variable` adds its name, "whatever the variable holds".
Right for a write target; wrong for `list.join/first/last/count/get/contains/indexof/any/flatten` and
`variable.get/exists`, which read it. All are cacheable.
**Probe:** `%users% = ["alice-secret"]`, `join %users%, cache` gives `alice-secret`; then `%users% = ["bob"]`, the same
step still gives `alice-secret`. For all 11 actions, read from `.pr` text, the key is the same after the list changes.
**Impact:** wrong answer, and in a shared actor one user's data to the next. Keyed by place alone, runtime2 did the same.
**Fix:** for a cacheable action such an option adds the name and what it holds; `variable.set` (not cacheable) keeps the
coder's pin.

### 2. Medium — who signed a value is not in the key
The digest writes a Data without its signature, so a signed value, one signed by someone else with the same content and
an unsigned one share a key. A called goal handed `request=%request%` that reads `%request!signature.identity%` answers
the second caller with the first caller's result.
**Probe:** two signatures over equal content give the same key; so does the unsigned dict. Not run through a called goal.
**Fix:** where a walked Data (rows too) holds a signature, add the signer's public key. Not the whole signature: its
nonce would make every read a miss.

### 3. Medium — a channel's Encryption and Signing succeed and do nothing
`channel.set` takes `Encryption` and `Signing` (`module/channel/set.cs:29-30`), the channel keeps the name
(`channel/this.cs:77`) and nothing reads either. `set.notes.md` teaches the builder to fill them.
**Probe:** `channel.set(..., Encryption=%key%, Signing=%key%)` succeeds and `channel.Encryption == "key"`.
**Impact:** a developer believes what goes through the channel is encrypted. Item 1's case.
**Fix:** refuse them as `encrypt` does; teaching and `io-channels.md` follow. (`Data.Encrypt()`/`Decrypt()` in
`data/this.Transport.cs` answer `this` and have no caller: dead, can go.)

### 4. Low — two files with the same content at different paths share a key
**Probe:** `/users/1/a.txt` and `/users/2/a.txt`, both "same": same key. The plan says content counts; a goal that
answers with the file's path or name then answers the first file's. Adding the path beside the content closes it.

### 5. Low — the cache has no bound and now holds one entry per distinct input
Before, one per step. A step keyed on user input grows memory for the duration. A docs line.

### Info
Two strings with different lone surrogates share a key (both are written as U+FFFD). I know of no road that brings one in.

## Asked, nothing found
- Actor: its name is in the key. All requests are the User actor, so a step naming nothing of the user shares by design.
  A named `key "x"` is not actor-scoped (unchanged).
- Secrets: the key holds a digest, actor, place and names, never a value; `CacheKeyNeeded` names the option (by reading).
- Digest bytes: a signed Data with properties, old writing against new, in Store/Out/Debug: the same (the signature is in
  neither).
- Saved setting of a gone type: the typed read throws, the option read answers the failure; nothing acts as left out. An
  own setting stays refused. (By reading; AnUnreadableSettingRowIsNamedLoudlyTests 20 green.)
- `%!error%`: no `os/` permission or signing goal asks it outside a handler; a shortcut's failure comes through whole.
- `on error key %k%`: `os/` names only literals.
- encrypt/decrypt refuse; the descriptions say so.

## Run
CacheWrapTests 47 (on 39ecade46: 88ab26fa2 plus one coder pin, no product change), EncryptRefusesTests 2,
StartRefusalTests 13, AssertTests 65, ShortcutTests 23, PermissionDeniedEventTests 8,
AnUnreadableSettingRowIsNamedLoudlyTests 20: none failed. Not the full gate, not `plang --test`.
`scripts/semgrep-scan.sh`: semgrep is not installed, so not run. Probes were temporary tests, not committed. No
production change.
