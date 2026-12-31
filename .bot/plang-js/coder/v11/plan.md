# coder v11: stage 3a, an answer steers the page

Patterns: a type per kind, decided at birth (2); one door (7); one question, one answer, on the element (12).

- `call` is a goal only. `element`, `event`, `navigate` are types of their own; the first three are dicts that land in their own way.
- One map in `Element` says what each verb does; a write is a verb that takes a part.
- What an event runs has no request, but it has an asker, a first, and errors. So `Answer` (what comes back to one who asked) is taken out of `Message`, which is an Answer with a request.
- A moment is about a Data or about an error: `On<T>`, with a class for each.
- A null `navigate` is read by its class, as a C# type's own reader reads its null.
- Tests: the test designer's 47, and one for each edge decided here.
