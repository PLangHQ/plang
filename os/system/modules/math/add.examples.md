Step text: `set %total% = %total% + %item%`
Formal: `math.add(A=%total%, B=%item%); variable.set(Name=%total%, Value=%!data%)` — the `+` is math.add, and the set keeps the sum.

Step text: `add 5 to %total%`
Formal: `math.add(A=%total%, B=5); variable.set(Name=%total%, Value=%!data%)` — adding TO a variable changes it: math.add only answers the sum, so the set writes it back.

Step text: `add %price% and %tax%, write to %sum%`
Formal: `math.add(A=%price%, B=%tax%); variable.set(Name=%sum%, Value=%!data%)`

Step text: `add %price% and %tax%`
Formal: `math.add(A=%price%, B=%tax%)` — nothing is changed or written to, so there is no set.
