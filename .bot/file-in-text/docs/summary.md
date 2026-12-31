# docs — file-in-text

**Version:** v1

**What this is:** Docs for file-in-text: a file in a text is its content, a folder is its path, and `exists` and `is set` are two questions.

**What was done:** see v1/result.md.

**Code example:**

```plang
- write out "at: %c!path%"
- if %output% is not set, set %output% = 'result.txt'
```
