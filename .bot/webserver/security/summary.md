# webserver, security

**Version:** v5, stage 4: files. **PASS** on `e36b19f32`.

**What this is.** Plang answers on the web with the app's own files (`add static route`, `write out file`), and a goal can
guard them (`before request to /video/**`).

**What was done.** v4 failed the stage on F19: on Windows and macOS another spelling of a guarded file's name passed the
guard. The coder's fix sends a static file only by its name as the disk has it. Read, and the file test classes run on
Linux (there is no Windows or macOS here). Details in `v5/result.md`; findings in `../security-report.json`.

```
GET /video./film.mp4      was: guard /video/** misses, video\film.mp4 is sent      now: 404
```

**Open**

- F20 (medium, architect): a guard that only sets 403 sends the file.
- F15 (medium, Ingi): `cancel` with a step after it.
- F21 (low, architect): a folder is listed at each request for some files; a disk member would avoid it (locked core).
- F14 (stage 6), F1, F4, F5, F8 to F12 (stage 3 and later).
