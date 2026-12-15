using RimWorld;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    public class WorkGiver_BeatPrisoner : WorkGiver_Warden
    {
        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn prisoner) || prisoner.guest == null) return null;
            if (prisoner.guest.ExclusiveInteractionMode != TraumaDefOf.Trauma_BeatInteraction) return null;
            if (!ShouldTakeCareOfPrisoner(pawn, t)) return null;
            if (prisoner.Downed || !prisoner.Awake()) return null;
            if (prisoner.health.hediffSet.HasHediff(TraumaDefOf.Trauma_RecentlyBeaten)) return null;
            if (!pawn.CanReserveAndReach(prisoner, PathEndMode.Touch, pawn.NormalMaxDanger(), 1, -1, null, forced)) return null;

            return JobMaker.MakeJob(TraumaDefOf.Trauma_BeatJob, prisoner);
        }
    }
}
