# llm-writer: the tests

One test per row. What is sent is read from the request's body, never from the model's answer. "Today" is filled in from stage 0's trace.

## Stage 1: nothing is cut

| # | Behaviour | Expected |
|---|---|---|
| 1 | a text, a list, a dict, a table and html as the whole content | what stage 0 says "as it is" is |
| 2 | the same inside a text (`what is this: %x%`) | the same |
| 3 | a secret as the content, inside a text, inside a dict | `****`, never the characters |
| 4 | the recorded llm tests, and the builder's prompts | byte-equal |

## Stage 2: trim

| # | Behaviour | Expected |
|---|---|---|
| 5 | a csv of 10 rows, and of 100 | whole |
| 6 | a csv of 307 rows | the sample in `start.md`: 1–3, 149, 153–155, 149, 305–307 |
| 7 | 101 rows | nine rows and the two counts, which add up to 101 |
| 8 | `sample` larger than the rows allow (`max` 5, `sample` 3, 7 rows) | every row once, no count of 0 |
| 9 | 10 rows, one cell of 5,000 characters | the cell cut, saying how much; the other rows whole |
| 10 | a list of texts, a list of dicts, dicts with different keys | numbered; the columns are the shown rows' own |
| 11 | a list of 40,000 rows | the rows read are the rows shown, by count |
| 12 | a dict of 150 keys; a dict with one long value | keys cut; the value cut |
| 13 | a text of 100,000 and of 100,001 characters | whole; cut, with `--- 1 more characters ---` or better words |
| 14 | the step's own long words around a value | never cut |
| 15 | a long list inside a dict | the list cut where it stands |
| 16 | a tool that answers 307 rows | the sample |
| 17 | `%!llm.setting.trim.table.max% = 500`, then 307 rows | whole |
| 18 | a secret in a shown row | `****` |
| 19 | the same question with another `max` | another cache key |
| 20 | `continue %answer%` after a trimmed message | the earlier message as it was sent, not trimmed again |

## Stage 3: the step says it

| # | Behaviour | Expected |
|---|---|---|
| 21 | `send all of it`, `don't cut it`, `all the rows` | built as one intent; 307 rows whole |
| 22 | `trim the table at 500 rows` | 307 whole; the app's own cell limit still counts |
| 23 | the step after it, saying nothing | the setting's limits |
| 24 | a step that only talks about trimming (`user: how do I trim a table?`) | no `Trim` |
| 25 | plang's own builder with a goal over 100,000 characters | its prompt whole |

## Stage 4: html

| # | Behaviour | Expected |
|---|---|---|
| 26 | html under the limit | as it is, tags and all |
| 27 | html over it, whose md is under | md, whole |
| 28 | html whose md is over it too | md, cut, saying how much |
| 29 | `send all of it` with long html | the html, as it is |
| 30 | a text that only looks like html | a text: its characters are never guessed at |

## Can't happen, so no test

- A secret's characters in a message: `sensitive` pins the view; rows 3 and 18 pin that this writer uses it.
- A trimmed value changing the variable: a value never changes.
