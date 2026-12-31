# webserver stage 6: on the internet (v15)

From `brief-stage-6.md`, decisions 117 to 131, rows 76 to 108. Baseline: the gate on 0e0b9a8b1 (one red, `ATeachingFileThatCantBeRead_…`, red before the branch).

## Commits, in order

1. runtime2 merged in (7df3d8fa0).
2. What stage 4 left: `answer.Cut` on an ended answer; `Send(user)` becomes `Give`; `Unlisted` refuses a waiting question; the index's name.
3. The stage.

## Shape, and the pattern each part follows

| Part | Where | Pattern |
|---|---|---|
| the certificate | `type/certificate`: its two paths, what TLS presents (`SslStreamCertificateContext`, made once a certificate), whether it changed (asked at most once a second), what a browser minds, whether a place is its key | the value answers; the first asker loads it |
| https in Kestrel | `UseHttps(TlsHandshakeCallbackOptions)`, each connection asks the certificate. It needs `ApplicationServices` with Kestrel's metrics, an internal type: taken from ASP.NET's own registration (`UseKestrelCore`), no host started | the provider's file only |
| both ports | two listeners of `IWebserver.Listen`; a message says whether its connection was https. A server with a certificate and a message that isn't: the plain port | one door |
| the name | `type/host`: a host as a value; the server's says what an asked one is to it: its own, its `www.`, another | one question, one answer |
| who asks | `type/ip` is made from the message and the proxies; `request.IsSecure` settled with it | a birth fact |
| a proxy, an origin | types of the module's own, made by the setting that holds them, which refuses what they can't be | a type per kind |
| headers on every answer | the answer holds them beside what the program says; put in where the head is sent | one door |
| connections | one count, the server's, which both listeners ask | whoever numbers it finds it |
| keys | beside `IsGoal` in `route/static/file` | one question, one answer |

Nobody is asked for a permission at a renewal: the permission module is asked first (`permission.check`, no event), the gate only once that says yes.

Order in a request: settings, who asks, the plain port, the name, the path, the route, the website that asks, the signature, the size.

## Settled by me, to be read

- A server on `0.0.0.0` has no name to send anybody to, so it opens no plain port.
- From a named proxy `www.` isn't sent on: any host is answered (row 96).
- Kestrel itself answers 400 to an HTTP/1.1 request with no `Host`, with two, or with one that is no host (three of row 89's cases), before the server is asked. See `result.md`.

## Tests

The stubs' bodies, the five later rulings, mutations for rows 81, 83, 89, 90, 92, 93, 98.
