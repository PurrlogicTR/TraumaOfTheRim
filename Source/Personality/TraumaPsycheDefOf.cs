using Psyche;
using RimWorld;

namespace TraumaOfTheRim
{
    // References statiques de la couche Trauma vers les Defs du Core Psyche. Le Core
    // reste generique (aucun defName en dur) ; en tant que CONSUMER, Trauma a le droit
    // de nommer les facettes/nodes precis qu'il mute et lit. Un seul point d'ancrage des
    // defNames, resolu une fois par DefOf au chargement.
    [DefOf]
    public static class TraumaPsycheDefOf
    {
        // --- Facettes mutees par le trauma (la perso se forge) ---
        public static PsycheFacetDef Psyche_Facet_Grounding;   // Ancrage (bas = dissociation)
        public static PsycheFacetDef Psyche_Facet_Anxiety;     // Anxiete
        public static PsycheFacetDef Psyche_Facet_SelfEsteem;  // Estime de soi (bas = brise)
        public static PsycheFacetDef Psyche_Facet_Trust;       // Confiance (bas = paranoia)
        public static PsycheFacetDef Psyche_Facet_Compassion;  // Compassion (bas = brutal)
        public static PsycheFacetDef Psyche_Facet_Volatility;  // Volatilite (colere)
        public static PsycheFacetDef Psyche_Facet_Sociability; // Sociabilite

        // --- Nodes lus par la modulation / l'UI / la compat ---
        public static PsycheNodeDef Psyche_Node_ShockResistance;   // remplace l'axe Resilience
        public static PsycheNodeDef Psyche_Node_ShockVulnerability; // exposition au trauma
        public static PsycheNodeDef Psyche_Node_Stability;          // lu par MentalBreakThreshold
        public static PsycheNodeDef Psyche_Node_Optimism;           // remplace l'axe Optimism
        public static PsycheNodeDef Psyche_Node_Irritability;       // remplace l'axe Temperament
        public static PsycheNodeDef Psyche_Node_Compassion;         // remplace la dimension Empathy
        public static PsycheNodeDef Psyche_Node_Honesty;            // remplace la dimension Honesty
        public static PsycheNodeDef Psyche_Node_Ambition;           // remplace la dimension Ambition

        static TraumaPsycheDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(TraumaPsycheDefOf));
        }
    }
}
