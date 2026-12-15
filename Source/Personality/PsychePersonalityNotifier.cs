using Psyche;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Signale au joueur, une seule fois, une facette de la Blessure poussee a l'extreme.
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
            // DefOf : un defName errone echoue au demarrage au lieu de rater la notification en silence.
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
