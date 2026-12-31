# encryption v29 — the mark out of the signature (ec77ce6da) and `!note` (decision 60, 23cc8140c..cbfb44c10), read only
Both: yes (no way found), by reading.
- Mark: taking it off a row = the next save is open (disk writer; same reach as the keys). Putting one on can't choose a key and opens nothing (`Decode` opens only a value that is itself the closed one). Out view ignores the field.
- Note: Out digests never cover properties and the reader takes `properties` only in Store/Snapshot (or a type with a view), so a message can't carry one; a `!` write keeps signatures only when no signature of the Data is over what is about it (`IsAbout`: not a row-signed one, not a run). Consumers of `Properties[...]` (llm Messages/Schema, permission, skipped, usage) are app-set; llm Messages read from a file only under `use encryption`.
- Notes for docs: on open the outer record's properties overwrite the inner's of the same name; a program's note is no part of what is signed in Out.
