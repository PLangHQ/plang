# option-read: security review, v1

Code judged: 71ffec8a5, diff from runtime2 d26355f4e.

1. terminal: what runs, where and with which environment in a trusted or clean start.
2. View.Option / View.Given: secrets sent and secrets in errors.
3. permission.give, signing, crypto.verify, snapshot.resume: empty or unreadable options.
4. on.error, on.cache: the cache key.
5. call.clause: who is running.
