# security v6: the fix for auditor A1

Judge `89fac2bf97..f12486360f` (production: four js files): an answer whose page is gone writes, binds and moves nothing.

- Pattern: one question, one answer, on the element (`page.shows`, asked through `answer.isGone`).
- List every way an answer touches the page, and check each asks, after its last await.
- Check what the earlier findings rest on.
