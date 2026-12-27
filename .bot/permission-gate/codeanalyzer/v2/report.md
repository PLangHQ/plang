# permission-gate, the commits after the review: 6356cfa29..cfc2f2c5d

Read whole diffs of `PLang/` and `PLang.Generators/`, and the switch in the two project files. Paths are under
`PLang/app/`. **run** = a throwaway probe (deleted, nothing committed); **read** = not run.

## Verdict: FAIL on 1

## Blocking

1. **A recursive listing with links that cross doesn't finish** (35). `type/item/path/file/this.Operations.cs`, `List`: a
   link is gone into unless it leads back to a folder on *this* way, so a place is listed once per route to it. **run**,
   N folders in the app each linking to the others, load ~46: 3 and 4 folders 40 ms, 5: 1.2 s, 6: 7.4 s, 7: no answer
   before the run's 400 s were up. **read**: a chain of diamonds does it with no circle at all, which is the shape of a
   pnpm `node_modules`; `plang build` and `plang --test` list the app root this way. New on the branch: before 35 a
   listing never went through a link. The shape is a design call (35 lists a linked folder under the link's name).

## Not blocking

2. **A dangling link is listed**, and the comment says it is left out (`this.Operations.cs:203-204`, `Shows`). **run**.
3. `module/permission/give.cs:49`: `await HasEnd();` is a statement run for what it does to `Expires`, which the next
   line reads; `:53` `Always.Use(async _ =>` drops the value it opened and `Contradiction` asks it again. **read**.
4. `type/item/path/file/filesystem/this.cs:231`: a link over a file deletes the file, then makes the link; a link that
   can't be made leaves neither. **read**.

## Sent to the coder for 49/50, taken into their proposal

A browser opening a file url, the screen's socket, and the program sandbox's folders ask and then open by name (**read**).

## The rest

- 37/39/43: `Clear` keeps a file, a cut tar entry fails its read, a whiteout deletes. No finding in the reading; the
  rows' tests are the test designer's, not re-run here.
- 36/44: `pack` refuses what is no file, then asks its destination, then reads. 45: `Walk` goes folder by folder and
  takes a link as a link.
- 42: the strict-compression switch is in `PlangConsole` and the tests.
- 11, 15, 16, 17 and the older smells: done as listed. No added member in a locked folder.

## Not done

No bench, on the architect's word: it follows 49. `List` and the file verbs are to be read again after 49 rewrites them.
