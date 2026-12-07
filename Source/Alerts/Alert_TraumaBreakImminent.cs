using System.Collections.Generic;
using System.Text;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Alerte critique : un colon traumatise est au bord du break extreme.
    // Decouverte automatiquement (sous-classe d'Alert). Thematique : ne se declenche
    // que pour les colons portant une condition mentale, sinon doublon avec l'alerte
    // vanilla de moral bas.
    public class Alert_TraumaBreakImminent : Alert_Critical
    {
        public Alert_TraumaBreakImminent()
        {
            defaultLabel = "Trauma_AlertBreakImminent".Translate();
        }

        // Liste vide partagee : cas frequent (aucun colon proche de la rupture), evite une
        // allocation a chaque GetReport (cadence alerte). Jamais ecrite par les appelants.
        private static readonly List<Pawn> EmptyCulprits = new List<Pawn>();

        private List<Pawn> Culprits()
        {
            List<Pawn> list = null;
            foreach (Pawn p in PawnsFinder.AllMaps_FreeColonistsSpawned)
            {
                if (p.needs?.mood == null) continue;
                if (p.mindState?.mentalBreaker == null) continue;
                if (!p.mindState.mentalBreaker.CanDoRandomMentalBreaks) continue;
                if (!p.mindState.mentalBreaker.BreakExtremeIsImminent) continue;
                if (!HasTrauma(p)) continue;
                list ??= new List<Pawn>();
                list.Add(p);
            }
            return list ?? EmptyCulprits;
        }

        private static HashSet<TraitDef> traumaTraitDefs;

        private static HashSet<TraitDef> TraumaTraitDefs
        {
            get
            {
                if (traumaTraitDefs == null)
                {
                    traumaTraitDefs = new HashSet<TraitDef>();
                    foreach (TraitDef def in DefDatabase<TraitDef>.AllDefs)
                        if (def.defName.StartsWith("Trauma_"))
                            traumaTraitDefs.Add(def);
                }
                return traumaTraitDefs;
            }
        }

        private static bool HasTrauma(Pawn p)
        {
            List<Hediff> hediffs = p.health?.hediffSet?.hediffs;
            if (hediffs != null)
                for (int i = 0; i < hediffs.Count; i++)
                    if (hediffs[i].def.HasModExtension<ConditionExtension>())
                        return true;

            if (p.story?.traits != null)
            {
                HashSet<TraitDef> traumaDefs = TraumaTraitDefs;
                for (int i = 0; i < p.story.traits.allTraits.Count; i++)
                    if (traumaDefs.Contains(p.story.traits.allTraits[i].def))
                        return true;
            }

            return false;
        }

        public override TaggedString GetExplanation()
        {
            List<Pawn> list = Culprits();
            if (list.Count == 0) return string.Empty;

            StringBuilder sb = new StringBuilder();
            foreach (Pawn p in list) sb.AppendLine("  " + p.LabelShort);
            return "Trauma_AlertBreakImminentDesc".Translate(sb.ToString().TrimEndNewlines());
        }

        public override AlertReport GetReport()
        {
            List<Pawn> culprits = Culprits();
            return culprits.Count == 0 ? AlertReport.Inactive : AlertReport.CulpritsAre(culprits);
        }
    }
}
