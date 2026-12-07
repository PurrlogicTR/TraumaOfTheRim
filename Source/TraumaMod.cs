using System;
using HarmonyLib;
using Psyche;
using TraumaOfTheRim.Core;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Point d'entree "objet" du mod. RimWorld instancie cette classe tot au
    // chargement et lui passe le ModContentPack. C'est ici qu'on charge les
    // settings et qu'on dessine la fenetre d'options.
    public class TraumaMod : Mod
    {
        public static TraumaSettings Settings { get; private set; }

        public TraumaMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<TraumaSettings>();
            // Sync immediat du master-switch Core, avant tout StaticConstructorOnStartup :
            // le ctor du Mod tourne tot, donc le flag est correct avant que les patches ou
            // les StatPart ne puissent lire quoi que ce soit. HarmonyInit le redonde.
            PsycheRuntime.Enabled = Settings.enablePersonality;
        }

        public override string SettingsCategory() => "Trauma of the Rim";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.Label($"Transformations durables positives : {Settings.virtueChance:P0}");
            Settings.virtueChance = listing.Slider(
                Settings.virtueChance,
                TraumaOutcomePolicy.MinimumPositiveChance,
                TraumaOutcomePolicy.MaximumPositiveChance);

            listing.Label($"Trauma apres avoir frole la mort: {Settings.nearDeathTraumaChance:P0}");
            Settings.nearDeathTraumaChance = listing.Slider(Settings.nearDeathTraumaChance, 0f, 1f);

            listing.Label($"Predisposition bipolaire a la naissance: {Settings.innateBipolarChance:P0}");
            Settings.innateBipolarChance = listing.Slider(Settings.innateBipolarChance, 0f, 0.2f);

            listing.GapLine();

            // Coexistence Rimpsyche : si l'autre systeme de perso tourne, on l'indique
            // ici, juste au-dessus du toggle, pour orienter le joueur vers le remede.
            if (PsycheCompat.RimpsycheLoaded)
            {
                GUI.color = new Color(1f, 0.85f, 0.4f);
                listing.Label("Trauma_AlertRimpsycheDesc".Translate());
                GUI.color = Color.white;
            }

            listing.CheckboxLabeled(
                "Activer la couche personnalite (la psyche evolue avec le vecu)",
                ref Settings.enablePersonality,
                "Chaque colon a une personnalite (facettes facon Big Five + une dimension de blessure psychologique) qui derive selon ce qu'il vit, module ses stats et son humeur, et s'affiche dans l'onglet Psyche. Desactive, la couche est inerte.");
            // Bind le master-switch du Core sur ce toggle (prise d'effet immediate).
            PsycheRuntime.Enabled = Settings.enablePersonality;

            listing.CheckboxLabeled(
                "Activer les crises d'automutilation (contenu mature, rare)",
                ref Settings.enableSelfHarm,
                "Si desactive, le palier de crise d'automutilation est neutralise : aucun colon ne se blessera. Le reste du systeme de psychiatrie reste actif.");

            listing.End();
            base.DoSettingsWindowContents(inRect);
        }
    }

    // Constructeur statique execute une fois au demarrage, APRES le chargement
    // de tous les Def. Endroit canonique pour appliquer les patches Harmony.
    [StaticConstructorOnStartup]
    public static class HarmonyInit
    {
        static HarmonyInit()
        {
            // Id unique et stable, convention auteur.nommod.
            var harmony = new Harmony("fandeline.traumaoftherim");

            // Assembly explicite (PatchAll() sans argument est obsolete en Harmony 3 : le
            // chargeur peut deviner la mauvaise) et une classe de patch a la fois, pour
            // qu'une cible cassee ne coupe pas les autres. Memes API en Harmony 2 (1.6).
            foreach (Type type in AccessTools.GetTypesFromAssembly(typeof(HarmonyInit).Assembly))
            {
                if (!type.IsDefined(typeof(HarmonyPatch), true)) continue;
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception e)
                {
                    Log.Error("[Trauma of the Rim] Patch " + type.Name + " failed: " + e);
                }
            }

            // Bind le master-switch du Core Psyche sur le toggle de personnalite : les
            // effets de stat et le multiplicateur d'humeur respectent enablePersonality.
            PsycheRuntime.Enabled = TraumaMod.Settings?.enablePersonality ?? true;
        }
    }
}
