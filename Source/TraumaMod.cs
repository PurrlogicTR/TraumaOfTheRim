using System;
using HarmonyLib;
using Psyche;
using TraumaOfTheRim.Core;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    public class TraumaMod : Mod
    {
        public static TraumaSettings Settings { get; private set; }

        public TraumaMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<TraumaSettings>();
            // Le ctor du Mod tourne avant tout StaticConstructorOnStartup : le flag est
            // correct avant que patches et StatPart le lisent.
            PsycheRuntime.Enabled = Settings.enablePersonality;
        }

        public override string SettingsCategory() => "Trauma of the Rim";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.Label("Trauma_Settings_VirtueChance".Translate(Settings.virtueChance.ToStringPercent()));
            Settings.virtueChance = listing.Slider(
                Settings.virtueChance,
                TraumaOutcomePolicy.MinimumPositiveChance,
                TraumaOutcomePolicy.MaximumPositiveChance);

            listing.Label("Trauma_Settings_NearDeathChance".Translate(Settings.nearDeathTraumaChance.ToStringPercent()));
            Settings.nearDeathTraumaChance = listing.Slider(Settings.nearDeathTraumaChance, 0f, 1f);

            listing.Label("Trauma_Settings_InnateBipolarChance".Translate(Settings.innateBipolarChance.ToStringPercent()));
            Settings.innateBipolarChance = listing.Slider(Settings.innateBipolarChance, 0f, 0.2f);

            listing.GapLine();

            if (PsycheCompat.RimpsycheLoaded)
            {
                GUI.color = new Color(1f, 0.85f, 0.4f);
                listing.Label("Trauma_AlertRimpsycheDesc".Translate());
                GUI.color = Color.white;
            }

            listing.CheckboxLabeled(
                "Trauma_Settings_EnablePersonality".Translate(),
                ref Settings.enablePersonality,
                "Trauma_Settings_EnablePersonalityDesc".Translate());
            PsycheRuntime.Enabled = Settings.enablePersonality;

            listing.CheckboxLabeled(
                "Trauma_Settings_EnableSelfHarm".Translate(),
                ref Settings.enableSelfHarm,
                "Trauma_Settings_EnableSelfHarmDesc".Translate());

            listing.End();
            base.DoSettingsWindowContents(inRect);
        }
    }

    [StaticConstructorOnStartup]
    public static class HarmonyInit
    {
        static HarmonyInit()
        {
            var harmony = new Harmony("fandeline.traumaoftherim");

            // Une classe a la fois : un patch casse par une version du jeu echoue seul,
            // avec une erreur nommee, sans bloquer les autres.
            foreach (Type type in AccessTools.GetTypesFromAssembly(typeof(HarmonyInit).Assembly))
            {
                if (!type.IsDefined(typeof(HarmonyPatch), false)) continue;
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception e)
                {
                    Log.Error($"[Trauma of the Rim] Harmony patch {type.Name} failed: {e}");
                }
            }

            PsycheRuntime.Enabled = TraumaMod.Settings?.enablePersonality ?? true;
        }
    }
}
