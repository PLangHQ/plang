# research/feed-reader v1: result

Full notes (Icelandic): `/shared/research/feed-reader/notes.md`.

Position: **pursue**, as a PlangOS app.

- Article: no unread counts, no flat firehose, few subscription levels, filtered posts shown with the reason, rules suggested from a "frown" button.
- Prior art it misses: Fraidycat, Current, feedi, Feedspool's rhythm-based ordering, NewsBlur's training.
- Ideas: order by each feed's own rhythm; one-sentence filters compiled once into a fixed rule; show the original page in `data-view`; follow from the browser; newsletters as feeds later.
- Gaps on `main`: `application/atom+xml` is not treated as XML (`PLang/Modules/HttpModule/Program.cs:405`); reading a web view's scroll position needs a desktop addition (the runtime can, with `run script` in a view; apps cannot).
- Apps keep running after their window closes. App pages cannot load remote images.
- Risk: feed content is untrusted and must not reach the desktop bot, which runs as system.
