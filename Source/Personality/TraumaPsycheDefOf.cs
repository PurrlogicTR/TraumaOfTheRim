using Psyche;
using RimWorld;

namespace TraumaOfTheRim
{
    // Le Core reste generique : c'est le consumer Trauma qui nomme les defNames qu'il lit.
    [DefOf]
    public static class TraumaPsycheDefOf
    {
        public static PsycheFacetDef Psyche_Facet_Grounding;   // Ancrage (bas = dissociation)
        public static PsycheFacetDef Psyche_Facet_Anxiety;
        public static PsycheFacetDef Psyche_Facet_SelfEsteem;  // Estime de soi (bas = brise)
        public static PsycheFacetDef Psyche_Facet_Trust;       // Confiance (bas = paranoia)
        public static PsycheFacetDef Psyche_Facet_Compassion;  // Compassion (bas = brutal)
        public static PsycheFacetDef Psyche_Facet_Volatility;
        public static PsycheFacetDef Psyche_Facet_Sociability;

        public static PsycheNodeDef Psyche_Node_ShockResistance;
        public static PsycheNodeDef Psyche_Node_ShockVulnerability;
        public static PsycheNodeDef Psyche_Node_Stability;
        public static PsycheNodeDef Psyche_Node_Optimism;
        public static PsycheNodeDef Psyche_Node_Irritability;
        public static PsycheNodeDef Psyche_Node_Compassion;
        public static PsycheNodeDef Psyche_Node_Honesty;
        public static PsycheNodeDef Psyche_Node_Ambition;

        static TraumaPsycheDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(TraumaPsycheDefOf));
        }
    }
}
