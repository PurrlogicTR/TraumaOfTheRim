using Psyche;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Passive, pas Critical : avertissement de config qui s'efface des que le joueur
    // desactive la couche personnalite.
    public class Alert_RimpsycheCoexistence : Alert
    {
        public Alert_RimpsycheCoexistence()
        {
            defaultLabel = "Trauma_AlertRimpsyche".Translate();
            defaultPriority = AlertPriority.Medium;
        }

        public override TaggedString GetExplanation() =>
            "Trauma_AlertRimpsycheDesc".Translate();

        public override AlertReport GetReport()
        {
            bool conflict = PsycheCompat.RimpsycheLoaded
                && TraumaMod.Settings != null
                && TraumaMod.Settings.enablePersonality;
            return conflict ? AlertReport.Active : AlertReport.Inactive;
        }
    }
}
