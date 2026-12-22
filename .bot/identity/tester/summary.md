# tester — identity

**Version:** v17 (ba13d8e5a). **Verdict:** FAIL, missing pins only.

**What this is:** the identity branch gives each app its own key, and access to a path is something the app the path is in signs.

**What was done:** the full gate matched the brief. The permission path's conditions were broken one at a time; six survived (`v17/result.md`). Next: check the coder's pins and the fixes for decisions 192/193 when the architect sends the hash.

**Example:** in `Allows`, drop `Verbs.Contains(verb)` and every suite stays green. The pin: a held read permission refuses a write.
