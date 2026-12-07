using Psyche;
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
        private const float RadiusSq = Radius * Radius;

        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!TraumaMod.Settings.enablePersonality) return false;
            if (p?.Map == null || !p.Spawned || p.RaceProps == null || !p.RaceProps.Humanlike) return false;

            foreach (Pawn other in p.Map.mapPawns.FreeColonistsSpawned)
            {
                if (other == p) continue;
                // Sortie la moins chere d'abord : la distance avant le sujet et la lecture du node.
                if (p.Position.DistanceToSquared(other.Position) > RadiusSq) continue;
                if (!PersonalityModulation.IsSubject(other)) continue;
                if (PersonalityModulation.Pole(other.Node(TraumaPsycheDefOf.Psyche_Node_Optimism)) != SourcePole) continue;

                return ThoughtState.ActiveAtStage(0);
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
