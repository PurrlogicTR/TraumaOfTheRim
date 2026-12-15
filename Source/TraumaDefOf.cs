using RimWorld;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Contrat partage: references typees vers nos Defs, remplies au chargement
    // par le systeme DefOf (matching nom de champ == defName).
    [DefOf]
    public static class TraumaDefOf
    {
        // Le trauma aigu transitoire (porte le HediffComp_Trauma).
        public static HediffDef Trauma_Acute;

        // Conditions referencees par le code (modele causal Module A) :
        //   - Bipolar : pose a la generation (Famille innee).
        //   - Dissociation : cible de la degenerescence d'un trauma aigu severe.
        //   - SurvivorGuilt : posee sur la mort d'un lie (Famille perte/social).
        public static HediffDef Trauma_Bipolar;
        public static HediffDef Trauma_Dissociation;
        public static HediffDef Trauma_SurvivorGuilt;

        // Module D (Slice 2) : sequelle de lobotomie + marqueur de conditionnement.
        public static HediffDef Trauma_Lobotomized;
        public static HediffDef Trauma_ConditioningProgress;

        // Module D (Slice 3) : sequelle de vivisection (les mutilations lisent leur hediff
        // via MutilationExtension, pas besoin de DefOf).
        public static HediffDef Trauma_Vivisected;

        // Effet de la drogue Tranquil (sa presence stabilise la condition).
        public static HediffDef Trauma_Hediff_Tranquil;

        // Le trait permanent issu de la cristallisation (degree +1 vertu / -1 affliction).
        public static TraitDef Trauma_Disposition;

        // Module D : trait du chirurgien "mad scientist" (degres 1/2/3), cristallise
        // au fil des operations sombres realisees.
        public static TraitDef Trauma_MadScience;

        // Module D (Slice 2) : trait du prisonnier/colon conditionne par la terreur.
        public static TraitDef Trauma_Terrorized;

        // Couche therapie / progression (S5).
        public static JobDef Trauma_TherapySession;
        public static JobDef Trauma_CalmDown;
        public static ThoughtDef Trauma_HadTherapy;

        // Module D : tabassage (mode d'interaction prisonnier + job gardien).
        public static JobDef Trauma_BeatJob;
        public static PrisonerInteractionModeDef Trauma_BeatInteraction;
        public static HediffDef Trauma_RecentlyBeaten;

        // Module D : retombees sociales du tabassage.
        public static ThoughtDef Trauma_Thought_WasBeaten;
        public static ThoughtDef Trauma_Thought_BeatenBy;
        public static ThoughtDef Trauma_Thought_BeatSomeone;
        public static ThoughtDef Trauma_Thought_EnjoyedBeating;

        // Module D : souvenirs (memory thoughts) poses apres une operation, sur le
        // chirurgien et/ou le patient selon le type d'op.
        public static ThoughtDef Trauma_Thought_WasInterrogated;
        public static ThoughtDef Trauma_Thought_GotImplant;
        public static ThoughtDef Trauma_Thought_DidInterrogation;
        public static ThoughtDef Trauma_Thought_DidImplant;
        public static ThoughtDef Trauma_Thought_DidTherapy;
        public static StatDef Trauma_TherapyEffectivenessFactor;

        // Bureau de therapie, lu a chaque scan de travail du therapeute (WorkGiver_DoTherapy).
        public static ThingDef Trauma_PsychDesk;

        // Trait de naissance : exclu des traits de trauma (TraumaTriggers.IsTraumaTrait).
        public static TraitDef Trauma_Empath;

        static TraumaDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(TraumaDefOf));
        }
    }
}
