using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Aura de personnalite : la pensee est active sur un colon tant qu'un AUTRE colon,
    // a personnalite d'optimisme marquee (pole +1 / -1) et sujet a la personnalite,
    // se trouve a portee sur la meme map. Situationnelle : le moteur de pensees du jeu
    // la recalcule periodiquement, donc elle suit les deplacements et s'efface seule.
    public abstract class ThoughtWorker_PersonalityAura : ThoughtWorker
    {
        // Pole d'optimisme de la SOURCE qui declenche l'aura : +1 = optimiste, -1 = pessimiste.
        protected abstract int SourcePole { get; }

        private const float Radius = 8f;

        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!TraumaMod.Settings.enablePersonality) return false;
            if (p?.Map == null || !p.Spawned || p.RaceProps == null || !p.RaceProps.Humanlike) return false;

            GameComponent_TraumaWatcher watcher = GameComponent_TraumaWatcher.Get();
            if (watcher == null) return false;

            foreach (Pawn other in p.Map.mapPawns.FreeColonistsSpawned)
            {
                if (other == p || !PersonalityModulation.IsSubject(other)) continue;

                PersonalityProfile prof = watcher.GetProfile(other);
                if (prof == null || prof.Pole(PersonalityAxis.Optimism) != SourcePole) continue;

                if (p.Position.DistanceTo(other.Position) <= Radius)
                {
                    return ThoughtState.ActiveAtStage(0);
                }
            }
            return false;
        }
    }

    public class ThoughtWorker_OptimistAura : ThoughtWorker_PersonalityAura
    {
        protected override int SourcePole => 1;
    }

    public class ThoughtWorker_PessimistAura : ThoughtWorker_PersonalityAura
    {
        protected override int SourcePole => -1;
    }
}
