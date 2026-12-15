using Psyche;
using RimWorld;
using TraumaOfTheRim.Core;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Tout le tuning de l'effet des nodes sur le gameplay. Sans psyche : neutre.
    public static class PersonalityModulation
    {
        public const float NodePoleThreshold = 0.6f;

        private const float GlobalThreshold = 0.15f;
        private const float AxisThreshold = 0.10f;
        private const float ThresholdMin = 0.8f;
        private const float ThresholdMax = 1.2f;

        private const float VirtueLift = 0.25f;

        // MentalBreakThreshold plus bas = plus solide.
        private const float BreakStability = 0.05f;
        private const float BreakResist = 0.03f;
        private const float BreakClamp = 0.08f;

        public static int Pole(float nodeValue)
        {
            if (nodeValue >= NodePoleThreshold) return 1;
            if (nodeValue <= -NodePoleThreshold) return -1;
            return 0;
        }

        // >1 = plus long a emerger.
        public static float AccumulationThresholdFactor(Pawn p, AccumulationGauge gauge)
        {
            if (p == null || !TraumaMod.Settings.enablePersonality) return 1f;

            float f = 1f + p.Node(TraumaPsycheDefOf.Psyche_Node_ShockResistance) * GlobalThreshold;
            switch (gauge)
            {
                case AccumulationGauge.Misery:
                    f += p.Node(TraumaPsycheDefOf.Psyche_Node_Optimism) * AxisThreshold; break;
                case AccumulationGauge.Stress:
                    f -= p.Node(TraumaPsycheDefOf.Psyche_Node_Irritability) * AxisThreshold; break;
                case AccumulationGauge.Social:
                    f -= p.Facet(TraumaPsycheDefOf.Psyche_Facet_Sociability) * AxisThreshold; break;
            }
            return Mathf.Clamp(f, ThresholdMin, ThresholdMax);
        }

        public static float VirtueChance(Pawn p, float baseChance)
        {
            float normalizedBase = TraumaOutcomePolicy.NormalizePositiveChance(baseChance);
            if (p == null || !TraumaMod.Settings.enablePersonality) return normalizedBase;
            float lift = (p.Node(TraumaPsycheDefOf.Psyche_Node_ShockResistance)
                          + p.Node(TraumaPsycheDefOf.Psyche_Node_Optimism)) * 0.5f;
            return Mathf.Clamp(
                normalizedBase * (1f + lift * VirtueLift),
                TraumaOutcomePolicy.MinimumPositiveChance,
                TraumaOutcomePolicy.MaximumPositiveChance);
        }

        public static bool IsSubject(Pawn p) =>
            TraumaMod.Settings.enablePersonality
            && p != null && p.RaceProps != null && p.RaceProps.Humanlike
            && p.RaceProps.IsFlesh
            && p.story != null && p.IsColonist && p.DevelopmentalStage.Adult();

        public static float MentalBreakThresholdOffset(Pawn p)
        {
            if (p == null || !TraumaMod.Settings.enablePersonality) return 0f;
            float off = -(p.Node(TraumaPsycheDefOf.Psyche_Node_Stability) * BreakStability
                          + p.Node(TraumaPsycheDefOf.Psyche_Node_ShockResistance) * BreakResist);
            return Mathf.Clamp(off, -BreakClamp, BreakClamp);
        }
    }
}
