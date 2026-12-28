`file.append` adds to what a file holds; `file.save` replaces it.

Step text: `append "started" to app.log`
Formal: `file.append(Path="app.log", Value="started")` — exactly the text: nothing before it, no line break after it.

Step text: `add %visit.id% to the end of the file ids.txt`
Formal: `file.append(Path="ids.txt", Value=%visit.id%)`

Step text: `append %order% to orders.jsonl`
Formal: `file.append(Path="orders.jsonl", Value=%order%)` — a `.jsonl` file holds one record a line and ends each record itself, so no Postfix.

Step text: `append line %visit% to visits.jsonl`
Formal: `file.append(Path="visits.jsonl", Value=%visit%)` — the record ends its own line, so the step's "line" is already what happens; a Postfix would leave an empty line.

Step text: `append %visit% to visits.json`
Formal: `file.append(Path="visits.json", Value=%visit%)` — a `.json` file holds one list and the value joins it. A list that grows is kept in `.json` or `.jsonl`.

Step text: `append line "finished" to app.log`
Formal: `file.append(Path="app.log", Value="finished", Postfix="\n")` — the step asks for a line, so a line break follows the text.

Step text: `append %name% to names.txt, putting ", " in front`
Formal: `file.append(Path="names.txt", Value=%name%, Prefix=", ")`
