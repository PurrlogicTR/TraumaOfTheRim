# Trauma of the Rim

A passive mental-health layer for RimWorld 1.6. Most conditions recover through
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

## Requirements

- RimWorld 1.6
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
1.6/Assemblies/  DLL for RimWorld 1.6 (net472, Harmony 2), committed
1.7/Assemblies/  DLL for RimWorld 1.7 (net10.0, Harmony 3), committed
Defs/          all XML definitions
Languages/     English keys + French DefInjected
Patches/       Harmony XML patches (PatchOperations)
Source/        C# source + .csproj
Tests/         unit tests
Textures/      icons
```

## Building from source

```
dotnet build Source/TraumaOfTheRim.csproj -c Release                    # RimWorld 1.6 -> 1.6/Assemblies
dotnet build Source/TraumaOfTheRim.csproj -c Release -p:GameVersion=1.7 # RimWorld 1.7 -> 1.7/Assemblies (.NET 10 SDK)
```

The DLL is written to `<version>/Assemblies/`. Close the game first, it locks
the file while running. The project references `Krafs.Rimworld.Ref` and
`Lib.Harmony` through NuGet. The same sources build for both versions.

## License

[CC BY-NC 4.0](LICENSE). You can use, modify, and redistribute it for
non-commercial purposes, with credit. Addons and patches are welcome under the
same terms.
