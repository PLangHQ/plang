# v7 review (codeanalyzer v16, a533f5854): NEEDS WORK

1. The module layer was a row beside the module under it. That was a second answer: `Named` decided by order, `%!app.module.list%`
   showed two `variable`s, and `test/Coverage.cs` listed a layer module's actions twice. Ask: the layer becomes a name,
   as on the type side.
2. `choice/set/family` walked the type list's unresolved rows. Ask: an internal resolved walk on the list.
3. Enlist called `Own("choice");` for its side effect, so that `For` found the layer.
4. `Types` paid a `Named` lookup per row even in an app with no layer.
5. Nits: `Modules` allocated a dictionary per call; `Count => Actions.Count()`.
