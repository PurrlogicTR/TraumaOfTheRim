using TraumaOfTheRim.Core;
using Verse;

namespace TraumaOfTheRim
{
    public class TraumaSettings : ModSettings
    {
        public float virtueChance = TraumaOutcomePolicy.MinimumPositiveChance;
        // Conserve uniquement pour charger les configurations existantes.
        public float crystallizeDays = 7f;
        // Desactive, la crise se termine aussitot sans blessure (joueurs sensibles).
        public bool enableSelfHarm = true;
        public float nearDeathTraumaChance = 0.15f;
        public float innateBipolarChance = 0.02f;
        public bool enablePersonality = true;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref virtueChance, "virtueChance", TraumaOutcomePolicy.MinimumPositiveChance);
            virtueChance = TraumaOutcomePolicy.NormalizePositiveChance(virtueChance);
            Scribe_Values.Look(ref crystallizeDays, "crystallizeDays", 7f);
            Scribe_Values.Look(ref enableSelfHarm, "enableSelfHarm", true);
            Scribe_Values.Look(ref nearDeathTraumaChance, "nearDeathTraumaChance", 0.15f);
            Scribe_Values.Look(ref innateBipolarChance, "innateBipolarChance", 0.02f);
            Scribe_Values.Look(ref enablePersonality, "enablePersonality", true);
            base.ExposeData();
        }
    }
}
