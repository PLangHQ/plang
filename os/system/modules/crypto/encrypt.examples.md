Step text: `encrypt %report%, write to %sealed%`
Formal: `crypto.encrypt(Value=%report%)`

Step text: `encrypt %report% with key 'alice', write to %sealed%`
Formal: `crypto.encrypt(Value=%report%, Key="alice")`

Step text: `encrypt %report% for %friend%, write to %sealed%`
Formal: `crypto.encrypt(Value=%report%, Key=%friend%)`
