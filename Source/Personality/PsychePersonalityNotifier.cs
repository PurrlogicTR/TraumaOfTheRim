using Psyche;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Pont d'evenement Core -> joueur : quand une facette de la dimension Blessure (Wound)
    // entre en zone extreme par derive du trauma, on signale au joueur (une seule fois,
    // via l'hysteresis du Core). Rend visible "la perso se forge par le vecu" sans coupler
    // le Core a la couche trauma. S'abonne une fois au demarrage (lifetime process).
    [StaticConstructorOnStartup]
    public static class PsychePersonalityNotifier
    {
        static PsychePersonalityNotifier()
        {
            PsycheEvents.OnFacetExtreme += OnFacetExtreme;
        }

        private static void OnFacetExtreme(Pawn pawn, PsycheFacetDef facet, int pole)
        {
            if (!TraumaMod.Settings.enablePersonality) return;
            if (pawn == null || facet == null || !pawn.IsColonist) return;
            // On ne notifie que les facettes de la Blessure (les marques du trauma).
            // Reference via DefOf : un defName errone echoue bruyamment au demarrage au
            // lieu de rater silencieusement la notification.
            if (facet != TraumaPsycheDefOf.Psyche_Facet_Trust
                && facet != TraumaPsycheDefOf.Psyche_Facet_SelfEsteem
                && facet != TraumaPsycheDefOf.Psyche_Facet_Grounding) return;

            string poleLabel = pole >= 0 ? facet.highLabel : facet.lowLabel;
            if (poleLabel.NullOrEmpty()) poleLabel = facet.label;

            Messages.Message(
                "Trauma_Personality_Shift".Translate(pawn.LabelShortCap, poleLabel),
                pawn, MessageTypeDefOf.NeutralEvent);
        }
    }
}
