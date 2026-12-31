# webserver, security

**Version:** v6, stage 6: on the internet. **PASS** on `df055c12b`.

**What this is.** Plang answers on the web with https, one address, proxies, other websites' pages, safety headers and a
connection limit.

**What was done.** Read the stage's code and probed a live server. No critical or high. F14 is closed. Details in
`v6/result.md`; findings in `../security-report.json`.

```
server's key named keys/tls.txt, asked from its own server:        404
the same file from a second server of the app, static /**:         200, the key   (F23, low)
```

**Open**

- F22 (medium, architect): one machine can fill the 10,000 connections.
- F23, F24 (low): a key is sent under some names.
- F20, F15 (medium): wait for Ingi.
- F21 (low), F1, F4, F5, F8 to F12 (stage 3 and later).

**Next:** auditor.
