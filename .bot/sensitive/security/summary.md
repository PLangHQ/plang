# security on `sensitive`

**Version:** v4 (what moved in 80fba9e53: archive, page, app link, http body, program pipe: `v4/result.md`; v3 was 91
and 93 again). **Verdict: PASS.**

**What this is:** a secret is used as what it is, or the step stops; only a showing gives `****`. A step that names one
sends its characters to a server, a file or a program.

**What was done:** v1 checked the design (sign ruling, stored-secret leak, rulings 43/45, redirects 77). v2 ran the
whole table on the built branch against runtime2. v3 ran 91 and 93 again after they were built: `v3/result.md`,
`v3/verdict.json`, `../security-report.json`.

**Where it stands:** the setting finding is fixed. The unread `.plang` file is accepted until the file format work (97).
Three notes, none open: a C# message for a dict with a secret as a message's role or images; a
`NullReferenceException` after the read's error when a failed value is written to a whole action setting; a plang file
read and set whole onto a setting is taken (97). Not run: a window, a parent app, http→https.

**Code example**

    set %!http.request.setting.defaultheaders% = %form%                          → stops, names form.password
    set %!http.request.setting.defaultheaders% = {Authorization: "Bearer %pw%"}  → taken, sent
