using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    public class ThoughtWorker_PersonalityCompat : ThoughtWorker
    {
        protected override ThoughtState CurrentSocialStateInternal(Pawn pawn, Pawn other)
        {
            if (!TraumaMod.Settings.enablePersonality) return false;
            if (!PersonalityModulation.IsSubject(pawn) || !PersonalityModulation.IsSubject(other)) return false;

            int stage = PersonalityCompat.StageFor(PersonalityCompat.Score(pawn, other));
            return stage < 0 ? (ThoughtState)false : ThoughtState.ActiveAtStage(stage);
        }
    }
}
