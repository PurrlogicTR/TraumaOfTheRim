using Psyche;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Alerte de coexistence : Rimpsyche (Maux) ET notre couche personnalite tournent
    // en meme temps -> double systeme de perso sur les memes colons. On previent le
    // joueur et on l'oriente vers le toggle des options (enablePersonality).
    //
    // Decouverte automatiquement (sous-classe d'Alert). Volontairement passive (pas
    // Critical) : c'est un avertissement de config, pas une urgence. Elle s'EFFACE
    // d'elle-meme des que le joueur desactive notre couche dans les options, ce qui
    // en fait de fait un avertissement "one-shot" : il disparait quand on agit dessus.
    //
    // La detection vit dans le Core (Psyche.PsycheCompat), sans dependance a Trauma.
    // Cette alerte est cote consumer (Trauma) et ne fait que LIRE ce flag.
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
            // Active uniquement si Rimpsyche est present ET que notre couche perso est
            // encore active (sinon il n'y a plus de conflit a signaler).
            bool conflict = PsycheCompat.RimpsycheLoaded
                && TraumaMod.Settings != null
                && TraumaMod.Settings.enablePersonality;
            return conflict ? AlertReport.Active : AlertReport.Inactive;
        }
    }
}
