Step text: `encrypt %ledger%, write to %sealed%`
Formal: `crypto.encrypt(Value=%ledger%)`

Step text: `encrypt %ledger% with key 'alice', write to %sealed%`
Formal: `crypto.encrypt(Value=%ledger%, Encryption={key: "alice"})`

Step text: `encrypt %ledger% for %partner%, write to %sealed%`
Formal: `crypto.encrypt(Value=%ledger%, Encryption={key: %partner%})`

Step text: `encrypt %ledger% with password %passphrase%, write to %sealed%`
Formal: `crypto.encrypt(Value=%ledger%, Encryption={password: %passphrase%})`

Step text: `encrypt %ledger% with xchacha20-poly1305, write to %sealed%`
Formal: `crypto.encrypt(Value=%ledger%, Encryption={algorithm: "xchacha20-poly1305"})`
