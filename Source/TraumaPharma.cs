using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Couche pharmaco partagee : tolerance (custom, sans addiction) + effet ressenti
    // a la prise. Branchee par les deux voies d'effet (IngestionOutcomeDoer_TraumaModulate
    // immediat, HediffComp_TraumaModulate prolonge).
    //
    // Tolerance : un hediff par famille (ChemicalDef.toleranceHediff), bumpe par dose,
    // decroit seul. Plus la tolerance est haute, plus l'effet therapeutique faiblit
    // (EffectScale), jusqu'a un plancher (jamais totalement inutile).
    public static class TraumaPharma
    {
        private const float TolerancePerDose = 0.12f;       // ~8 doses pour saturer
        private const float EffectFloor = 0.25f;            // l'effet ne tombe jamais sous 25%
        private const float OverMedicatedTolerance = 0.6f;  // au-dela : la prise devient un malus

        // Niveau de tolerance courant (0..1) du pawn pour cette famille.
        public static float ToleranceLevel(Pawn p, ChemicalDef chem)
        {
            HediffDef tol = chem?.toleranceHediff;
            if (tol == null || p?.health?.hediffSet == null) return 0f;
            return p.health.hediffSet.GetFirstHediffOfDef(tol)?.Severity ?? 0f;
        }

        // Facteur multiplicatif applique a l'effet du medoc (1 = plein effet, plancher en bas).
        public static float EffectScale(Pawn p, ChemicalDef chem) =>
            Mathf.Clamp(1f - ToleranceLevel(p, chem), EffectFloor, 1f);

        // A appeler une fois par prise : monte la tolerance et pose la pensee de moral
        // (calme si usage raisonnable, brumeux si sur-medique).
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
