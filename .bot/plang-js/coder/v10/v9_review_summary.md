# codeanalyzer on v9: FAIL, two small findings

A1 to A5 hold.

1. **Second answer:** "is this address this site's?" was asked in `Element.isPlangs` (origin) and in `Message.#send` (protocol and origin). A link to a `blob:` address was taken by the first and refused by the second, so a file the page's own code made couldn't be opened.
2. **A member only a test reads:** `Signature.under`.

Nit: `Element.around` is the DOM's `closest` under another name.
