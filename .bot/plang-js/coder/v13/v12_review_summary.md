# Review of v12 (codeanalyzer v11): FAIL

1. **Major:** a click on a submit button is one act with two moments, and each cleared. With real input the browser runs the click's events before the submit, so the submit took the click's error away. `el.click()` in the tests hid it.
2. **Major:** an error whose asker is `<body>` was put after `<body>`, where no page turn takes it off. One of `<html>` couldn't be shown at all.
3. **Nit:** a lambda's `work` shadowed the `work` it starts from.
