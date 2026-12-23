# cleanup-errors security v3 — 86888a7e7 (38e7d6e85, contracts in the key)

**PASS.** v2's Low is fixed.

## Probe (temporary, not committed)
A cached `call Report request=%request%`, both read from `.pr` text, Report doing `verify %request%, contracts ["admin"]`:
`admin` → true; `admin` again → hit; `user`, none, `admin`+`user` from the same signer and content → no hit,
`ContractMismatch`; `admin` again → hit.

## Order and case
`["a","b"]` and `["b","a"]`, `Admin` and `admin`, `["a","a"]` and `["a"]`: one key. `["ab"]` and `["a","b"]`: two. Right
as it is: `verify` compares a set ignoring case, and `%x!signature.contracts%` can't be read by name (v2's probe).

## Info
One character folds differently: the key's `ToUpperInvariant` makes `ſ` (U+017F) an `S`, `verify`'s `OrdinalIgnoreCase`
does not, so `uſer` and `user` share a key (all of the BMP checked; it is the only one). It needs the same signer to sign
such a word. Dropping the upper-casing (a case change then only misses) or nothing at all are both fine.

## Run
CacheWrapTests 90, none failed. Not the full gate, not `plang --test`. No production change.
