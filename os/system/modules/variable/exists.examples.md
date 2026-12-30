Step text: `check if %report% exists, write to %there%`
Formal: `variable.exists(Name=%report%); variable.set(Name=%there%, Value=%!data%)`

Step text: `if %report% is there, call Go`
Formal: `variable.exists(Name=%report%); condition.if(Left=%!data%) { goal.call(Name="Go") }` — whether it is there is asked first; the if only reads the answer.

Step text: `if %report% does not exist, call Go`
Formal: `variable.exists(Name=%report%); condition.if(Left=%!data%, Operator="==", Right=false) { goal.call(Name="Go") }`
