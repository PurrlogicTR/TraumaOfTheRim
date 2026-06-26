using HarmonyLib;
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
        }

        public override string SettingsCategory() => "Trauma of the Rim";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.Label($"Chance de vertu (jackpot): {Settings.virtueChance:P0}");
            Settings.virtueChance = listing.Slider(Settings.virtueChance, 0f, 0.5f);

            listing.Label($"Jours avant cristallisation: {Settings.crystallizeDays:F0}");
            Settings.crystallizeDays = listing.Slider(Settings.crystallizeDays, 1f, 30f);

            listing.Label($"Trauma apres avoir frole la mort: {Settings.nearDeathTraumaChance:P0}");
            Settings.nearDeathTraumaChance = listing.Slider(Settings.nearDeathTraumaChance, 0f, 1f);

            listing.Label($"Predisposition bipolaire a la naissance: {Settings.innateBipolarChance:P0}");
            Settings.innateBipolarChance = listing.Slider(Settings.innateBipolarChance, 0f, 0.2f);

            listing.GapLine();
            listing.CheckboxLabeled(
                "Activer la couche personnalite (4 axes qui evoluent avec le vecu)",
                ref Settings.enablePersonality,
                "Chaque colon a un profil de personnalite (resilience, temperament, sociabilite, optimisme) qui derive selon ce qu'il vit et s'affiche dans l'onglet Psyche. Desactive, aucun profil n'est genere.");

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
            harmony.PatchAll();
        }
    }
}
