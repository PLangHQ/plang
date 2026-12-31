# For the test designer: stage 6 of webserver, on the internet

Stage 4 is through (f73799fa1): a server answers with goals and files, over http. This stage gives it https, port 80, `www.`, the safety headers, `proxy`, `origin` and a limit on connections. A start step with a certificate answers `NotBuiltYet` today, so the tests are red before the code. Branch `webserver`. Stages 3 and 5 come later, so nobody signs anything here, and a refusal is a status with no page.

**Read first:** `start.md` beside this file: "On the internet" and "Limits and trust" under "What the developer sees", and "What must hold". The decisions: 33 to 37, 46, 101 and 117 to 128 in `../summary.md`. The rows go on from `brief-tests-4.md`, and so do the ways of testing (`PLang.Tests/Modules/App/Modules/webserver/ServerFixture.cs`).

## Write

**1. The plang tests:** the three rows under `Internet` in `test/plan/webserver/start.goal`, each at the path the index says, in words as a developer writes them, and one more, with its comment in the index: `module/webserver/setting/Origin`, a page of another website may post here only when the app has named it. The `.pr` files are the builder's.

- `OneAddress` starts `host plang.test` with a certificate on port 0. Its `on start` goal says `set %!webserver.setting.http.port% = 0`, and the test reads `%server.http.port%`. It asks that port, with `Host` as `plang.test` and as `www.plang.test`, and doesn't follow the redirect. plang's http can't be told to trust a made-up certificate, so what goes over https is in C#.
- `SafetyHeaders` goes over http: the two that are there without https, and one changed.
- `Proxy` and `Origin` go over http.

The certificate and its key are made up, for `plang.test`, `www.plang.test` and `localhost`, good for 100 years, beside the test, in a file whose name says it is a test's. It is the only key in the tests: nothing real, ever. The C# tests make their own as they run.

**2. The C# tests:** the table. Where a row holds several cases, they are one test with arguments.

| # | What | Must |
|---|---|---|
| **The certificate** | | |
| 76 | a certificate with its middle one in the same file, and its key | https answers, and the visitor is sent both |
| 77 | a file that isn't there, one the app may not read, one that is no certificate, no key named, a key to another certificate, a key locked with a password | the step fails, naming the file. Nothing of the key is in the error, and no port is open |
| 78 | one that has run out, one that isn't good yet, one for another name | the server starts, and the `error` channel says it once |
| 79 | renewed while it runs: both files; the certificate first and the key a moment later; one that doesn't read; one that is gone | the new one within a second or so; the old one until the two fit; the old one, for the last two. The `error` channel says it once for a change, not at each connection |
| 80 | the file is a link, and the link is moved to another file: in the app; out of the app, with no permission for it | the new one; the old one, with nobody asked, and the `error` channel names the place that needs the permission |
| 81 | the key in the app's folder, under `add static route "/**"`: its address, another way to write it, a link to it | 404 |
| **Plain http and `www.`** | | |
| 82 | on the plain port: `/a/b?x=1&y=%20`, a HEAD, an address with no route, a POST with a body | 308 to `https://plang.test:<port>` with the path and query as they came. The POST's body isn't read |
| 83 | on the plain port: `//evil.test/x`, `/\evil.test`, `GET http://evil.test/x`, an address that doesn't read | never sent to another host than the server's own; the last a 400 |
| 84 | a redirect of this kind, with `before request`, `before request to /**` and `after request` bound | none of them runs, and no app is made |
| 85 | which plain port is asked for: port 443; port 8443; port 8443 with the setting; no certificate (by a made-up `IWebserver`, so no test needs port 80) | 80; none; the setting's; none |
| 86 | the plain port is taken | the server runs, and the `error` channel names the port |
| 87 | `stop webserver` | both ports are closed |
| 88 | over https: `www.plang.test`, `WWW.Plang.Test:<port>`; and `plang.test` on a server whose host is `www.plang.test` | 308 to the server's own host |
| **Another name** | | |
| 89 | a server with a host, asked as `evil.test`, `plang.test.evil.test`, `www.www.plang.test`, by its number, with no `Host`; as `plang.test.` | 421, no goal and no file; the last one is answered |
| 90 | a server with no host, asked as `localhost`, `127.0.0.1`, `[::1]`, with a port and without; as `evil.test` | answered; 421 |
| 91 | `host 0.0.0.0` | any name is answered, and none is a `www.` |
| **A proxy** | | |
| 92 | `X-Forwarded-For` and `X-Forwarded-Proto` from an address nobody named | believed in nothing: `%!user.ip%` is who connected, `.proxy` is empty |
| 93 | from a named one: `2.2.2.2`; `1.1.1.1, 2.2.2.2`; `2.2.2.2, 10.0.0.2` with `10.0.0.2` named too; the header twice; a v6 address; one with a port; a word that is no address; nothing | the last address that isn't a named proxy, so what the visitor wrote before it is never believed; the proxy's own when none reads. `.proxy` is who connected |
| 94 | the setting as one address, as a list, as `10.0.0.0/8`; as `abc` | each holds; the step that sets the last one fails |
| 95 | `X-Forwarded-Proto: https` from a named proxy, to a server with no certificate; from one nobody named | a cookie is `Secure` and `Strict-Transport-Security` is there; neither |
| 96 | any `Host`, from a named proxy | answered |
| **Another website's page** (`Origin`) | | |
| 97 | a POST to a `no signature` route: with no `Origin`; with the server's own | the goal runs |
| 98 | a POST, a PUT, a DELETE with another website's; with `null`; with the right host and another port | 403, the goal doesn't run, and the `error` channel says which website asked |
| 99 | a GET with another website's | the goal runs, and nothing in the answer lets that page read it |
| 100 | a named website: a GET, a POST, a file, a 404, a 413, a 500 | `Access-Control-Allow-Origin` says that website and never `*`, `Access-Control-Allow-Credentials` is `true`, `Vary` has `Origin` |
| 101 | an OPTIONS that asks before a POST: a named website; another; an address with no route | 204 with the address's methods and the headers asked for, no goal, no event and no app; as an OPTIONS is answered today, and nothing that lets it through; 404 |
| 102 | named as `HTTPS://App.Plang.Test/`, as `https://app.plang.test:443`; asked by `https://app.plang.test.evil.test`, by `http://app.plang.test` | the same website; not it |
| 103 | the setting as `*`, as `app.plang.test` | the step that sets it fails, and says what to write |
| **The safety headers** | | |
| 104 | a page, a file, a redirect, a 404, a 413, a 500, a 503 | `X-Content-Type-Options: nosniff` and `X-Frame-Options: SAMEORIGIN` on each |
| 105 | over https; over http; the 308 on the plain port | `Strict-Transport-Security: max-age=2592000`; not there; not there |
| 106 | `set response header "X-Frame-Options" to "DENY"`, in a goal and in a file's guard | that one, once, and the others as they were |
| **Connections** | | |
| 107 | `connection.concurrent` 2, and a third visitor; then one leaves | the third is closed with no answer; the next one is answered |
| 108 | held memory after 3,000 https connections, each a new one, against after 300 | doesn't grow |

## Leave

Pages for the refusals (stage 5), signatures, a reload, http/2, who may open how many connections (35), and Kestrel's own times for a visitor who connects and says nothing.

## Good to know

- Rows 83, 88, 89 and 90 need a request no .NET client changes on the way: write it to a socket.
- Row 79 waits for what happens, never for a second to pass: ask until the new certificate is there, with an end to it.
- Every test takes port 0. None needs port 80 or 443, or a name the machine can look up.
- A row that can't be tested as it's written, or two that collide: tell me, and go on with the others.
- Look for what I've missed. This is where strangers come in.

## When it's done

Commit, push, and send `ph-architect-webserver` the hash, how many rows have a test, and which don't. About an hour. If it looks like much more, tell me what takes the time.
