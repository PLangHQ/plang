Step text: `check if %x% exists, write to %there%`
Formal: `variable.exists(Name=%x%); variable.set(Name=%there%, Value=%!data%)`

Step text: `if %x% is set, call Go`
Formal: `variable.exists(Name=%x%); condition.if(Left=%!data%) { goal.call(Name="Go") }` — whether it is there is asked first; the if only reads the answer.
