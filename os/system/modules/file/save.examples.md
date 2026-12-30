Step text: `save %ledger% to 'ledger.plang'`
Formal: `file.save(Path="ledger.plang", Value=%ledger%)`

Step text: `save %ledger% to 'ledger.plang', use encryption`
Formal: `file.save(Path="ledger.plang", Value=%ledger%, Encryption=%!crypto.setting.encryption%)`

Step text: `save %ledger% to 'ledger.plang', use encryption with key 'alice'`
Formal: `file.save(Path="ledger.plang", Value=%ledger%, Encryption={key: "alice"})`

Step text: `save %ledger% to 'ledger.plang', use encryption for %partner%`
Formal: `file.save(Path="ledger.plang", Value=%ledger%, Encryption={key: %partner%})`

Step text: `save %ledger% to 'ledger.plang', use encryption with password %passphrase%`
Formal: `file.save(Path="ledger.plang", Value=%ledger%, Encryption={password: %passphrase%})`
