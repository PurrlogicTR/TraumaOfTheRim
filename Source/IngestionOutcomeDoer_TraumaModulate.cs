using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TraumaOfTheRim
{
    // Moteur de modulation pharmaco. Ajoute dans <outcomeDoers> d'une drogue medicale,
    // il s'execute APRES le pipeline vanilla (tolerance/addiction/overdose gere par CompDrug).
    //
    // A l'ingestion : pour chaque hediff du pawn portant une ConditionExtension, on regarde
    // si le <chemical> de CE medoc figure dans la condition :
    //   - helpedByChemicals   -> on ALLEGE la severity (delta negatif)
    //   - worsenedByChemicals  -> on AGGRAVE la severity (delta positif)
    // La source de verite est la CONDITION (data-driven cote HediffDef), pas le doer : un
    // seul medoc agit differemment selon ce que porte le pawn, sans table locale a maintenir.
    //
    // Signature confirmee (decompile 1.6.4850) :
    //   protected abstract void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
    public class IngestionOutcomeDoer_TraumaModulate : IngestionOutcomeDoer
    {
        // Famille du medoc. Croisee avec les listes de la condition. Rempli en XML.
        public ChemicalDef chemical;

        // Amplitude par dose. Le signe vient de la liste qui matche (aide = -, aggrave = +),
        // donc on garde des magnitudes positives ici et on applique le signe au moment du calcul.
        public float helpSeverityPerDose = 0.15f;
        public float worsenSeverityPerDose = 0.10f;

        // En dessous de ce seuil apres allegement, on retire le hediff (il est resorbe).
        private const float RemovalThreshold = 0.001f;

        protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
        {
            if (chemical == null || pawn?.health?.hediffSet == null)
            {
                return;
            }

            int count = Mathf.Max(1, ingestedCount);
            // Tolerance : plus le pawn en a pris, plus l'effet faiblit (vu AVANT le bump de cette prise).
            float scale = TraumaPharma.EffectScale(pawn, chemical);

            // Snapshot : on ne mute pas la collection pendant qu'on itere (un retrait
            // de hediff modifie hediffSet.hediffs).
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
                if (ext.worsenedByChemicals != null && ext.worsenedByChemicals.Contains(chemical))
                {
                    delta += worsenSeverityPerDose * count * scale;
                }

                if (delta == 0f)
                {
                    continue;
                }

                // Le setter de Severity clamp sur def.minSeverity/maxSeverity (confirme decompile).
                h.Severity = h.Severity + delta;

                // Allegement qui resorbe la condition : on retire le hediff comme le fait la therapie.
                if (delta < 0f && h.Severity <= RemovalThreshold)
                {
                    pawn.health.RemoveHediff(h);
                }
            }

            // Effet RESSENTI + tolerance, qu'il y ait une condition ou non (un colon sain
            // ressent un petit calme ; l'abus rend brumeux et monte la tolerance).
            TraumaPharma.OnDose(pawn, chemical);
        }

        // Affiche l'action pharmaco dans l'infobulle de la drogue (onglet stats).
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
