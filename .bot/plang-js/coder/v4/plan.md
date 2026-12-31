# coder v4: plang.js stage 2a

Patterns: a type per kind, decided at birth (2): form, link and page are kinds of element, a call to an element and a call of a goal are kinds of call; the value answers (8, 12): a value lands and shows itself, nothing asks what it is; the first asker loads (11): screen, page, goal, key; one door (7): every request is a `message`.

| Piece | Where |
|---|---|
| events: the user holds them, each item says whether it is the one bound on | `event/`, `event/on`, `event/list` |
| `app.goal[address]`, patterns | `goal/`, `goal/pattern`, `goal/list` |
| a request and its answer, line by line | `channel/type/message` |
| the page's elements; form, link, page; what a CSS selector names | `screen/`, `screen/element/…` |
| the screen's writer | `screen/writer.ts` |
| `code` (html its kind), `call` | `type/code`, `type/item/call` |

- C# has `code` at `app/type/code`, not `type/item/code`: C# wins.
- The contract's text and the cap stand once, in `message`.
- An answer's first line without an element replaces what is in its place, its later ones follow it.
- Stage 1's `sign` gets the contracts, as C#'s; a send signs `data.copy()`.
