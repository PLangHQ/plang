Step text: `read file.txt, write to %content%`
Formal: `file.read(Path="file.txt")` — the trailing `write to %content%` is its own action.

Step text: `read 'config/settings.json'`
Formal: `file.read(Path="config/settings.json")`

Step text: `read file 'config.plang', ignore nonce, write to %config%`
Formal: `file.read(Path="config.plang", Signature={nonce: "ignore"})` — "ignore nonce" is the only Signature option a step can say; a plain read (`read file 'config.plang', write to %config%`) leaves Signature out. The trailing `write to %config%` is its own action.

Step text: `read 'receipt.txt', load vars, write to %receipt%`
Formal: `file.read(Path="receipt.txt", Template="plang")` — "load vars" (also "fill in the variables", "with variables") makes the file's text a plang template, its %variables% filled from memory; a plain read with none of these leaves Template out. The trailing `write to %receipt%` is its own action.
