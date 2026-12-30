# webserver stage 1, security

**PASS.** Judged `82d686cfd`. No server is built and all eight actions answer `NotBuiltYet`, so nothing from outside
reaches this code. The builder changed wording and examples only; nothing there for security. What follows A is for
the plan, before stage 2 is written.

## The branch's code

| Area | Result |
|---|---|
| the eight stubs, `RequireSignature.goal` | fail closed: the step errors and what it guards doesn't run |
| `goal/list/this.cs`, a changed or gone `.pr` | a `.pr` that doesn't read is the step's error, not passed over. See F6 for a gone one |
| `route.address` | `%name%` stays literal; no variable of the program's is read |
| semgrep | 28 findings, none in a file the branch touches |

## A. The one to decide first: a server can be made to sign a stranger's request (F1)

The plan's signed request is a Data whose **properties** say the method and the whole address. Properties are plain
data: they arrive on any value, nested ones too, and go with it when it is passed on.

**Run:** a stranger's Data holds a list whose one entry has `properties: {method: POST, address:
https://b.is/transfer}`. The receiver does `set %z% = %in[0]%` (also `list.first`) and writes `%z%` in plang's format.
It goes out **signed with the receiver's own key**, the stranger's method and address inside.

So a server `a.is` that answers with any part of what it was sent (an echo, a validation error that hands the field
back) gives the sender a request signed by `a.is`. Sent to `b.is`, `%!user.identity%` there is `a.is`. Today nothing
checks method and address, so nothing is exposed. Built as the plan says, this is **high**.

**Proposed, with nothing new in the core:** a request's signature carries a contract of its own (`Contracts` is there,
signed, and sign-if-missing sets none). The server takes a request only with that contract, and a response never has
it. A developer can still `sign` with it by hand, which is theirs to do. Method and address inside the signed
signature fields instead of the properties would also do, but that is a locked-core change.

Same rule closes a second one: a server's own signed **response** sent back to it would name the server as the caller
(`%!user.identity% == %MyIdentity%`).

## B. Can anything from outside end up as who somebody is? (doubts 1, 4, 6)

Not in what is built. In the plan, four ways, each to be closed in words:

| | Way | Rule to add |
|---|---|---|
| F2 | `add route "/u/%Identity%"`: a value in the path becomes a variable, and the program's own variable stands before the system's (doubt 4). The visitor picks it. The same for `%MyIdentity%`, `%!user…%`, `%user.id%`, and `%user%`, which `LoadUser` or the page reads | a path value's name is one plain new name: no `!`, no dot or index, not `Identity`/`MyIdentity`. And the values are set **before** the `before request` events, so an event's `write to %user%` wins |
| F3 | unsigned request: decision 64 makes `%Identity%` the caller in a System goal. If "no caller" falls back to today's answer, every anonymous visitor is the app itself | unsigned: `%Identity%` and `%!user.identity%` are empty, also in a System goal, never the app's |
| F4 | nested signatures: the read verifies every layer, so a body can carry Alice's signed Data inside Mallory's | the caller is the signer of the outermost layer only; a body that is a signed Data **and** an `X-Signature` is a 400 |
| | doubt 4's own proposal (`identity` a read-only member) | agreed. `set %Identity%` shadows only the setter's app, and no request can write it once F2 holds |

Doubt 1 holds as an attacker reads it: the event's `%user%` is per request's app. Doubt 6: the request's life being
the server's is right; see F8 for `in parallel`.

## C. What "What a signed request is" is missing

- **F1:** what tells a request's signature from any other.
- **Both properties required.** A signed Data without method and address is no request.
- **The address:** scheme, host, **port**, path and query; how each is compared (host case, trailing dot, default
  port); the server compares the canonical form it routes by, made by the same one maker.
- **`X-Signature` signs exactly one thing:** the body's hash, or nothing for no body. Otherwise a signed Data made for
  something else is carried in the header.
- **`Content-Type` is not signed.** The hash covers bytes; an unsigned header says how they are read, so
  `%!user.data%` can be made to differ from what was meant. Put the content type among what is signed.
- **Headers and cookies are not signed.** The identity vouches for none of `%!user.header%`, `%!user.cookie%`.
- **Replay across a restart or a second process:** used nonces are in memory, so a request is good again for the rest
  of its 5 minutes. State it, or refuse signatures made before the server started.
- **A setting must not switch the check off.** `signing` has `nonce = ignore`, read from the reader's context, and the
  sixth addition makes a sub app inherit its maker's settings. A request's check never reads it.

## D. What "What must hold" is missing

| | |
|---|---|
| F5 | **The types a body may name.** Run: a signed body's `{type: path}` arrives as a live path, and `file.read(Path=%p%)` reads the server's file. A `path` also answers about disk or web when asked (`if %user.data.x%`; an http one asks the web, by reading, not run). `variable`, `goal` and a `template` mark arrived as plain text; `file`, `url`, `image`, `action` from a text were refused. A request's body should make an allow list of types (text, number, bool, datetime, list, dict, binary), at every depth. Everything signed by *anybody* is still untrusted |
| F6 | **A guard must cover what it looks like it covers.** A goal pattern `/order/**` doesn't match `/order` (by reading `path/Glob.cs`). With the same matcher, `before request to /admin/**, require signature` leaves `add route "/admin"` open. It must also ignore case. And a `.pr` that is gone for a moment (a deploy that removes and writes) lets the next goal of the name run, such as the os's behind an app's stricter copy |
| F7 | **Stage 2 comes before signatures.** A POST without `no signature` is refused from the first stage that takes a request, not from stage 3 |
| F8 | **Cost per caller.** The 30 s covers reading the body, the check and the goal; a compressed body is counted unpacked; `X-Signature` and the nonce have a length; a `call … in parallel` from a page doesn't outlive the timeout and the turn without a bound. Anybody can make keys, so used nonces grow with the request rate (the cache has no size limit) |
| F9 | **`cache for 10 min` across visitors.** The key is the actor's name (`User` for everyone), the goal, the step and what the step is given. It holds nothing of what a called goal or a rendered template reads: `call Profile, cache for 10 min` gives one visitor another's page (by reading `action/this.Fingerprint.cs`) |
| F10 | **`developer` under `--debug`** (68): a public server run with `--debug` makes every visitor a developer, who sees the whole error. Say so where it is decided, or keep `--debug` out of a request's user |
| F11 | **Cookies.** The plan says nothing of `Secure`, `HttpOnly`, `SameSite`. Default them on |
| | **Fails closed:** `before request, call LoadUser` runs on an unsigned GET with an empty identity; the query must match no row |

## Smaller, in the branch

- `webserver.require(Signature=%flag%)` with a false flag passes (codeanalyzer saw it; stage 3). At run, a require that
  requires nothing should refuse.
- An address from a variable is kept as its words (the coder's point). Stage 2 must refuse one that doesn't start with
  `/`, or `%page.url%` could be read as one value segment and answer every one-part path.
