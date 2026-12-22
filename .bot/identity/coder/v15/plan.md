# v15 plan — the stores door, path writes that run once, and the review follow-ups

1. **G/G2/G3 — an app's stores are never given or asked for.** `path.Authorize` refuses any place in any app's stores (`IsStore(filesystem)`, a `.data` part, case-blind) right after the app's own standing, before os trust and the permission module: `StoreDenied : PermissionDenied`, whose `Request` answers itself. Parts of the asker's root (for a place under it) and of the os folder (for a place in it) don't count.
2. **D2 — a write that lands where the value stands runs once.** `Hop.Landed` drops its copy; `Code.Rebind` carries the copy onto the binding and drops its signature (`Changed`); `data.Copy` keeps `IsInitialized`.
3. **v91 pins.** A signed binding's property write drops the signature. The os slice stays unpinned (architect: no surface change for it), with its reason in the comment.
4. **Traces (no change).** H: a `--test` run never reads stdin. K5 Always/Yes: a test app's store is new per app, so the tests can't prove "always survives a new app" (to Ingi). Sweep flakes: not reproduced on the committed tree.
