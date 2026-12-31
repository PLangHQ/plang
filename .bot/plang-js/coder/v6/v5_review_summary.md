# Review of v5, codeanalyzer v4: FAIL

Judged `4f18b958f`. All thirteen earlier findings fixed. Four new:
1. An answer's error is still wiped when a later line that isn't a whole page takes its asker away (a form inside its own `plang-target`).
2. Several errors read in reverse order.
3. and 4. Two guards that fail silently have no test: `isConnected` in the screen's writer, `first !== this.#shown` in the page.

Not counted: a `<script for event src>` holds the answer back.
