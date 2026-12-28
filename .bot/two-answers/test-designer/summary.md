# two-answers, test-designer, v1

**What this is:** `file.append` is new (`.bot/two-answers/architect/plan/start.md`): it adds to the end of a file where
`append` built as `file.save` and replaced it. It has a `Prefix` and a `Postfix`; `append line` is a line break after
the text.

**Done:** seven plang goals in `test/plan/two-answers/module/file/append/`, indexed by `test/plan/two-answers/start.goal`.
The files they write are ignored in `.gitignore`.

**Not done:** not built and not run: the action doesn't exist yet. The builder builds them when the coder has it in.
No C# tests (the coder's). The index holds `file.append`'s calls only.

**Example:**
```plang
- append "started" to 'word.txt'
- append "done" to 'word.txt'
- read 'word.txt', write to %content%
- assert %content% equals "starteddone"
```

To watch when built: `assert %content% equals "started\ndone\n"` needs the builder to write real line breaks.
