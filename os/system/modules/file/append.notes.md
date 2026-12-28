Path — the file to add to · say: `to <file>`, `to the end of <file>` · builder: as the step writes it
Value — what to add · say: the content, inline · builder: exactly what the step gives; what the step says stands before or after it goes in Prefix or Postfix, never into Value
Prefix — text written just before the value · say: the step says what is to stand before it, in any words or language · builder: left out unless the step says so
Postfix — text written just after the value · say: the step says what is to stand after it, or asks for the value to go in as a line of the file, which is a line break after it (`Postfix="\n"`) · builder: only from what the step says about how to add; the name of a variable being added says nothing about it. Left out otherwise
Returns — the path that was added to.
