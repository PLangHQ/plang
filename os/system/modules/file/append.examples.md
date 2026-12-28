`file.append` adds to what a file holds; `file.save` replaces it.

Step text: `append "started" to app.log`
Formal: `file.append(Path="app.log", Value="started")` — exactly the text: nothing before it, no line break after it.

Step text: `add %order.id% at the end of ids.txt`
Formal: `file.append(Path="ids.txt", Value=%order.id%)`

Step text: `append %order% to orders.jsonl`
Formal: `file.append(Path="orders.jsonl", Value=%order%)` — a `.jsonl` file holds one record a line and ends each record itself, so no Postfix; it is the file for a list that grows.

Step text: `append line "finished" to app.log`
Formal: `file.append(Path="app.log", Value="finished", Postfix="\n")` — the step asks for a line, so a line break follows the text.

Step text: `append %name% to names.txt, putting ", " in front`
Formal: `file.append(Path="names.txt", Value=%name%, Prefix=", ")`
