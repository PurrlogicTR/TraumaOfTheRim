# Trauma of the Rim

A mental-health layer for RimWorld 1.6: colonists who live through something
terrible can develop a trauma that, left untreated, hardens into a permanent
trait. Heal it with therapy and drugs, or lean into coercion. Built purely on
vanilla, fully additive.

This repository is the source. It is here so other modders can read it, patch
it, and build addons on top.

## What it adds

- 12 mental conditions, each triggered by a coherent cause (a near-death blow,
  the death of someone close, grinding misery, an inborn predisposition).
- A condition that is not treated in time crystallizes into a permanent trait,
  usually an affliction, sometimes a virtue.
- Therapy (a buildable desk, colonists treat each other) and dedicated drugs to
  heal conditions before they set.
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
- Strictly additive. Harmony usage is Postfix-only, no destructive patches, no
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
  `ConditionExtension` describing its cause family, crystallization timer, and
  which trait it becomes.
- Reacting to the mod: its `ThoughtDef`, `HediffDef`, and `TraitDef` are all
  `Trauma_`-prefixed and safe to reference from a `PatchOperation` or a
  `MayRequire` def.
- Compatibility patches between this mod and another belong in your own addon,
  using `MayRequire` so they load only when both are present.

## Project layout

```
About/         mod metadata
Assemblies/    compiled DLL (committed so the mod runs without building)
Defs/          all XML definitions
Languages/     English keys + French DefInjected
Patches/       Harmony XML patches (PatchOperations)
Source/        C# source + .csproj
Tests/         unit tests
Textures/      icons
```

## Building from source

```
dotnet build Source/TraumaOfTheRim.csproj -c Release
```

The DLL is written to `Assemblies/`. Close the game first, it locks the file
while running. The project references `Krafs.Rimworld.Ref` and `Lib.Harmony`
through NuGet.

## License

[MIT](LICENSE). Do what you want with it. A credit is appreciated, and addons
and patches are welcome.

RimWorld is a trademark of Ludeon Studios. This mod is not affiliated with or endorsed by Ludeon Studios.
