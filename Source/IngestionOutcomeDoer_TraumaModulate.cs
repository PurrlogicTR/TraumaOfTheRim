using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // S'execute apres le pipeline vanilla de CompDrug. C'est la condition qui liste les
    // produits qui l'aident : un meme medoc agit selon ce que porte le pawn.
    public class IngestionOutcomeDoer_TraumaModulate : IngestionOutcomeDoer
    {
        public ChemicalDef chemical;

        // worsenSeverityPerDose reste chargeable pour les anciens XML, mais est ignore.
        public float helpSeverityPerDose = 0.15f;
        public float worsenSeverityPerDose = 0.10f;

        private const float RemovalThreshold = 0.001f;

        protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
        {
            if (chemical == null || pawn?.health?.hediffSet == null)
            {
                return;
            }

            int count = Mathf.Max(1, ingestedCount);
            // Lue avant le bump de tolerance de cette prise.
            float scale = TraumaPharma.EffectScale(pawn, chemical);

            // Snapshot : retirer un hediff modifie hediffSet.hediffs.
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            List<Hediff> snapshot = new List<Hediff>(hediffs);

            for (int i = 0; i < snapshot.Count; i++)
            {
                Hediff h = snapshot[i];
                ConditionExtension ext = h.def?.GetModExtension<ConditionExtension>();
                if (ext == null)
                {
                    continue;
                }

                float delta = 0f;
                if (ext.helpedByChemicals != null && ext.helpedByChemicals.Contains(chemical))
                {
                    delta -= helpSeverityPerDose * count * scale;
                }
                if (delta == 0f)
                {
                    continue;
                }

                bool innate = ext.causeFamily == TraumaCauseFamily.Innate;
                float minimum = innate ? h.def.initialSeverity : 0f;
                h.Severity = Mathf.Max(minimum, h.Severity + delta);

                if (!innate && delta < 0f && h.Severity <= RemovalThreshold)
                {
                    pawn.health.RemoveHediff(h);
                }
            }

            // Appele meme sans condition : un colon sain ressent aussi l'effet.
            TraumaPharma.OnDose(pawn, chemical);
        }

        public override IEnumerable<StatDrawEntry> SpecialDisplayStats(ThingDef parentDef)
        {
            if (chemical == null)
            {
                yield break;
            }

            yield return new StatDrawEntry(
                StatCategoryDefOf.Drug,
                "Trauma_PsychiatricAction".Translate(),
                chemical.LabelCap,
                "Trauma_PsychiatricActionDesc".Translate(),
                2475);
        }
    }
}
