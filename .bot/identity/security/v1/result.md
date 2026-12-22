# identity — security v1 (d86952c04)

**Verdict: FAIL.** One High (decision 200 is its fix, not yet in code).

"Ran" is a probe in `PLang.Tests/Modules/App/Modules/permission/SecurityIdentityProbeTests.cs` (branch `security-identity`, 9 tests, they print and pin nothing). "Read" is code only.

## Findings

### 1. HIGH (ran): an app revives an expired permission by setting its clock
`app/type/item/signature/this.cs:72` reads `now` from `%NowUtc%` in the asker's memory, and a name set in memory shadows the system variable.
`set %NowUtc% = "2000-01-01T00:00:00Z" as datetime`, then:
- a permission held for the run, past its end: allowed, set from any actor;
- a stored permission past its end: allowed once set in the system actor's memory (`call X, as system`).

So "allow it for 10m" lasts as long as the app likes. A plain text without `as datetime` doesn't move it.
Same source: `this.cs:116`, `identity.cs:93-94` (created, nonce from `%GUID%`), `identity/code/Default.cs:181`. Fix: decision 200.

### 2. LOW (ran): the asker's private key is handed to the holder
`module/permission/code/Default.cs:123` passes `identity.Copy("identity")`, the whole identity, to the holder's goal. Kept in the holder's store (Store view), the row holds the 44-character private key. A goal can't navigate to it (`%identity.secret%` is null) and other views leave it out.
The holder is only the asker's maker or further up, which can write the asker's code, so this gives a silent, lasting copy rather than new access.
Fix: hand an identity holding the public key alone.

### 3. LOW (ran to a shared stream, not a real terminal): an app's text reaches the question's terminal as written
A sub app wrote a false question ending in `ESC[8m` (conceal) to its output; the bytes arrived unchanged, ahead of the refusal. The error text of a path with `ESC[2K CR` arrived raw too.
One fix covers both: the console channel (`channel/type/console`) shows control characters other than newline and tab visibly when it writes to a real terminal. Both an app's output and an error's text pass there. It costs apps their colours.
Resetting the terminal before the question is not enough: an app's parallel step can write while the question is open.
**Not needed before the merge.** An app that ships its own files can already run a script with no question (194), which opens the terminal itself and reads anything. The fix matters for an honest app printing text it got from outside. Backlog.

### 4. LOW (read, for 199): a `"` in a name closes the quote
`x"? It's the app in "//trusted` as a file name puts a second app into the quoted question. Fix: count `"` among the characters nobody is asked about, for the path and the folder. Windows names can't hold it; on Linux it is rare, and `give permission` still gives one.

## Tried, nothing found

- **A stored row edited in its database (ran):** another place, another year of expiry, a verb added: each denied.
- **One app using another's permission, replay (read):** the permission names its app's key and the signer must be the place's app; pinned in `PermissionCheckTests`.
- **Snapshot (read):** held permissions are not in it.
- **Archive naming a store (ran):** a hard link to the app's or a sub app's database is refused, also through a symbolic link; a symbolic link to it is made but reading through it is refused.
- **Time between the gate and sqlite's open (read):** no plang step can put a file or link in `.data`; it takes outside code (194). A real hard link made outside plang is not detected; it only reaches what that code could read already.
- **Names starting with `!` (ran):** `%!app%`, `%!error%`, `%!buildData%` can be set; they change only what the app's own memory reads. The holder's is untouched and a check still denies.
- **Settings the check reads (read):** a stored row has no window and no nonce check; its hash kind is the signer's. The signing and permission providers can be replaced only by loading a DLL (194).

## Still to do
Look at 199 and 200 when their hash is sent.
