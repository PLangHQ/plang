Left — the value tested · say: the value right after `assert` · builder: as the step writes it
Operator — the comparison, a choice<operator> · say: `>`, `is`, `is not`, `contains`, `starts with`, `is empty`, `is in […]`, `is a <type>`, … · builder: a quoted text after one `=` (`Operator="=="`, never `Operator=="=="`); a negation is its own operator; left out when the step names only Left (then what must hold is Left's own truth). The table below maps the words.
Right — what Left is compared to · say: the value after the operator · builder: left out for isempty / isnotempty, and when Operator is left out
Message — only when the step names a custom error message (the quoted text after the comma)

| the step says | Operator | Right |
|---|---|---|
| `assert %x%` alone (is it true — only that) | left out | left out |
| `is 5`, `equals %b%`, `is "x"`, `is true`, `is false` | `Operator="=="` | the value |
| `is not 5`, `does not equal %b%` | `Operator="!="` | the value |
| `is less than`, `is more than`, `is at least`, `is at most` | `Operator="<"`, `">"`, `">="`, `"<="` | the value |
| `contains` / `does not contain` | `Operator="contains"` / `"notcontains"` | the value |
| `starts with` / `does not start with` | `Operator="startswith"` / `"notstartswith"` | the value |
| `ends with` / `does not end with` | `Operator="endswith"` / `"notendswith"` | the value |
| `is in [..]` / `is not in [..]` | `Operator="in"` / `"notin"` | the list |
| `is empty` / `is not empty`, `is null` / `is not null`, and any other words asking whether it has anything in it (of a thing that lacks a part: Left is that part, `%thing.part%`) | `Operator="isempty"` / `"isnotempty"` | left out |
| `is a number` / `is not a list` / `is file` / `is not dict` | `Operator="is"` / `"isnot"` | the type name: number, list, file, dict, path, … |

**`is` / `is not` followed by a TYPE'S NAME — any plang type (`file`, `dict`, `path`, `text`, `number`, `list`, `datetime`, …), with or without `a`/`an` — is the TYPE CHECK `is`/`isnot`, Right the type's name.** `is file` → `Operator="is", Right="file"`; `is not a dict` → `Operator="isnot", Right="dict"`. Never `==`/`!=` (those compare two VALUES — `is "file"` as a quoted string is an equality, but a bare type word is a type check) and never `Operator="not"`.

That type check asks about the value itself. When what is asked about is a value's type (`%x!type%`), the person is comparing types, however they say it: `Operator="=="`, or `"!="` for the negation, Right the type's name or the other type.

- A quoted text is the whole operand, every symbol inside it included. The operator is the word or symbol BETWEEN the two operands (`is`, `equals`, `>`, `contains`, …), never a character inside a quote.
- With `contains`, Left is what holds and Right is what is held: the value named before "contains" is Left.
- `is` and `isnot` take only a type name; a value after "is" is `==`.
- There is no istrue, isfalse, isnull or isnotnull.
- Two questions are about being there, and what is asked decides, never which word is used. About the THING — it exists, it is there, something is at it, it is on the disk: ask variable.exists on the variable that holds or points to it, and demand its answer. About the VARIABLE — whether there is such a variable at all: it is set, is defined, was ever given, or the step calls it a variable (`variable %report% …`, whatever verb follows): ask variable.defined and demand its answer — `variable.defined(Name=%report%); assert.compare(Left=%!data%)`, and for "not set" `assert.compare(Left=%!data%, Operator="==", Right=false)`. Asked in the negative it is the same question and the same action, the negation is on the answer: a thing said not to be there is still asked of the thing (variable.exists), only a variable said not to be set or defined is asked of the variable (variable.defined). Words that could mean either, about a value that may be a file, a folder or an address, mean the thing. Something in it, or done to what is in it (written, entered, chosen, put there, or not), is neither: it is `Operator="isempty"` on %x%.
- That a file the step names exists (`assert file 'x.txt' exists`): file.exists first and demand its answer — `file.exists(Path="x.txt"); assert.compare(Left=%!data%)`. A file name written as Left is only text, which is always true and checks nothing.
- `assert A and B`: one assert.compare holds only one comparison, so it is one for A and one for B.
