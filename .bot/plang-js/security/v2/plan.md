# security v2: plang.js stage 2a

Review `8b926a624..ef1ab1f7d` (stage 2a, `js/plang`), code at `ef1ab1f7d`.

1. Semgrep.
2. Read what takes input from outside or signs: message, screen (elements, writer, errors), goal, call, type list.
3. Probe in Chromium anything the reading puts in doubt.
4. Re-check v1's two findings.
