# Review of v1 (codeanalyzer, on 81280d25d): FAIL

Blocking: (1) a null property is read and written by the dict's entry rule, so it becomes a dict; (2) a database that answers late gives the user a new key; (3) `Store.add` overwrites in memory; (4) a deleted source leaves its built `.js`.
Small: (5) `Null.create` passes any value through; (6) `Error` is filled after it is made; (7) two names; (8) `cdp` rebuilds a caught Error.
Nits: depth under a signature, `data.signature` writable, base64 and number grammar twice, `Identity` two things, a no-op in the page's test helper. Test gaps on Error, status, nested kind, `NoPrivateKey`.
