# Review of v4 (stage 2a), codeanalyzer v3: FAIL

Judged `d067359e8`. Seven behaviour findings, each but one part of the fourth seen in Chromium: `href="#"` replaced the page; one bad selector binding broke every form; scripts ran out of order; a server's goal call wiped the error before it; a file input tied by `form=` and an input named `__proto__` were lost silently; a link with a `*` was refused.

Eight guards could be removed with the tests green. Six smaller shape findings (8 to 13).
