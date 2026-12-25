# security: where a secret goes on a redirect (read at 97dfdc51c, nothing run)

Who matters here: not a hostile named server (it has the secret already and can send it anywhere), but an honest one
that redirects: a moved API, a storage or CDN hand-off, an open redirect an outsider can steer.

## 1. The line: origin, with one exception

A request holding a secret follows to the same scheme, host and port, **and from http to https on the same host,
default port to default port** (the secret already crossed in clear; https is stronger). No subdomains: who answers on
a subdomain is often someone else, and plang has no list of which are the same owner's.

- Compare every hop with the address the step named, not with the hop before (A → A → B must stop).
- "Holds a secret" is what was written: url, a header (the step's, the defaults, plang's llm key), body or form.
- `AllowAutoRedirect` can't be asked per hop, so plang follows by hand for such a request. From what I know of .NET,
  the hand-written loop has to keep what the client did: no https → http, `Authorization` dropped, the max count, 303
  to GET, 301/302 POST to GET.
- The error says the redirect wasn't followed and names **only the origin**, never the whole `Location` (it may echo
  the secret). The origin is the server's choice, so the text should not read as advice to send the secret there.

## 2. `!Url`

The rule doesn't close it: a same-origin `Location: /x?k=<header secret>` is followed and kept in clear
(`Default.cs:528`, the last `RequestUri`). Low. Cheap to close: a request that held a secret keeps the address the step
named, as shown, in `!Url`. It is no defence against a server echoing the secret in a body or a response header.

## 3. The other senders

- `request`, `download`, `upload`: one client (`SendHttpAsync`), so the same rule, in that one place.
- llm calls go through the same module: covered if the key header counts as a secret. A provider with its key in
  `x-api-key` would otherwise send it on; `Authorization` is dropped by .NET.
- **A second client, not in the question:** `type/item/path/http/this.cs`. `save %key% to https://host/x` writes the
  real characters (`Save`, `View.Send`), and `FollowRedirect` sends the body again to the new host on 301, 302, 307 and
  308. It asks permission for the new url, but the question doesn't say a secret goes with it, and an earlier broad
  grant asks nothing. Same rule there: Medium.
