using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Pensee SOCIALE situationnelle : opinion entre deux colons selon la compatibilite
    // de leurs dimensions psychologiques. Proches -> +opinion, opposes -> -opinion.
    // Le stage (0..3) encode l'intensite (forte affinite -> clash fort), aligne sur
    // PersonalityCompat.StageFor. Lecture seule des profils.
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
