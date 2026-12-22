# v14 review summary (codeanalyzer v87–v91, architect relays)

- **v87 (G2) FAIL.** HIGH: `Standing`'s os clause let `<os>/.data` stand. MEDIUM: the shared prefix with the asker's root exempted a sibling's stores. MEDIUM: case pin missing (`.DATA`). LOW: a double split.
- **v88 (D2) NEEDS WORK.** The copy in `Hop.Landed` had no pin. A write that left the value as it was ran twice. The in-place departure wasn't named. `Code.Ensure`'s bare-root fork needed a reason.
- **v89 (G3).** Skip the root's own parts only for a place under the asker's root; count every `.data` part elsewhere.
- **v90.** G3 passed. Follow-up: an os folder under a `.data` ancestor over-refused; slice past the os folder too.
- **v91.** `held.Changed()` in `Rebind` unpinned in `APathChangeTests`; the os slice unpinned.
