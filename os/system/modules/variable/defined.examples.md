Step text: `check if variable %report% exists, write to %there%`
Formal: `variable.defined(Name=%report%); variable.set(Name=%there%, Value=%!data%)`

Step text: `if %report% is set, call Go`
Formal: `variable.defined(Name=%report%); condition.if(Left=%!data%) { goal.call(Name="Go") }` — whether it is there is asked first; the if only reads the answer.

Step text: `if variable %report% does not exist, call Go`
Formal: `variable.defined(Name=%report%); condition.if(Left=%!data%, Operator="==", Right=false) { goal.call(Name="Go") }`
