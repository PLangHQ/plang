# identity — coder summary

**Version:** v16. Three decisions built: 178 (169, `ignore nonce` on a file read), 179 (E, `[Binds]`), 180 (a test's
apps on one folder share its in-memory stores). Plus the request-bytes re-measure on 176. Held: `Offers` for
`file.read.Signature`, waiting on Ingi (whether a setting type's description and offers become one change).
v15's summary (the stores door, D2, the os-folder slice) is in git history (4d40359d3).

## What this is
- **169 / 178:** a signed `.plang` file counts its nonce on every read, so reading one config twice was refused as a
  replay. `- read file 'config.plang', ignore nonce` now skips only the nonce count for that one read; the time, the
  hash and the signer are still checked, and nothing after the read (a later step, a goal an event starts inside the
  read, the value it landed) sees the option.
- **E / 179:** a clause (`on.error`) standing alone in a callback slot (`http.request.OnStream`) built and did nothing.
  A slot now says whether it binds (`[Binds]`, only `on.event.Action`); elsewhere a lone clause is refused at build.
- **180:** under `--test`, two apps on one folder each had their own in-memory store, unlike disk where they share
  `.data`. Within one test they now share, as on disk; two tests never do.

## What was done
- **169** (218e0ac01)
  - `module/file/read.cs`: `Signature` (`data<signing.setting>?`); `Start` lays it on the read's own frame while `Land` runs.
  - `module/signing/setting/this.cs`: `Nonce: count | ignore` (`module/signing/type/nonce.cs`), and `ICreate<itself>`
    (a typed slot needs it), born through the base setting's `Create`.
  - `type/item/setting/this.cs`: `Named`, the options its `Apply` was given (copied by `Copy`).
  - `actor/setting/this.cs`: a step's layer (its named options only, no version move).
  - `call/this.cs`: `Layer` + `Under(layer, run)`, restored in `finally`.
  - `actor/context/this.cs`: `Setting` walks the frames outward to the nearest goal frame for a layer, else `Scope`
    (the context's own; children and the frames' settings source read it).
  - `type/item/signature/this.cs` `Verify`: skips the nonce cache add on `ignore`.
  - Pins: `PLang.Tests/Modules/App/Modules/signing/ReadIgnoreNonceTests.cs` (11), incl. an allocation pin on the
    settings door (0 against an iterator's 48,000; bound 24,000).
- **E** (37f3ccaf3): `module/Attributes.cs` `BindsAttribute`; `type/property/this.cs` `Binds`; the build walk in
  `goal/step/action/this.Build.cs` refuses `ClauseOnNothing`. Pins in `FormalReaderTests`.
- **180** (13b59160e)
  - `origin/this.cs` `Test`: an actor answers its app's testing when its session holds one test, else its maker's.
  - `test/node/this.cs`: `Database(file, open)` names a file's database for the test and holds it; `IDisposable`,
    disposed with its app.
  - `store/sqlite/this.cs`: a test's in-memory database is named by the test, never served blank, never pooled.
  - Test extension `OneTest()` (`PLang.Tests/Shared/Testing.cs`). Pins in `InMemoryStoreTests`, Q1d reversed.
  - Finding: the C# `Parent` fixture holds a testing node; counting any node made every fixture app on one folder
    share one database across parallel tests (Microsoft.Data.Sqlite pool NREs in disk tests). Only one test's node counts.

## Code example
```csharp
// the settings door: a step's layer on the frame running it, up to the nearest goal frame
public global::app.actor.setting.@this Setting
{
    get
    {
        for (var frame = call.Current; frame != null; frame = frame.Caller)
        {
            if (frame.Layer is { } layer) return layer;
            if (frame.IsGoal) break;
        }
        return Scope;
    }
}
```

## Open / next
- `Offers` for `file.read.Signature` (the decider never lists it): held for Ingi's answer on the setting type's
  description + offers. The builder then reapplies its "ignore nonce" teaching.
- 169, E and 180 are with the codeanalyzer.
- Known reds: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (C#). The plang suite: 330/331, 1 skipped.
