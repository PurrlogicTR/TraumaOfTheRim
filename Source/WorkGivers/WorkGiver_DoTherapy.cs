using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Le therapeute (WorkType Trauma_Therapy) cherche un colon portant une condition
    // mentale active (hediff a ConditionExtension) qui n'est pas deja en crise, et lui
    // fait une seance (JobDriver_TherapySession).
    public class WorkGiver_DoTherapy : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
            => pawn.Map.mapPawns.FreeColonistsSpawned.Cast<Thing>();

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            // Bureau de therapie OBLIGATOIRE : pas de pratique sans cabinet (la seance prend
            // le bonus du bureau si le therapeute est adjacent ; cf. JobDriver DeskFactor).
            if (!HasTherapyDesk(pawn.Map)) return true;

            foreach (Pawn p in pawn.Map.mapPawns.FreeColonistsSpawned)
                if (p != pawn && NeedsTherapy(p)) return false;
            return true;
        }

        private static bool HasTherapyDesk(Map map)
        {
            if (map == null) return false;
            ThingDef desk = DefDatabase<ThingDef>.GetNamedSilentFail("Trauma_PsychDesk");
            return desk != null && map.listerThings.ThingsOfDef(desk).Count > 0;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn patient) || patient == pawn) return false;
            if (!NeedsTherapy(patient)) return false;
            if (patient.InMentalState || patient.Downed || !patient.Awake()) return false;
            if (!patient.CanCasuallyInteractNow()) return false;
            if (!pawn.CanReserve(patient, 1, -1, null, forced)) return false;
            return true;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
            => JobMaker.MakeJob(TraumaDefOf.Trauma_TherapySession, t);

        // Cible uniquement les cas installes et hors cooldown. Les episodes legers
        // recuperent naturellement sans consommer de travail de colon.
        private static bool NeedsTherapy(Pawn p)
        {
            HediffSet hs = p.health?.hediffSet;
            return hs != null && hs.hediffs.Any(h =>
            {
                HediffComp_Trauma comp = h.TryGetComp<HediffComp_Trauma>();
                return comp != null && comp.CanReceiveTherapy;
            });
        }
    }
}
