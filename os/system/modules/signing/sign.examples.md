Step text: `sign %payload%, write to %signed%`
Formal: `signing.sign(Data=%payload%)`

Step text: `sign %data% with contract ['C1', 'C2']`
Formal: `signing.sign(Data=%data%, Contract=["C1", "C2"])`

Step text: `sign %offer% with contract 'terms read', write to %offer%`
Formal: `signing.sign(Data=%offer%, Contract=["terms read"])` — one contract is a list of one.

Step text: `sign %doc%, expires in 5 minutes, write to %signed%`
Formal: `signing.sign(Data=%doc%, Expires="PT5M")`
