# Trauma of the Rim

RimWorld mod for 1.6 (.NET Framework 4.7.2, Harmony 2) and 1.7 (.NET 10, Harmony 3), built from the same sources. Gameplay code lives in `Source/`, data definitions in `Defs/`, translations in `Languages/`, and the built assemblies in `1.6/Assemblies/` and `1.7/Assemblies/` (see `LoadFolders.xml`; the mod root holds no DLL).

## Project rules

- Keep runtime logic additive and compatibility-safe. Prefer Harmony postfixes and event-driven hooks.
- Conditions must remain passive: natural recovery is the default, therapy and medication are optional accelerators.
- Do not add map-wide per-tick scans. Reuse the hourly watcher or direct game events.
- Keep children, non-flesh humanlikes, and non-colonists outside acquired-trauma logic.
- Preserve save compatibility when changing serialized components.
- Prefix new Def names with `Trauma_`.

## Verification

- Tests: `dotnet test Tests/TraumaOfTheRim.Tests.csproj`
- Build 1.7: `dotnet build Source/TraumaOfTheRim.csproj` (needs the .NET 10 SDK), or `Build/build-1.7.ps1` with an older SDK. Both compile against the installed game.
- Build 1.6: `dotnet build Build/1.6/TraumaOfTheRim.csproj`
- The tests link the pure-logic sources and run on net472 with a real 1.6 `Managed` folder (`-p:RimWorldManaged=...`).
