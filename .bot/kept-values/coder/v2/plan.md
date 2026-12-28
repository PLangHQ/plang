# kept-values v2 — plan

Patterns: a choice belongs on the element; one question, one answer; the value answers.

1. `View.debug` overrides `Content` as `snapshot` does. Test: a dump of an unread file, there or gone, names its path and holds none of its content.
2. `type/item/setting/serializer/Reader.cs`: a bare setting is the null value; anything else goes to `Record`, which has one rule (value, or decline).
3. The question that waits: tested. `content.Open` has the same hole by reading (it answers no error, so the path is written), and refuses too. That the question itself is dropped goes to the backlog.
4. to 6. as the report says; no new member for 6.

Baseline: v1's, on the same code (nothing under `PLang/` changed since).
