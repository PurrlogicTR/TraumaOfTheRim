using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Conditions reperees par leur ConditionExtension (race-agnostique) ; respecte enableSelfHarm.
    public class Alert_SelfHarmRisk : Alert_Critical
    {
        // Marge au-dessus de MentalStateWorker_SelfHarmCrisis.MoodCeiling : previent avant la crise.
        private const float MoodWarningCeiling = 0.18f;

        private const float AdvancedSeverityFloor = 0.80f;

        // Partagee et jamais ecrite : evite une allocation par GetReport.
        private static readonly List<Pawn> EmptyColonists = new List<Pawn>();

        public Alert_SelfHarmRisk()
        {
            defaultLabel = "Trauma_AlertSelfHarmRisk".Translate();
            defaultExplanation = "Trauma_AlertSelfHarmRiskDesc".Translate();
        }

        private List<Pawn> AtRiskColonists()
        {
            if (TraumaMod.Settings != null && !TraumaMod.Settings.enableSelfHarm)
            {
                return EmptyColonists;
            }

            List<Pawn> result = null;

            foreach (Pawn pawn in PawnsFinder.AllMaps_FreeColonistsSpawned)
            {
                if (IsAtRisk(pawn))
                {
                    result ??= new List<Pawn>();
                    result.Add(pawn);
                }
            }

            return result ?? EmptyColonists;
        }

        private static bool IsAtRisk(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.InMentalState)
            {
                return false;
            }

            if (!pawn.RaceProps.Humanlike)
            {
                return false;
            }

            if (pawn.needs?.mood == null || pawn.needs.mood.CurLevel > MoodWarningCeiling)
            {
                return false;
            }

            return HasAdvancedTraumaCondition(pawn);
        }

        private static bool HasAdvancedTraumaCondition(Pawn pawn)
        {
            List<Hediff> hediffs = pawn.health?.hediffSet?.hediffs;
            if (hediffs == null)
            {
                return false;
            }

            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h.Severity < AdvancedSeverityFloor)
                {
                    continue;
                }

                if (h.def.GetModExtension<ConditionExtension>() != null)
                {
                    return true;
                }
            }

            return false;
        }

        public override AlertReport GetReport()
        {
            List<Pawn> culprits = AtRiskColonists();
            return culprits.Count > 0
                ? AlertReport.CulpritsAre(culprits)
                : AlertReport.Inactive;
        }
    }
}
