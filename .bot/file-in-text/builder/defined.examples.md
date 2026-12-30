Step text: `check if variable %x% exists, write to %there%`
Formal: `variable.defined(Name=%x%); variable.set(Name=%there%, Value=%!data%)`

Step text: `if %x% is set, call Go`
Formal: `variable.defined(Name=%x%); condition.if(Left=%!data%) { goal.call(Name="Go") }` — whether it is there is asked first; the if only reads the answer.
