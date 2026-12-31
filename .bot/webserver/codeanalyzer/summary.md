# codeanalyzer: webserver

**Version:** v14. **Verdict: FAIL. Next: coder.** Judged 54298e8e90 (code: 5236b924c). Nothing for the builder.

**What this is:** stage 6 of webserver, on the internet: https certificate, plain port, one name, proxies, other websites,
safety headers, a connection limit. Stage 4 passed at v13.

**What was done:** read the touched files, ran the stage's C# tests (no failures) and the plan's plang tests (43 of 43),
probed, benched birth and request.

**Open** (details in `v14/report.md`):

1. Blocking: writing `%server%` or `%server.http%` fails once there is a plain port.
2. A server at an IPv6 address behind a proxy refuses its own pages' POSTs.
3. A proxy written `::ffff:…` is accepted and never believed.
4. Small: the asked name read twice, `IsSecure` not settled once, a few names.
5. For the architect: stage 6 adds 44 KB to a root app's birth; no decision names it.

**The fix's shape** (checked to make 1 go away, though a type of the module's own is better):

```csharp
[Out] public override int Port => _port;   // code/Kestrel.cs: the override carries no tag today
```
