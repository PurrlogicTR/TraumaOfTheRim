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

            GameComponent_TraumaWatcher watcher = GameComponent_TraumaWatcher.Get();
            if (watcher == null) return false;

            PersonalityProfile a = watcher.GetProfile(pawn);
            PersonalityProfile b = watcher.GetProfile(other);
            if (a == null || b == null) return false;

            int stage = PersonalityCompat.StageFor(PersonalityCompat.Score(a, b));
            return stage < 0 ? (ThoughtState)false : ThoughtState.ActiveAtStage(stage);
        }
    }
}
