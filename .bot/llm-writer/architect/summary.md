# llm-writer: decisions

Numbered for this branch. October's are cited as "kind-is-type 791".

## 2026-12-24: the plan written again

Ingi and I talked it through beside the work on `sensitive` and `schema`, and he said yes to writing it down. A plan only: nothing is built until he picks this branch. Written against runtime2 (d200c5ae4), because most of October's core work has landed there since.

| # | Decision | Whose |
|---|---|---|
| 1 | A long csv or list is a few numbered lines from the first, the middle and the last, with the count between (`---- 150 rows ----`) | Ingi: "it should be few lines of each and define count between" |
| 2 | Under its limit a value goes whole; a row with a long text is cut all the same | Ingi: "so we don't cut 10 lines of csv, but also smart enough to cut if one of those rows contains long text" |
| 3 | The limits are objects under `%!llm.setting.trim%`: `table`, `list`, `dict`, `text`, `html`, each with its own properties | Ingi: "where trim is an object … each being an object with their own properties" |
| 4 | A table has its own limit for a long text in a cell | Ingi: "yes table should have its own limit" |
| 5 | A step says it for itself, `send all of it` or a limit of its own, and that goes before the setting | Ingi: "shouldn't user be able to define it in the step?" The order is mine, as `Model` has it |
| 6 | Html goes as it is under its limit; over it, it becomes md, and is cut only if still too long | Ingi: "yes on html limit" |
| 7 | A secret is always `****`, through `View.Out` | Ingi; `sensitive` 41 |
| 8 | A calculation isn't a reason to send every row: that is plang's work. Other uses need all of it | Ingi: "calculations like you show,should be deterministic" |
| 9 | The llm can't ask plang for more rows. Added later if it's missed | the architect's, told to Ingi |
| 10 | The trim setting of a type is also what cuts it: October's registry of pairs and the settings are one | the architect's |
| 11 | Stages 0 to 4 don't wait for `llm-provider`; images by name do | the architect's |
| 12 | A cell's limit is 1,000 characters, not 200 as I first suggested: 200 cuts an ordinary comment in a short csv | the architect's; Ingi: "sure, if you think that is ok" |

### Replaced decisions

| What | By | Now |
|---|---|---|
| kind-is-type 791: a list's first 100 rows, then `--- N more rows ---` | 1 | a sample from three places |
| kind-is-type 791, 800: `%!llm.setting.length%`, `%!llm.setting.rows%` | 3 | `trim`, per type |
| October's ruling 3: no way for one step to send it whole | 5 | the step says it |
| October's table look for every list, also a short one | 2 | a short list goes as it is |
| kind-is-type 846: a registry of serializers per pair, an addition to the core | 10 | the llm module's own; nothing added to the core |

## Open

In `plan/start.md`, "Open" and "From October, not talked through again".
