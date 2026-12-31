# Review of v11 (codeanalyzer v10): FAIL

1. **Major:** an event's run cleared the element's errors as if the person had asked, so an error of a submit or click vanished when its events ran after it.
2. **Major:** a late `navigate` (or `step`) moved the address under a page it doesn't belong to; only content asked whether the person had gone on.
3. **Minor:** "what an entry says, or why it can't" was written three times, and a bool was compared by its letters.
4. **Nit:** an `event` on `submit` of a button bound and never ran, silently.
5. **Nit:** `around` is the parent.
6. **Nit:** a comment in the element tests told history.

Also asked: what is the C# sweep's growth, 145.7 s against 130.0 s?
