using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Tolerance custom sans addiction : un hediff par famille, bumpe par dose.
    // L'effet faiblit avec elle jusqu'a un plancher.
    public static class TraumaPharma
    {
        private const float TolerancePerDose = 0.12f;       // ~8 doses pour saturer
        private const float EffectFloor = 0.25f;
        private const float OverMedicatedTolerance = 0.6f;  // au-dela : la prise devient un malus

        public static float ToleranceLevel(Pawn p, ChemicalDef chem)
        {
            HediffDef tol = chem?.toleranceHediff;
            if (tol == null || p?.health?.hediffSet == null) return 0f;
            return p.health.hediffSet.GetFirstHediffOfDef(tol)?.Severity ?? 0f;
        }

        public static float EffectScale(Pawn p, ChemicalDef chem) =>
            Mathf.Clamp(1f - ToleranceLevel(p, chem), EffectFloor, 1f);

        public static void OnDose(Pawn p, ChemicalDef chem)
        {
            if (p?.health == null || chem == null) return;

            float beforeTolerance = ToleranceLevel(p, chem);

            HediffDef tol = chem.toleranceHediff;
            if (tol != null)
            {
                Hediff h = p.health.hediffSet.GetFirstHediffOfDef(tol);
                if (h == null)
                {
                    p.health.AddHediff(tol);
                    h = p.health.hediffSet.GetFirstHediffOfDef(tol);
                }
                if (h != null) h.Severity = Mathf.Min(1f, h.Severity + TolerancePerDose);
            }

            string thoughtName = beforeTolerance >= OverMedicatedTolerance
                ? "Trauma_Thought_OverMedicated"
                : "Trauma_Thought_Medicated";
            ThoughtDef thought = DefDatabase<ThoughtDef>.GetNamedSilentFail(thoughtName);
            if (thought != null)
            {
                p.needs?.mood?.thoughts?.memories?.TryGainMemory(thought);
            }
        }
    }
}
