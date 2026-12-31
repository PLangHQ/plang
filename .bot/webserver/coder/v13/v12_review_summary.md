# What was said of v12

- **Codeanalyzer v11: pass.** Two small ones for the next stage's coder: `answer.Cut` aborts an answer that has ended; `request` has two `Send`s.
- **Security v4: fail, on F19 (high), mine.** A guard reads the letters of the address, the disk opens a file by other letters too (`/video./film.mp4`, `/VIDEOS~1/…`, `/C:/…` on Windows, `ß` for `ss` and `ﬁ` for `fi` on macOS). So the guard is passed. Read, not run: we have neither.
- **F20** (a guard that only sets 403 sends the film) and **F15** are the architect's and Ingi's.
