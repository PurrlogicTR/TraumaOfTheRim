# Trauma of the Rim

![](About/Preview.png)

A passive mental-health layer for RimWorld 1.6 and 1.7. Most conditions recover through
normal life and supportive relationships. Recurrent severe episodes can leave a
lasting trait, while therapy and medication remain optional safeguards. Built
purely on vanilla, fully additive.

This repository is the source. It is here so other modders can read it, patch
it, and build addons on top.

## What it adds

- 12 mental conditions, each triggered by a coherent cause (a near-death blow,
  the death of someone close, grinding misery, an inborn predisposition).
- Natural recovery and event-driven social support, with no new need to manage.
- A recurrent condition can leave a permanent trait only after six cumulative
  days at the severe stage. Positive outcomes are the majority.
- Optional therapy and dedicated drugs to accelerate or stabilize difficult cases.
- A dark side: beating prisoners to break them, and surgical operations
  (lobotomy, terror conditioning, vivisection, experimentation, mutilations).
  Every dark act marks the people involved.
- A hidden personality system and a "Mad Scientist" arc for the surgeon.

Everything is available from the start. There is no research tree (this is a
core/systems mod, not gated content).

## Languages

English, French, German, Spanish, Russian, Italian, Polish, Brazilian Portuguese, Turkish, Chinese, Japanese, Korean.

## Requirements

- RimWorld 1.6 or 1.7
- [Harmony](https://github.com/pardeike/HarmonyRimWorld) (declared as a hard
  dependency)

## Design conventions

Useful to know before patching or writing an addon:

- Every `defName` is prefixed `Trauma_`. Harmony id and root namespace are
  `fandeline.traumaoftherim`.
- Strictly additive. Harmony patches observe completed events; social support also
  snapshots opinions before an interaction. No destructive patches and no
  think-tree surgery. Nothing vanilla is redefined.
- Trauma and personality only apply to pawns that are `Humanlike`, flesh
  (`RaceProps.IsFlesh`), and have `story`/`health`. Never matched on
  `defName == "Human"`, so modded races and aliens are covered, while
  androids/mechs are excluded by design.
- Surgical operations inherit from the abstract recipe `Trauma_SurgeryBase`
  (`Defs/RecipeDefs_Trauma.xml`). They use `recipeUsers: Human`; for modded
  races with a different body record, add their defName in
  `Patches/Patch_RecipeUsers.xml`.

## Making an addon or patch

- New operations: define a `RecipeDef` with `ParentName="Trauma_SurgeryBase"`
  and your own worker class, or reuse the existing ones.
- The personality engine has its own API, see [docs/PSYCHE_API.md](docs/PSYCHE_API.md).
- New conditions: a `HediffDef` carrying `HediffComp_Trauma` plus a
  `ConditionExtension` describing its cause family, medication affinity, and
  which lasting trait a severe recurrence can become.
- Reacting to the mod: its `ThoughtDef`, `HediffDef`, and `TraitDef` are all
  `Trauma_`-prefixed and safe to reference from a `PatchOperation` or a
  `MayRequire` def.
- Compatibility patches between this mod and another belong in your own addon,
  using `MayRequire` so they load only when both are present.

## Project layout

```
About/         mod metadata
1.6/Assemblies/  compiled DLL for RimWorld 1.6 (committed so the mod runs without building)
1.7/Assemblies/  compiled DLL for RimWorld 1.7
Build/         1.6 project and the 1.7 build script
docs/          Psyche API for addon authors
Defs/          all XML definitions
Languages/     English keys + DefInjected, 12 languages
Patches/       Harmony XML patches (PatchOperations)
Source/        C# source + .csproj
Tests/         unit tests
Textures/      icons
Workshop/      Steam Workshop page text and images (not loaded by the game)
```

## Building from source

```
dotnet build Source/TraumaOfTheRim.csproj -c Release
```

This builds the RimWorld 1.7 DLL into `1.7/Assemblies/`. It needs the .NET 10 SDK
and compiles against the installed game and the Harmony mod (override the paths
with `-p:RimWorldDir=...` and `-p:HarmonyDir=...`). Without the .NET 10 SDK,
`Build/build-1.7.ps1` produces the same DLL with the compiler of an older SDK.

The RimWorld 1.6 DLL is built from the same sources into `1.6/Assemblies/`:

```
dotnet build Build/1.6/TraumaOfTheRim.csproj -c Release
```

That project references `Krafs.Rimworld.Ref` and `Lib.Harmony` through NuGet.
Close the game first, it locks the DLL while running.

Tests: `dotnet test Tests/TraumaOfTheRim.Tests.csproj`. They run on net472 against a 1.6 `Managed`
folder (`-p:RimWorldManaged=...`).

## Publishing

`powershell -File Build/make-release.ps1` copies only what the game loads (About, Defs, Patches, Languages, Textures, both DLL folders, LoadFolders.xml, LICENSE) to `../_release/TraumaOfTheRim`. Upload that folder to the Workshop, not the repository.

## License

[CC BY-NC 4.0](LICENSE). You can share and adapt it for non-commercial use,
with credit. Addons and patches are welcome.

RimWorld is a trademark of Ludeon Studios. This mod is not affiliated with or endorsed by Ludeon Studios.
