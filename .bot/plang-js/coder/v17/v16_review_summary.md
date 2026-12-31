# Review of v16 (codeanalyzer v16): FAIL

1. **Major:** a held click was of the node that was hit. A `before` that rewrote the button's text took that node away, and the form was never sent, with no word said.
2. **Major, from stage 1:** an entry of a list or dict in a signature's layer was read as a dict. A signed `call` in an event called nothing, and its signature was written over the page.
3. **Minor:** four guards no test held: a click the page cancelled, the `requestSubmit` branch, `isNavigation` of a form and of the page.
N1 to N3: notes, not blocking.
