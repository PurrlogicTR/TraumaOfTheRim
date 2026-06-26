using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Module D : le chirurgien endurci est "en paix" avec le sale boulot. Pensee
    // SITUATIONNELLE, mood positif croissant avec le degre du trait Trauma_MadScience
    // (1/2/3 -> stage 0/1/2). C'est le versant recompensant de l'arc : il aime ca.
    public class ThoughtWorker_MadScience : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!TraumaMod.Settings.enablePersonality) return false;
            if (p?.story?.traits == null) return false;

            Trait t = p.story.traits.GetTrait(TraumaDefOf.Trauma_MadScience);
            if (t == null) return false;

            return ThoughtState.ActiveAtStage(t.Degree - 1);
        }
    }
}
