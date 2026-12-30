# v9: review of the signature layers (`encryption-shape` 13d8322db against 879035cbe, decisions 51 to 57)

1. Read the plan's decisions 48 to 57 and the coder's notes; read the signature types, the layer's reader, identity signing, plang's format and `this.Transport.cs` whole, the other touched files by their diff.
2. Probe what reading leaves open, in throwaway tests.
3. Mutate decision 57 (which nonce counts) and the order of the check, and the guards that keep a closed value closed.
4. Bench birth and request, parent and tip alternately.
5. Report findings by pattern, say which block.
