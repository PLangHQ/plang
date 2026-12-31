Data — the signed data to verify, exactly as the step names it (`verify %signed%` verifies %signed%). Returns a bool; a `write to %x%` keeps it.
Contract — what the signature must assert, one or more, always a list, only when the step names one (`with contract 'x'`, `with contract ['C1','C2']`). Left out otherwise.

- signing.verify checks a signature (and its contract). Checking a value against a digest — `verify %content% against %hash%` — is the crypto module's verify, not this. This module is only about signed data and its contract.
