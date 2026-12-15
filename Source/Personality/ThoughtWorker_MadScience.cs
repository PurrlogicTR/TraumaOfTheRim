using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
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
