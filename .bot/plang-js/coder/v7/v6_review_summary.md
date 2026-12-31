# Review of v6, codeanalyzer v5: FAIL

Judged `19bc487d3`. The four earlier findings are fixed. Three new, all about errors:
1. An event that fails, of a call that came in an answer, is still wiped by a later line: the answer never hears of it.
2. An error that is off the page while a part's script loads isn't cleared by an ask, and comes back.
3. An asker's errors are found by where they stand, so a part put between loses them: they pile up, or read out of order.

Open for the architect: whether a page's own script that calls a goal is "the next ask".
