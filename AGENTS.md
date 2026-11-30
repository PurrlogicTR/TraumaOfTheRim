# Trauma of the Rim

RimWorld 1.6 mod targeting .NET Framework 4.7.2. Gameplay code lives in `Source/`, data definitions in `Defs/`, translations in `Languages/`, and the built assembly in `Assemblies/`.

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
