Value — what to encrypt, as the step names it. A `write to %x%` after the step keeps the encrypted value.
Key — who can open it, only when the step says: `with key 'alice'` is one of the app's keys by name; `for %friend%` is the variable holding a friend's key. Left out for the app's default key.
Password — only when the step says `password`; then there is no Key.
Algorithm — only when the step names one (`with <algorithm>`). Left out otherwise.
