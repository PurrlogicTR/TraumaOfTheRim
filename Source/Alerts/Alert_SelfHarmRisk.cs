using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Alerte critique : un colon est au bord d'une crise d'automutilation.
    // Conditions cumulees pour figurer dans l'alerte :
    //   - colon humanlike, vivant, non deja en break ;
    //   - moral proche ou sous le plancher de crise (lecture du mood need) ;
    //   - porteur d'au moins une condition Trauma a un stade avance (severite haute),
    //     identifiee de facon race-agnostique via la ConditionExtension du hediff.
    // Respecte le toggle joueur : desactivee si enableSelfHarm est false.
    // Purement additive : aucune redefinition, aucun patch.
    public class Alert_SelfHarmRisk : Alert_Critical
    {
        // Aligne sur MentalStateWorker_SelfHarmCrisis.MoodCeiling, avec une marge
        // d'anticipation : on previent AVANT que le moral touche le plancher exact.
        private const float MoodWarningCeiling = 0.18f;

        // Severite a partir de laquelle une condition est consideree "avancee".
        // Correspond au stage severe des conditions a risque.
        private const float AdvancedSeverityFloor = 0.80f;

        // Liste vide partagee renvoyee dans le cas frequent ou aucun colon n'est a
        // risque : evite d'allouer une List<Pawn> a chaque GetReport (cadence alerte).
        // Les appelants ne font que .Any() / iteration, jamais d'ecriture.
        private static readonly List<Pawn> EmptyColonists = new List<Pawn>();

        public Alert_SelfHarmRisk()
        {
            defaultLabel = "Colonist at risk of crisis";
            defaultExplanation =
                "A colonist is in acute psychological distress and may harm themselves. " +
                "Improve their mood, get them to a safe place, or prepare to intervene.";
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

        // Race-agnostique : on ne code aucun HediffDef en dur. Une condition compte
        // si son hediff porte une ConditionExtension (donc fait partie du systeme)
        // et a depasse le seuil de severite avance.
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
            return culprits.Any()
                ? AlertReport.CulpritsAre(culprits)
                : AlertReport.Inactive;
        }
    }
}
