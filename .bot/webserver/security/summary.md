# webserver, security

**Version:** v4, stage 4: files. **FAIL** on `ee5d9e613`, fix: coder.

**What this is.** Plang answers on the web with the app's own files (`add static route`, `write out file`), and a goal can
guard them (`before request to /video/**`).

**What was done.** Read the file-serving code and probed a live server. On Linux nothing 112 names is sent, and parts, 304
and HEAD all pass the guard first. F16, F17, F18 closed. Details in `v4/result.md`; findings in `../security-report.json`.

**Open, for the coder**

- F19 (high): on Windows and macOS another spelling of a guarded file's name passes the guard. Read, not run. Fix in
  `type/route/static/file`: the asked names must be the disk's own.

```
GET /video./film.mp4      Windows: guard /video/** misses, video\film.mp4 is sent
```

**Open, for the architect or Ingi:** F20 (a guard that only sets 403 sends the file, run), F15 (`cancel` with a step after).

**Also open:** F14 (connections, stage 6), F1, F4, F5, F9 to F12 (stage 3 and later).
