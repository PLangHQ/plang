# identity security v4 — decision 205 (identity-file 11aee49dc)

**PASS.** A signature read from a file has no end when its signer named none; everything else keeps the message window.

## Ran
- Probes (not committed): an http response signed 6 minutes ago is `Expired`; the same bytes downloaded to a file and
  read are accepted (the accepted road, confirmed); a file read with `Signature={expiry: "PT1M"}` accepts a 6 minute old
  signature (gap 2, confirmed).
- SignedFileTests 10, SignedSnapshotTests 25, ReadIgnoreNonceTests 13, VerifyActionTests 58, CacheTryAddTests 6,
  Ed25519ProviderTests 15, PermissionCheckTests 54: none failed. Not the full gate, not `plang --test`.

## The three points
1. Fail closed: `path.Window` answers a message's window unless `path/file` overrides it; a read with no location is a
   message. SignedFileTests covers url, bytes with no location, archive, and a file's value sent on.
2. A file arrival has no end at the read and at `verify`/`resume` (same `End`). Holds.
3. The nonce of one with no end is added with no settings, so it has no expiry. Holds. The follow-up (the entry holds
   the System context, not the reader's) was not yet pushed and is not covered here.

## Known gaps (architect's, in the backlog)
1. A packed value is a message at `unpack`: fails closed. Agreed.
2. A step's `expiry` on a file read is ignored: **Low**. A step expecting a refusal gets none. No teaching offers it and
   the setting's description says a file with no end has none. Build warning later is enough.

## Standing
- Low, accepted (205): anyone who kept a signed message can hand it back as a file that still names its signer. The
  docs line is in `docs/modules/signing.md` and `docs/modules/callback.md` (6c364b121).
