Step text: `subtract %discount% from %total%`
Formal: `math.subtract(A=%total%, B=%discount%); variable.set(Name=%total%, Value=%!data%)` — taking FROM a variable changes it, so the set writes the result back.
