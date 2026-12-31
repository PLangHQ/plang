# Test coverage, stage 2a

One test for each row, in Chromium, the harness's server answering as plang's.

| Behaviour | Sense |
|---|---|
| a form submitted sends its inputs as typed Data, signed, in the body | green |
| a link clicked, and a GET form, send the signature in `X-Signature` and load no page | green |
| `rel="external"`, modified clicks, `target="_blank"`, `download`, `#section`, another site | stay the browser's |
| the signature's contract says the method and the whole address | green |
| a Data changed after one send is signed anew at the next | green |
| an answer with no element lands in `plang-target`, one and many | green |
| with no `plang-target` it is the page; the address changes; back and forward ask again | green |
| `replace`, `append`, `prepend`, `before`, `after`; the address stays | green |
| an appended element whose id is there replaces it in place | green |
| two lines: the first is shown before the second is sent | green |
| scripts in html run; a `text` with `<script>` is shown as characters | green / negative |
| `app.goal[address].call`, its `on.call.before/after`; `*` and `**`; the query not matched | green |
| `form.on.submit.before` answering false sends nothing | negative |

| Failure | Expected |
|---|---|
| an error Data answered | shown next to the element; at the top when nothing asked; gone at the next call |
| the connection fails | the same, as an error |
| a line that isn't the format, or over the size cap | an error; what was shown stays |
| a selector that matches nothing | an error, not silence |
| a `call` with a way no element has | an error naming it |
