Step text: `assert %x% does not exist`
Formal: `variable.exists(Name=%x%); assert.isFalse(Value=%!data%)` — whether it is there is asked first; a null check does not answer it.

Step text: `assert %done% is false`
Formal: `assert.isFalse(Value=%done%)`

Step text: `assert %enabled% is false, "off by default"`
Formal: `assert.isFalse(Value=%enabled%, Message="off by default")`
