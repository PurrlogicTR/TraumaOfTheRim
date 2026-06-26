using RimWorld;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Module D : passage a tabac. Tache de gardien (workType Warden) qui s'active quand le
    // prisonnier est regle sur le mode d'interaction Trauma_BeatInteraction. Un gardien vient
    // le frapper (JobDriver_BeatPrisoner). Additif : aucun Harmony, aucun patch de think-tree,
    // juste un WorkGiver de plus sous Warden (comme le vanilla). Dispo de base (core mod).
    public class WorkGiver_BeatPrisoner : WorkGiver_Warden
    {
        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn prisoner) || prisoner.guest == null) return null;
            if (prisoner.guest.ExclusiveInteractionMode != TraumaDefOf.Trauma_BeatInteraction) return null;
            if (!ShouldTakeCareOfPrisoner(pawn, t)) return null;
            if (prisoner.Downed || !prisoner.Awake()) return null;
            // Cooldown : pas de re-tabassage tant que le marqueur recent est present.
            if (prisoner.health.hediffSet.HasHediff(TraumaDefOf.Trauma_RecentlyBeaten)) return null;
            if (!pawn.CanReserveAndReach(prisoner, PathEndMode.Touch, pawn.NormalMaxDanger(), 1, -1, null, forced)) return null;

            return JobMaker.MakeJob(TraumaDefOf.Trauma_BeatJob, prisoner);
        }
    }
}
