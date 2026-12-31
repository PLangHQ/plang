# The auditor on v8 (stage 2a): FAIL

- **A1, A2:** in a form, an input's name overwrites the DOM member of that name (`<input name="matches">`), so sending, showing or writing to the form broke.
- **A3:** a goal address of `data:` or another site was signed before the browser refused it, and `data:` ran its script (security's medium too).
- **A4:** two rules had no test: what the page prevents isn't sent, and an answer's last line without a newline is shown.
- **A5:** a goal call with no input went as a GET from the page, and as a POST from the server. Decided: a GET from both.
