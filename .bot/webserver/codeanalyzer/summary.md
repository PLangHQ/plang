# codeanalyzer: webserver

**Version:** v15. **Verdict: PASS. Next: security.** Judged 4d6042f7e8 (code: 5c23a0868). Nothing for the builder.

**What this is:** stage 6 of webserver, on the internet: https certificate, plain port, one name, proxies, other websites,
safety headers, a connection limit. Stage 4 passed at v13.

**What was done:** v14 failed it (`%server%` couldn't be written with a plain port, and six smaller). All seven are closed.
Ran the stage's C# tests and the plan's plang tests (43 of 43), broke rows 81, 83, 89, 90, 92, 93 and 98 (each red,
reverted), benched birth and request (within the band against v14).

**Open, none blocking** (details in `v15/report.md`): a version 6 server is named `::1:8080` without brackets;
`IsKept` reads harder than it did; one repeated line in two `Create`s. For the architect: row 89's Kestrel 400s, HSTS on
localhost.

**The pattern of the fix:** a provider's object that a program sees becomes a value of the module's own:

```csharp
public http.@this? Http { get; private set; }   // was the provider's listener
```
