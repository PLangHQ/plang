# sensitive 77, 78, 79 at bc7f76e36: no secret gets past; NEEDS WORK on one small crash

## Run by me
- Sweep: 1 red of 2922 in Modules (the teaching file); the other suites green. No recorded llm answer or `.pr` changed.
- The module against a fake handler: secret headers by eleven names, ten `Location`s, A → B → A, bodies with a secret
  (307, 303; other and same origin), files sent again, a download, the step's `Timeout` on the second hop, ten hops.
  Four `Location`s against a real socket, also at 7b961b59a.
- The path client: `file.save` over 301, 302, 303, 307, 308, with and without a secret, same and other origin; five
  ways to fail after a redirect.
- Mutation: the client's infinite `Timeout` removed; reverted.
- Bench (birth, request, ptest) in band.

## Findings

**1. Low: a secret header named like a content header crashes the redirect it should be left out of.**
```
set header "Expires: %password%", server answers 307 to another host
-> ServiceError InvalidOperationException: Misused header name, 'Expires'
```
Run for `Expires`, `Allow`, `Last-Modified`, `Content-MD5`, `Content-Location`. `Hop` removes by name from
`hop.Headers` whatever isn't in `IsContentHeader`'s six, and .NET throws on a content header's name there. Nothing
leaks (nothing is sent on), and on the first request these names weren't sent either. Fix: remove where the header
is, not where a list says.

**2. Low: "only the origin" still carries what a server writes into the host.**
```
save %password% to a url, the server redirects to http://<the password>.invalid/
-> NetworkError: Network failure reaching http://zq7xk-secret.invalid
```
`SecretRedirected` names the same origin, by reading. It takes a server that already has the secret and wants it in
your log. Whether the host is worth hiding is the architect's.

**3. Low: a `Location` that isn't http answers as plang's own failure.** `ftp:`, `mailto:`:
`ServiceError NotSupportedException` (500); at 7b961b59a, where .NET followed, `HttpError`. No address in either.

## Your questions
- **What .NET did:** beyond 3, nothing I found. A form, a multipart and a file are sent again whole; a download
  follows with the secret header left out; a `Timeout` of 1 s ends the second hop at 1.0 s. Progress and the status
  rules are in the coder's 40 tests.
- **A secret header missed:** none found. Sent and shown are equal only for a secret holding its own mask, which is
  refused before sending (by reading).
- **A → B → A:** nothing dropped comes back, and `!Url` is the step's.
- **The path client:** all 20 right: a body with a secret stops at another origin on 301, 302, 307, 308; 303 goes on
  without it.
- **Memory:** of ten requests, two alive at the last. The path client keeps each hop's until the last answers (it
  recurses), at most five.
- **The timeout test:** keep it. With the line removed both arms go red. I know no way through the door that doesn't
  wait 100 s. Note that the path client (`path/http/this.cs:56`) still has its 100 s: it has no step `Timeout`, so
  that is its only limit.
- **Another error with the whole address:** not among nothing answering, a bad scheme, a loop and a 404 (none showed
  it); the bad host above does. By reading: a handler on permission denial is handed the whole path, as the question
  is (79). A signing failure on a later hop: not run.
