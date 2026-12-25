# sensitive
Characters nobody should see — a key or password; shows as **** everywhere but plang's own store.

# Sensitive values

A `sensitive` value is characters nobody should see — an API key, a password. You make one by asking secretly:

```plang
Start
- ask "Password?" secretly, write to %password%
```

It shows as `****` wherever plang shows it — `write out`, debug output, an error, a trace, a snapshot, a message to an llm — without you having to remember to hide it. A step that sends or saves it gets the real characters when the step names it, as `post https://x.com, body={"p": %password%}` does; inside something bigger (`body=%form%`) the step stops and names the field. Its hash and whether it equals another value are those of the real characters, and a step that asks anything else about its letters stops. Only plang's own settings store keeps it whole.
