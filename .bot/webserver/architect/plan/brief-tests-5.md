# For the test designer: stage 5 of webserver, pages

Branch `webserver`. Ingi's answers of 2026-12-31 (decisions 158 to 162 in `../summary.md`), and 25, 29, 63, 65, 75, 94, 105 from before. Your rows go on from stage 8's (`brief-tests-8.md`, which ends at 167), so write that one first.

**The design of the pages is made:** `error-pages/project/*.dc.html` here (four pages; Ingi: "Error page is fine"). They say what is on each page. Their markup is not the template's.

## What the developer sees

```plang
ConfigureWebserver
- set layout "/ui/layout.html"
- add route "/product/%id%(number)", call /product/Show
- before page load, call LoadMenu
```

```plang
Show
- set %title% = %product.name%
- render "product.html", write to %page%
- write out %page%
```

```html
<title>{{ title }}</title>
<body>
  <nav>…</nav>
  {{ main }}
</body>
```

| | What happens |
|---|---|
| a browser opens the page | the layout, with what the goal wrote out where `{{ main }}` is (25) |
| the same asked for in plang's format | the part alone, as a Data (25, 27) |
| no layout set | what the goal wrote out, as today |
| `%title%` set before the first `write out` | the layout reads it |
| `before page load, call LoadMenu` | runs when a browser asks for a whole page, after `before request`; not for a file, not for plang's format (75) |
| `throw "The basket is empty", status 400` | a page with that message, and the number 400 (29) |
| no route | the 404 page |
| any other error | "Something went wrong here", with the error's number, which is `%error.id%` (94, 105). Nothing else about it |
| the same after `set user as developer` | the error, its key and number, the goal and step with the line marked, the fix when it has one, how it got there, the variables, the request (29, 30) |
| `/system/error/404.html` or `500.html` in the app's folder | used in place of the built-in one, inside the layout (159) |
| the built-in pages | stand alone, without the layout |

A status with no file of its own uses `400.html` below 500 and `500.html` from 500 up, the app's before the built-in one, as `os/system/error/Show.goal` does for its texts.

## The architect's, not said to Ingi

- **A whole page** is what a browser asks for: it takes `text/html` and doesn't ask for plang's format. A request that asks for json or for plang's format gets the error as it does today, no page.
- **The layout streams with the page** (47): what is above `{{ main }}` goes with the first `write out`, what is under it when the goal ends.
- **A layout that fails** (not there, a bad template, no `{{ main }}`): the error is on the `error` channel. Before anything is sent the visitor gets the built-in 500 page. After, the answer ends where it is.
- **An app's own error page that fails** gives the built-in page, without the layout.
- **What a variable holds is written as text in a page**, never as markup: the message, the path, `%title%`, every value on the developer's page. `{{ main }}` is what the goal wrote, and is not escaped.
- **A secret is `****`** on the developer's page too.

## Write

1. **Plang tests** under `test/module/webserver/`, each with its comment in `test/plan/webserver/start.goal` under a new part `Pages`: every row of the table above.
2. **C# tests:** each of the architect's six, both ways where there are two, and each row's refusals.

## Leave

The page with plang.js for an unsigned browser (62): it needs the js. `clean` for html a user wrote (65). Which database a page reads: its goal says it (160), and nothing is built.

## When it's done

Commit, push, and send `ph-architect-webserver` the hash, how many rows have a test, which don't, and what I've missed.
