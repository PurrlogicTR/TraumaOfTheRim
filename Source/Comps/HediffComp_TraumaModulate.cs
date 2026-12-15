using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Porte par le hediff actif que la drogue pose via IngestionOutcomeDoer_GiveHediff.
    public class HediffCompProperties_TraumaModulate : HediffCompProperties
    {
        public ChemicalDef chemical;

        // Par jour. worsenSeverityPerDay reste lisible pour les anciens XML, mais est ignore.
        public float helpSeverityPerDay = 0.30f;
        public float worsenSeverityPerDay = 0.20f;

        public HediffCompProperties_TraumaModulate()
        {
            compClass = typeof(HediffComp_TraumaModulate);
        }
    }

    // delta = ticks ecoules depuis le dernier appel : ne jamais supposer 1.
    public class HediffComp_TraumaModulate : HediffComp
    {
        private const float TicksPerDay = 60000f;

        private HediffCompProperties_TraumaModulate Props => (HediffCompProperties_TraumaModulate)props;

        // Une fois par prise : bump de tolerance et effet ressenti.
        public override void CompPostMake()
        {
            base.CompPostMake();
            TraumaPharma.OnDose(Pawn, Props.chemical);
        }

        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            ChemicalDef chemical = Props.chemical;
            if (chemical == null || Pawn?.health?.hediffSet == null)
            {
                return;
            }

            if (Pawn.health.hediffSet.hediffs.Count == 0)
            {
                return;
            }

            float dayFraction = delta / TicksPerDay;
            float scale = TraumaPharma.EffectScale(Pawn, chemical);

            // N'ecrit que Severity : pas besoin de copie defensive.
            List<Hediff> hediffs = Pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                ConditionExtension ext = h.def?.GetModExtension<ConditionExtension>();
                if (ext == null)
                {
                    continue;
                }

                float perDay = 0f;
                if (ext.helpedByChemicals != null && ext.helpedByChemicals.Contains(chemical))
                {
                    perDay -= Props.helpSeverityPerDay;
                }

                if (perDay == 0f)
                {
                    continue;
                }

                float minimum = ext.causeFamily == TraumaCauseFamily.Innate
                    ? h.def.initialSeverity
                    : 0f;
                h.Severity = Mathf.Max(minimum, h.Severity + perDay * dayFraction * scale);
            }
        }
    }
}
