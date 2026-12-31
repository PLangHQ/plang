# coder v7: codeanalyzer's third round on stage 2a

Patterns: one question, one answer (12) and one door (7). Three rounds found an error lost at three places, since "which errors are there, and whose" was read from the DOM at one place and held by the message at another.

- The screen holds its errors in one list, `app.screen.error`: each with what it is shown as, who asked, and the answer it is part of.
- An ask clears by the list, on the page or not. A write puts its answer's errors back, by the list. A new page drops the others', from the list.
- An event's failure goes through the same door, with the answer it is part of.
- A test for each finding, seen red; each rule of the list removed once, seen red.
