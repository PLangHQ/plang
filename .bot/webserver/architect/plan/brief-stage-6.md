# Stage 6 of webserver: on the internet

For the coder, the builder, codeanalyzer and security. Stage 4 is through (f73799fa1). Stage 3 waits for the signature branch and stage 5 for Ingi, so this one goes first (117). Nothing is merged into runtime2 after it, and docs isn't in it.

**Read first:** `start.md` beside this file, whole; the coder copies it over `test/plan/webserver/start.md` first. The decisions are in `../summary.md`: 117 to 131 are new, and its table "Stage 4 is through" has the rulings. The rows below are in `brief-tests-6.md`, and the test designer has written their tests.

## Coder

**First, each a commit of its own:**

1. **Merge runtime2 in** (7df3d8fa0 or later: the database module). `goal.IsCached` is a method there now, and a root app runs its `Setup.goal` as it starts: a server's app and a request's app don't. Where the two disagree about what the code should do, ask.
2. **What stage 4 left:** `answer.Cut` on an answer that has ended does nothing, and still lets go of a write that stands still; two `Send`s on `request` that mean two things; `Unlisted` answers a question that waits as `Allowed` does; the index called `at`.

**Then:**

3. **The certificate** (118, 119, rows 76 to 81) is a type of its own, `type/certificate`: it reads its two files through their paths, so the gate judges them, and says itself whether it has changed and whether it can be used. The step is the first who asks it. The key's text is never kept, told or logged. The visitor is sent the middle certificates too. What makes a connection's certificate is made once for each certificate, not for each connection (row 108).
4. **The plain port and the one address** (120, 121, rows 82 to 88). It is answered before a route is looked for, and before an app is made.
5. **Which name was asked for** (122, rows 89 to 91): asked once, in one place, and the redirect for `www.` is one of its answers.
6. **A proxy** (123, rows 92 to 96). Who asked and whether it was https are the request's to answer, settled once as it is born. Whoever asks the server's `IsSecure` for a request's sake asks the request.
7. **Another website's page** (124, rows 97 to 103). The headers go with every answer to a named one, an error's too.
8. **The safety headers** (125, rows 104 to 106), in the one place a head is sent.
9. **Connections** (126, rows 107 and 108).

The new settings are the module's own: `http.port`, `connection.concurrent`, `proxy`, `origin`. A value one can't take is refused by the step that sets it. `code/Kestrel.cs` stays the only file that knows ASP.NET. Look up how Kestrel takes a certificate for each connection with no ASP.NET host around it, rather than going by memory; `IWebserver` is the module's, and may change.

**The tests** (c0835aae0) are stubs in `CertificateTests`, `PlainPortTests`, `ServerNameTests`, `ProxyTests`, `OriginTests`, `SafetyHeaderTests` and `ConnectionTests`, so you write each body to check everything its comment says. None is removed, renamed or made weaker; if a comment is wrong, ask. Five things were ruled after they were written, so you add a case for each:

- **Its own website, behind a proxy** (129): a POST with `Origin: https://plang.test` to a server on http that is asked as `plang.test`; and one asked by another `Host`, from a named proxy. The goal runs, for both.
- **Keys** (127): an old `privkey1.pem`, a `.KEY`, a `.pfx` and a `.p12` under `/**` are a 404.
- **`Host: plang.test:1`** is answered (130).
- **The plain port, asked by another name** (130): 421, and never sent on. A name in the request's first line counts as the one asked for.
- **One count for both ports** (131).

If it needs a member on the locked core, internal ones on `app`, `path` and `file` too, stop and ask.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

## Builder

- Build the four new plang tests.
- Three times each, live: `start webserver, host plang.is, port 443, certificate "…", key "…", on start call X, write to %plang%`; `set %!webserver.setting.proxy% = "10.0.0.1"`, and with a list; `set %!webserver.setting.origin% = "https://app.plang.is"`; `set %!webserver.setting.http.port% = 8080`.
- A step that comes out wrong: read the whole prompt before you add a sentence.

## Codeanalyzer

The files the stage touched, whole. In particular: is a name, a proxy and an origin each judged in one place; does the certificate answer for itself; is anything made for each connection that could be made once. The bench for a birth and a request against your last row (036c9c614), told apart from what the merge of runtime2 brings, and held memory over https (row 108).

## Security

- The key: where can it be read, by a visitor, in an error, a log or a debug dump?
- Can a visitor be believed about who they are: their address, their https, the name they asked for?
- Can a visitor be sent, or send others, to another website by our redirect?
- Can a page of another website do something here with a visitor's cookies, or read something?
- What does it take to use up the connections, and what does each hold?
- What of F14 is closed?

F15 (`cancel it` with a step after it) and F20 (a guard that only sets a status) wait for Ingi.

## How much

About three hours for the whole chain. Break code to see a test fail only where a silent failure would really hurt: here, rows 81, 83, 89, 90, 92, 93 and 98. If a round starts to find only small things, say so in the verdict and pass it with a list: what is small goes with the next stage's coder.

## Questions

`verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. The chain stops, and I answer. Anything smaller you settle, and say so in your summary.
