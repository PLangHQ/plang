# v2 plan — stage 1 review fixes

1. identity.cs (77): drop `_actor`, `_stored`, `Stored`, `Loaded`, `Load(stored)`. A selected identity is born
   `selected: true` and loads once through its async doors (`Key`, `Order`, `Write(IWriter)`, `Get(parent, key)`),
   asking the identity code's `Default` with `context.App.actor.list.System.Context`; its sync members throw
   `InvalidOperationException` before it loaded. No key is taken from the loaded one (it loads from the asker's key row).
2. origin.Identity becomes async: the actor origin loads its identity in its own context (so a sub app never loads its
   maker's identity in the sub's context).
3. Default.cs (77/78, review 7/8): `System.Identity = null` on a new default, set default, the default renamed or
   archived; the first identity (create or make) is taken by `Take`: the System's from here, key kept before row;
   compare via `At` (the identity's own compare); Create no longer asks Default first.
4. System variables (review 4): each class's name is a `const Called`; `this[name]` and `Names` read it; `Contains`
   asks `Names`.
5. Tests: the sub-app tests write the identity in four views and assert NoPrivateKey until stage 2; the masking plang
   tests mask the decider key; three new C# tests from start.goal; fakes load before reading.
6. plang: build the stage's tests once the decider key is granted (getsecret → secret-request).
