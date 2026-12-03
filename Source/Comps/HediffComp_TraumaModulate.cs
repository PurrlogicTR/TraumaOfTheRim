using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Props de l'effet pharmaco PROLONGE. Porte par un hediff "actif" pose par la drogue
    // (ex. Trauma_Hediff_AntidepressantActive) via IngestionOutcomeDoer_GiveHediff.
    public class HediffCompProperties_TraumaModulate : HediffCompProperties
    {
        // Famille du medoc. Croisee avec helpedByChemicals de la condition.
        public ChemicalDef chemical;

        // Magnitudes PAR JOUR. Les anciens champs d'aggravation restent lisibles pour
        // compatibilite de sauvegarde/XML, mais un mauvais traitement n'est plus punitif.
        public float helpSeverityPerDay = 0.30f;
        public float worsenSeverityPerDay = 0.20f;

        public HediffCompProperties_TraumaModulate()
        {
            compClass = typeof(HediffComp_TraumaModulate);
        }
    }

    // Effet pharmaco etale dans le temps : tant que le hediff actif dure, il pousse
    // doucement la severity des conditions du pawn. Modelise une action progressive
    // (un antidepresseur agit sur plusieurs jours, pas en un shot).
    //
    // Hook 1.6 : CompPostTickInterval(ref float, int delta) — confirme sur RimWorld 1.6.4850.
    // delta = nombre de ticks ecoules (ne JAMAIS supposer delta == 1).
    public class HediffComp_TraumaModulate : HediffComp
    {
        // 60000 ticks = 1 jour de jeu.
        private const float TicksPerDay = 60000f;

        private HediffCompProperties_TraumaModulate Props => (HediffCompProperties_TraumaModulate)props;

        // Le hediff actif est pose a l'ingestion : une fois par prise, on monte la tolerance
        // et on pose l'effet ressenti (calme / sur-medique).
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
            // Tolerance : l'effet therapeutique prolonge faiblit aussi avec l'accoutumance.
            float scale = TraumaPharma.EffectScale(Pawn, chemical);

            // La boucle n'ecrit que h.Severity (pas d'add/remove de hediff) : pas besoin de copie defensive.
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
