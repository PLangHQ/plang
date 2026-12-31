# webserver, security

**Version:** v3, stage 2 run 2. **PASS** on `80ce11c7b`.

**What this is.** Plang answers on the web: what a visitor sends, the answer's status, headers, cookies and redirect,
errors, and goals before and after a request.

**What was done.** Read the diff's security surface and probed a live server. Redirect and throw in a guard hold;
visitor json stays data; an error's number gives nothing. Details in `v3/result.md`; findings in
`../security-report.json`.

**Open, for the coder**

- F15: a cancel in a guard with a step after it, or in a loop, lets the page's goal run.
- F16: `before request to /product/%id%` covers nothing.
- F17: an `.xml` template goes out unescaped as xml.
- F18: a rendered `.svg` is read as a file path.

```plang
Guard
- if %x% is true, cancel
- set %seen% = true        / the page's goal runs anyway
```

**Also open:** F14 (connections, stage 6), F1, F4, F5, F9 to F12 (stage 3 and later).
