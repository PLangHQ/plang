# Review of v7, codeanalyzer v6: FAIL

Judged `ba25a9f2f`. The error list is at the root and the three earlier findings are fixed. It moved two things that worked before:
1. An error that a script of the answer takes off the page is not put back.
2. Back is taken for the page's own code, so an error whose asker is gone stays, and back's own stacks on it.

Nits: a name in `Element.stand`; `ErrorList.clear` asks `covers` twice.
