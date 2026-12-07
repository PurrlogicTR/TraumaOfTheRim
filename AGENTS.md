# Trauma of the Rim

RimWorld 1.6 and 1.7 mod: the 1.6 build targets .NET Framework 4.7.2 (Harmony 2), the 1.7 build targets net10.0 (Harmony 3), from the same sources (`-p:GameVersion=1.7`). Gameplay code lives in `Source/`, data definitions in `Defs/`, translations in `Languages/`, and the built assemblies in `1.6/Assemblies/` and `1.7/Assemblies/` (see `LoadFolders.xml`).

## Project rules

- Keep runtime logic additive and compatibility-safe. Prefer Harmony postfixes and event-driven hooks.
- Conditions must remain passive: natural recovery is the default, therapy and medication are optional accelerators.
- Do not add map-wide per-tick scans. Reuse the hourly watcher or direct game events.
- Keep children, non-flesh humanlikes, and non-colonists outside acquired-trauma logic.
- Preserve save compatibility when changing serialized components.
- Prefix new Def names with `Trauma_`.

## Verification

- Tests: `dotnet test Tests/TraumaOfTheRim.Tests.csproj`
- Build: `dotnet build Source/TraumaOfTheRim.csproj`
