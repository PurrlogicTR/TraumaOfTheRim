using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace TraumaOfTheRim
{
    // Event "crise psychologique" : un colon traumatise craque brutalement.
    // Decouvert via DefDatabase (IncidentDef Trauma_PsychCrisis), aucun Harmony.
    public class IncidentWorker_PsychCrisis : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
            => parms.target is Map map && CandidatePawns(map).Any();

        private static IEnumerable<Pawn> CandidatePawns(Map map)
        {
            foreach (Pawn p in map.mapPawns.FreeColonistsSpawned)
            {
                if (p.InMentalState || p.Downed || !p.Awake()) continue;
                if (p.mindState?.mentalBreaker == null) continue;
                if (!p.mindState.mentalBreaker.CanDoRandomMentalBreaks) continue;
                if (!HasTrauma(p)) continue;
                yield return p;
            }
        }

        private static bool HasTrauma(Pawn p)
        {
            if (p.health?.hediffSet?.hediffs != null
                && p.health.hediffSet.hediffs.Any(h => h.def.HasModExtension<ConditionExtension>()))
                return true;

            if (p.story?.traits != null)
                for (int i = 0; i < p.story.traits.allTraits.Count; i++)
                    if (p.story.traits.allTraits[i].def.defName.StartsWith("Trauma_"))
                        return true;

            return false;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            if (!(parms.target is Map map)) return false;
            if (!CandidatePawns(map).TryRandomElement(out Pawn pawn)) return false;

            // Break thematique custom si present, sinon fallback robuste.
            MentalStateDef stateDef = DefDatabase<MentalStateDef>.GetNamedSilentFail("Trauma_Flashback")
                                      ?? MentalStateDefOf.Berserk;
            string reason = "Trauma_CrisisReason".Translate(pawn.LabelShort);

            bool started = pawn.mindState.mentalStateHandler.TryStartMentalState(
                stateDef, reason, forced: true, forceWake: true, causedByMood: false);
            if (!started) return false;

            SendStandardLetter(parms, pawn, pawn.Named("PAWN"));
            return true;
        }
    }
}
