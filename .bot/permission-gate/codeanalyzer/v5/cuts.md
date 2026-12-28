# The cuts (decision 74), 115db7de7

## Verdict: PASS

Read: the seven cuts. **run** = a throwaway probe or the bench (probes deleted).

- **The yes made once, `Touch` plain:** the two hand-written guards are what `Use` did (success, exit); its `%ref%` follow
  and type check have nothing to do on the gate's own answer. **read**.
- **`Relative`, `Holds`:** the same answers as before, the folder itself and a folder ending in a separator too. **read**.
- **`IsStore`:** the early return can't skip a store: a part equal to `.data` in any case is in the path. **read**.
- **`Leads`:** a link too long for the buffer, or a name that isn't UTF-8, answers no, never yes. **read**.
- **`Stat` with one `FileInfo`:** **run**: root, folders, a file, under a file, a dangling link, missing, a 300-character
  name, `/system`: right. Windows and macOS not run.
- Nit, not worth a round: `new Folder(this,p.Parent, p)`, no space, at eight places.

## Bench: birth and request

| | runtime2 (3 runs) | before the cuts | now (3 runs) | band |
|---|---|---|---|---|
| Root request, KB | 3613-3614 | 3704-3721 | **3592-3606** | ±3 |
| Sub request, KB | 209-211 | 211-213 | **206** | ±3 |
| Sub birth, KB | 41 | 41 | **39** | ±2 |
| Root birth, KB | 2129-2134 | 2161-2177 | 2172-2178 | ±25, reason: 74 |
| Root request, ms | 22.1-22.7 | 22.9-23.7 | 23.5, 27.1, 23.9 | ±1 |
| Sub request, ms; held MB | same | | same | |

The request is below runtime2 in bytes. Its time reads about 1 ms over, against parent rows from another sitting: not a
finding.

Per ask (a small file): `exists` 7,801 → **5,473 B** (runtime2 5,241), `read` 11,337 → **9,008** (9,169), `pour` 9,277 →
**6,680** (6,241). `exists` 36 us (runtime2 ~17): the held folder.
