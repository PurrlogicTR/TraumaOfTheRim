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
            => map != null && map.listerThings.ThingsOfDef(TraumaDefOf.Trauma_PsychDesk).Count > 0;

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
        // Boucle indexee : appele pour chaque colon a chaque scan de travail, sans allocation.
        private static bool NeedsTherapy(Pawn p)
        {
            List<Hediff> hediffs = p.health?.hediffSet?.hediffs;
            if (hediffs == null) return false;
            for (int i = 0; i < hediffs.Count; i++)
            {
                HediffComp_Trauma comp = hediffs[i].TryGetComp<HediffComp_Trauma>();
                if (comp != null && comp.CanReceiveTherapy) return true;
            }
            return false;
        }
    }
}
