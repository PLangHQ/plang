# For the builder: stage 4's seven plang tests

v11 added no action and no option, and changed no teaching. `route.static` answered `NotBuiltYet` until now; it works.

**Build these** (all under `test/plan/webserver/module/`, no `.pr` yet, so `plang --test` reports them stale):

| Test | Steps to look at in the `.pr` |
|---|---|
| `on/event/BeforeAFile` | `before request to /…/video/**` keeps its pattern |
| `output/write/APart` | `write out file "film.mp4"` is the file, not the text |
| `route/static/APart` | the `Range` header is a text |
| `route/static/Cache` | `cache 1 year` is `Cache="365d"` (`max-age=31536000`), `cache 30 days` is `30d`; `Cache` is the option, never an `on.cache` clause |
| `route/static/NeverAGoal` | |
| `route/static/OnlyWhatHasARoute` | |
| `route/static/StarAndTwoStars` | `*` and `**` reach `Path` as written |

**Three times each, live:** `write out file "film.mp4"`, `add static route` with several addresses (`Path` a list with each), `cache 1 year`.

`{ }` in a pattern or an address is refused now (`PatternRefused`, `AddressRefused`), and so is a `*` in `add route`.
