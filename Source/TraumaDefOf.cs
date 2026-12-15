using RimWorld;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    [DefOf]
    public static class TraumaDefOf
    {
        public static HediffDef Trauma_Acute;

        public static HediffDef Trauma_Bipolar;
        public static HediffDef Trauma_Dissociation;
        public static HediffDef Trauma_SurvivorGuilt;

        public static HediffDef Trauma_Lobotomized;
        public static HediffDef Trauma_ConditioningProgress;

        // Les mutilations lisent leur hediff via MutilationExtension, sans DefOf.
        public static HediffDef Trauma_Vivisected;

        public static HediffDef Trauma_Hediff_Tranquil;

        // Degre +1 vertu, -1 affliction.
        public static TraitDef Trauma_Disposition;

        public static TraitDef Trauma_MadScience;

        public static TraitDef Trauma_Terrorized;

        public static JobDef Trauma_TherapySession;
        public static JobDef Trauma_CalmDown;
        public static ThoughtDef Trauma_HadTherapy;

        public static JobDef Trauma_BeatJob;
        public static PrisonerInteractionModeDef Trauma_BeatInteraction;
        public static HediffDef Trauma_RecentlyBeaten;

        public static ThoughtDef Trauma_Thought_WasBeaten;
        public static ThoughtDef Trauma_Thought_BeatenBy;
        public static ThoughtDef Trauma_Thought_BeatSomeone;
        public static ThoughtDef Trauma_Thought_EnjoyedBeating;

        public static ThoughtDef Trauma_Thought_WasInterrogated;
        public static ThoughtDef Trauma_Thought_GotImplant;
        public static ThoughtDef Trauma_Thought_DidInterrogation;
        public static ThoughtDef Trauma_Thought_DidImplant;
        public static ThoughtDef Trauma_Thought_DidTherapy;
        public static StatDef Trauma_TherapyEffectivenessFactor;

        public static ThingDef Trauma_PsychDesk;

        // Trait de naissance : exclu des traits de trauma (TraumaTriggers.IsTraumaTrait).
        public static TraitDef Trauma_Empath;

        static TraumaDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(TraumaDefOf));
        }
    }
}
