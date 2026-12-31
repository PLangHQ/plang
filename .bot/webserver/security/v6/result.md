# security v6: webserver stage 6, on the internet. PASS

Judged `df055c12b` (code `5c23a0868`). Linux only. Probes: a throwaway test on `ServerFixture`, removed. The full gate is
the coder's and was not run again. Semgrep: 29 findings, none in the webserver module, the cookie or the setting file.

## The brief's questions

**The key.** Read through the gate, as characters that are cleared; .NET's own message about a bad key is not passed on;
no plang member holds it. Its own server answers 404 to it by its name, in another case, through a link to the file or
to its folder, and with `%2F` (run). It is sent under some names: F23, F24. A copy or a hard link is sent (known). A
goal's `write out file` can send it, which is the developer's own say.

**Who asked, https, the name.** `X-Forwarded-For` and `-Proto` are read only when the one that connected is in `proxy`;
the address is taken from the end. The name is judged once, before the path, the route and any app. A server on this
machine takes only `localhost` and loopback numbers.
A named proxy is believed about both, so it has to set both headers itself: one that passes the visitor's own on lets
the visitor pick their address. That is how these headers work; docs should say it.

**The redirect.** It is the server's own `scheme://name:port` and then a target that must begin with `/` (any other is a
400 before the redirect). No header of the visitor's is in it.

**Another website's page.** Its POST is a 403 before any event or goal, `Origin: null` too; CORS headers go only to a
named one. It can send a GET with cookies and not read it, as ruled (124).

**The connections.** A connection is counted before TLS. F22 is what one client can do with that. What each holds in
memory I did not measure.

**F14.** Closed: there is a limit. What it leaves is F22.

## Open

| F | Severity | What | Whose |
|---|---|---|---|
| 22 | medium | One machine can take all the connections; a silent one is held 131 s on the plain port | architect |
| 23 | low | A second server of the app sends the first's oddly named key | coder, next stage |
| 24 | low | `privkey.pem.bak`, `key.pem~` are sent | architect (127) |
| 20, 15 | medium | A guard that only sets a status; `cancel` with a step after | Ingi |

Nothing here blocks the stage.
