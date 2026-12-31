# security, plang-js

**Version:** v3. **Verdict: PASS** on `051cee727`: next is the auditor.

**What this is:** review of plang.js stage 2a (links and forms sent as signed Data, answers shown on the page with their
scripts run) after the coder's round on the auditor's findings and the merge of `runtime2`.

**What was done:** semgrep, and a read of the round's diff. Finding 3 is fixed: only the page's own protocol and origin are
asked, checked before signing. Details: `v3/result.md`, `../security-report.json`. No tests run by security.

**Open:** nothing to fix in 2a. Accepted: a received signature is unchecked (finding 1). For 2b / `webserver` 3: a signed GET
is no consent, replay is unsettled, and others' html shown on a page needs `name` stripped as well as scripts.

**Code example** (the guard that closed finding 3):

```ts
if (!this.goal.isThisSites)   // protocol and origin: fetch's same-origin mode lets data: and blob: through
    throw new AppException(new Error(`${url.protocol}//${url.host} is not this site: ...`, 'NotThisSite', 403));
```
