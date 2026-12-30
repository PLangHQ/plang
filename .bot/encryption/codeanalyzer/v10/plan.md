# v10: the fixes to v9 (`encryption-shape` e26a81587 against 13d8322db)

1. Read the whole production diff.
2. Try the ways round the guard in `Identity.Signed`, in probes: a step, a list, a dict, the app's file wrapped again.
3. Mutate the sender check and the new secret check. No bench: the architect has taken the reason.
