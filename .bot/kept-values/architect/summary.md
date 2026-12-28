# kept-values: the log

The plan is `plan/start.md`. Cut out of the first `from-outside` plan on 2026-12-28.

**Done, 2026-12-28.** What is left over is in the backlog.

**Replaced decisions**

| Replaced | By | What changed |
|---|---|---|
| 2, as v1 and v2 built it: json written as `item` of kind `json` | 5 | the file is opened, and its value is written with its own type |
| 6, that the Data keeps what it opened to | 12 | the writer holds it until the record ends |
| 9, a csv table that can't be read back | 10, 11, 15 | an opened csv is a `table` with no kind, with a form of its own |
| 16, that the claims and the signature's bytes are enough to be equal | 17 | the content under each counts too |
| 13 and 17, that a kept signature is never checked | 18, 20 | the read doesn't check it; `verify` does |

| # | Decision | From |
|---|---|---|
| 1 | A branch of its own, before `option-read` | Ingi, 2026-12-28: "Yes, you can put them there" |
| 2 | Content is never written under the name of what refers to it: a saved file is its content, with the content's own type | the architect, `from-outside` 10 |
| 3 | Built on planghost, by a coder and a codeanalyzer | Ingi, 2026-12-28: "let's send those 2 tasks to the new computer and see if it can do it" |
| 4 | Only points 1 to 3 are built there, in C#. Points 4 to 8 and the plang tests come after | the architect, 2026-12-28 |
| 5 | **A file or a url written in plang's format is opened first, and what is written is the value, with its own type** (`dict`, `list`, `image`), never the unopened characters. Saved in the format it already has (`order.json` to `orders2.json`), its bytes are written as they are, as today. Replaces "unread" in what was built (v1, v2), which wrote json as `item` of kind `json` | Ingi, 2026-12-28: "first you need to materialize the value from the file, then resave it. If you do that, you have the correct type" |
| 6 | **It sits in plang's writer, at the edge, not in `View`.** `View.Content` and its three overrides go, so the locked core gets no new member. By reading: `BeginRecord` is handed the Data before its type is written, and a Data keeps what it opened to, so opening it there is enough, also inside a list or a dict | Ingi, 2026-12-28: "it should sit in the [plang] writer, like right at the edge. And I don't think it sits in a view"; the how is the architect's |
| 7 | Two costs are accepted: a big json file is parsed to be saved, and json nested deeper than plang's format takes stops with an error | Ingi, 2026-12-28: "Deep JSON and big files, it's fine" |
| 8 | Debug output and a paused program keep what refers to the file, as in v2 | told to Ingi 2026-12-28 with 5; "this is all okay" |
| 9 | A csv table that was opened can't be read back after it is saved or sent (the coder's find, v1). With 5 every csv file goes that way, so it's fixed in this branch. If it's more than small, it comes to the architect first | the architect, 2026-12-28 |
| 10 | **An opened csv is a `table`, with no kind.** `csv` is a format: it says how to read characters nobody has opened. Once they're a table, nothing in the type says csv, as an opened json is a `dict`. A `table` reads the rows it writes, which settles 9 | Ingi, 2026-12-28: "Why isn't it just tables?", then "yes, I think CSV, when it's converted into a table, it's just a table. CSV is just a format" |
| 11 | **A table is written as `{"headers": [...], "rows": [...]}`,** each row keyed by its header, as `%t.headers%` and `%t.rows[0].name%` reach it. Rows alone can't say the headers of a table that has none. In plang's own format only; json, text and output keep the rows | the coder's question; the architect, 2026-12-28 |
| 12 | The writer holds what it opened until the record ends, and the Data doesn't keep it: a save changes nothing the program holds. Replaces "a Data keeps what it opened to" in 6 | the coder; the architect, 2026-12-28 |
| 13 | A signature read as a value isn't verified by the read. Security reads that part before the merge | the coder's find; the architect, 2026-12-28 |
| 14 | Left out, to the backlog: a template file that is never the same twice (`%numbers.random%`) is signed as one text and written as another; two images with the same bytes aren't equal, so the image's test compares bytes | the coder's finds; the architect, 2026-12-28 |
| 15 | **A table has its own write in plang's format** (`table`'s override of `Write(plang.Writer)`): the form in 11, so a table with no rows keeps its columns. Approved as a change to the locked core | Ingi, 2026-12-28: "Yes" |
| 16 | **Two signatures are equal when they come from the same signing** (`signature`'s override of `Order`). Before, a signature only equalled itself, so one that was saved and read back never equalled the original. Approved as a change to the locked core | Ingi, 2026-12-28: "Yes" |
| 17 | **What a signature is over counts when two are compared:** the claims and the signature's bytes as in 16, and then the digest of the Data under each, in the same view. Without it, a copied signature with a changed value equalled the original, which isn't the same signing. Not by the Data's own comparison, since two alike paths, cultures and images aren't equal today. A kept signature counts as there (`if %kept%`), never as checked; the developer docs say that | security's find; the architect, 2026-12-28 |
| 18 | **`verify` on a value that is a signature checks that signature:** its end, its hash against the Data under it, and its signer's math. Never the signature of the file it was read from, and with no nonce and no message window, which belong to the arrival. So yes means that `%kept.identity%` really signed it. Until this, a file signed by one person with a signature in it that claims to be another's got a yes | the coder's find; security (it held the merge); the architect, 2026-12-28 |
| 19 | **`verify` opens its value before it asks for the signature.** A signed file that was just read answered `NoSignature` until something else opened it. Older than this branch, and in the same line as 18 | the architect, 2026-12-28 |
| 20 | For 18, `signature` gets a second `Check`, internal, for a signature that is a value: `Check(context)`, called by `verify` alone. The one a read asks, `Check(bearer)`, also takes the nonce and the window. The hash and the math are one private method under both | the coder's proposal; the architect, 2026-12-28 |
| 21 | An empty value of type `signature` isn't a signature: `verify` answers for the Data that holds it, as for any empty value somebody signed. It names nobody, so there's no claim to believe. No rule of its own; a test pins it | security's find, low; the architect, 2026-12-28 |

## Open

- Point 7, Ingi's to say: is the signature of a value inside another still there after a save?
