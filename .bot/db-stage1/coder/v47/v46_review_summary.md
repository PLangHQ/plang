# What was said of v46

Codeanalyzer v42 passed. Security v19 failed the events on tables:

- **23 (high):** `insert or replace` rewrites a row past a `before update` event. Ruled in decision 211: it is stopped as for `before delete`.
- **24 (low):** `set rowid = 9` changes the id past a `before update` of the column `id`.
- **25 (low):** a text changed from one invalid UTF-8 to another starts no `after update`.
