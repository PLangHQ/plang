# security v4: webserver stage 4, files

Judged: ee5d9e613 (stage commits from 0b8ccae2e, the runtime2 merge aside). Parent: the v3 pass on 80ce11c7b.

1. Semgrep.
2. Read the file-serving code: route/static, type/file, file/part, route/static/file, request.Send, answer, channel, pattern,
   segment/list, path gate and open.
3. Probe a live server with a throwaway ServerFixture test: guards, spellings.
4. The brief's questions: a file no route covers or 112 names; a guard passed; what a visitor makes the server hold;
   F16, F17, F18.
