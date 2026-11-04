# Static Item Details source adaptation

Run from the Unity project root:

```powershell
& 'D:/Documents/深空当铺/work/tools/dotnet/dotnet.exe' run --project tools/StaticItemDetails -- .
```

The immutable author snapshot is `ThirdPartySources/ItemDetails`, upstream commit
`ec5ec68dbbb006e9135cf05e1db9fc1c0184e4a7`, version 0.7.5, AGPL-3.0.
Adapted source is checked in under `Assets/iOSPort/ItemDetails/Generated`. Do not hand-edit generated files.
The generator changes file-scoped namespaces and delegate inference to C# 9,
replaces Harmony installation with static lifecycle state, retains author algorithms/settings/cleanup,
and copies the ten translated CSVs plus the license to Resources. English remains the author's inline text.
It excludes the author's optional desktop diagnostic/self-test runner, not gameplay features.

`HookWeaver.cs` lists 29 exact production method/overload contracts. The ordinary methods keep their
original names, signatures, fields and callers. Their original body lives in a local function;
ordinary static calls run before/after it, with `finally` cleanup for temporary tooltip/probe context.
When the bundled mod is off, these hooks are bypassed and the original body still runs.
Re-running verifies signatures and refreshes the tool-owned wrapper without nesting a second wrapper.
It preserves edits to the original game body inside the local function. Change hook contracts in
`HookWeaver.cs`, review the resulting production diff, then compile in Unity.

IL2CPP cannot inspect managed callback IL. The three vanilla purifier IDs retain the author's exact
`PurifySources.Known` mapping. A directly assigned target delegate is still recognized. Future static
third-party purifier integrations must use `ItemDetailsApi.RegisterWaterPurifier`, rather than rely
on desktop IL sniffing. No unknown purifier is simulated speculatively.

`StaticPort.cs` owns enable/disable and deferred readiness. The existing `modOrder` ES3 setting is retained;
the information mod defaults on once, subsequent choices persist. `OfflineModMenu` is the offline branch
of the existing Mods panel and opens the full original `ModConfigWindow`, not a reduced settings copy.
No Steam scan, DLL load, trust-list fetch, Harmony patch or network operation is enabled.
The exact remaining private reflection contracts have their own `Assets/iOSPort/ItemDetails/link.xml`
(the filename is required for UnityLinker discovery).

Generator reports are in `Logs/item-details-source-adaptation.json` and `Logs/item-details-production-hooks.json`.
To verify all 29 preserved original method bodies against the pre-adaptation source, without rewriting files:

```powershell
& 'D:/Documents/深空当铺/work/tools/dotnet/dotnet.exe' run --project tools/StaticItemDetails -- . --verify-originals cf1f6d7
```

This compares parsed C# syntax, not formatting or hashes; report: `Logs/item-details-original-bodies.json`.
Generation and compilation do not establish feature parity: acceptance still requires actual menu,
tooltip, inspection/scanning, customer/machine/water paths, disable cleanup, persistence and iOS checks.
