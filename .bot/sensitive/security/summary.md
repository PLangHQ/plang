# security on `sensitive`

**Version:** v2 (the full pass, code d105caf2c). **Verdict: PASS.**

**What this is:** a secret is used as what it is, or the step stops; only a showing gives `****`. A step that names one
sends its characters to a server, a file or a program.

**What was done:** v1 checked the design (sign ruling, stored-secret leak, rulings 43/45, redirects 77). v2 ran the
whole table on the built branch against runtime2: `v2/result.md`, `v2/verdict.json`, `../security-report.json`.

**Open:** two Low with the architect (a setting filled from a variable sends the secrets inside it; an unread `.plang`
file writes its raw bytes) and a C# cast message for a secret as an llm message's role or images. Not run: a window, a
parent app, http→https.

**Code example**

    set %!http.request.setting.defaultheaders% = %form%    → sends form's secret
    post https://x, headers=%form%                          → stops
