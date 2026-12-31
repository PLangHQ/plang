# security v6: the fix for auditor A1

**Verdict: PASS** on `f12486360f`. A1 is closed for what it described. One new low (7), by reading.

Pattern: one question, one answer, on the element (`page.shows`, asked as `answer.isGone`).

## Every way an answer touches the page

| Way | Asks | After its last await |
|---|---|---|
| content to the page | `isPast`, or `#shown` for what is appended | yes |
| `element`, content under `plang-target` | `Selector.land`: `isGone` | yes |
| `event` | `Event.land`: `isGone` | yes |
| `navigate` address / step | `move` / `step`: `isPast` and `isGone` | yes |
| `error` | not asked: shown on the page that is there, as text | open with the architect |
| `call` | not asked: sent and signed; what it answers is held by the rows above | open with the architect |

`Selector.land` takes its elements before the first await inside an element, so a page that turns while a script loads
leaves the rest on nodes that are gone.

## Finding 7 (low, by reading, not probed)

`isGone` turns true when the next page is *drawn*, not when the person goes on. Lines of an answer that come before its
page content, of a page the person has already left (click B, then C: B's `element` and `event` lines arrive before C
does), still land on the page standing now. It is replaced soon after; a binding on `body` or `html` is not. It needs a
server that writes such lines before its page. Fix if wanted: the same page member also answers no for a navigation
answer that is past.

## Added to finding 5

A binding on `body` or `html` outlives its page (auditor A2). Its `call` keeps the first page's values, so a click on a
later page sends them: A1's harm by another road, if the server binds there.

## Still open

4 (medium, with the architect; its files are unchanged), 5, 6, 7 (low). No server sends events before 3b: settle 4
before then.

## Run

- `./dev.sh test LateTests`: 11 ran, 0 failed.
- No full run: the coder's gate on `c9fcfa9314`, the last code commit (one known red, the container runs as root).
- No semgrep: no C# production change.
