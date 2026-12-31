# security v4: stage 3a

**Verdict: PASS** on `f54c857304`. No critical or high. One medium and two low, all open. Details in `../../security-report.json` (findings 4 to 6).

## Finding 4 (medium): a waiting `before` on a click does not stop a submit button

Probed in Chromium with a real mouse press. The form is `<form action="/order" method="post">` with one button.

| Case | Requests |
|---|---|
| no event, no guard | POST /order |
| page's `on.click.before(() => false)` alone | none |
| server's `before click` that calls /check, which fails | POST /check, **POST /order** |
| the same, plus the page's `() => false` bound after it | POST /check, **POST /order**; the guard never runs |

The coder noted the first half in `coder/v11/result.md` ("too late for what the browser does itself"). The last row is new: one server event takes away the page's own guard. The probe was temporary and is removed.

An event whose actions need no network (an element verb only) finishes before the browser's action on a real click, so it can look right in a test.

## What held

- `navigate` and `call`: another site, `data:` and `blob:` refused before signing.
- Verbs, moments, types: fixed lists, looked up in a Map or by comparison. Error text is written as text.
- Depth 16 for calls (my v2 note), with no fan-out once it is hit.
- Reader depth 64 still covers the lazy values.

## Not done

- semgrep: 29 findings, all in C#; stage 3a changes no production C#. I did not compare them one by one.
- No full test run (the coder's gate is on `cfec287e11`).
- Findings 5 and 6 are read from the code, not probed.
