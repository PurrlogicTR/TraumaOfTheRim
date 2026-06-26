using System.Collections.Generic;
using System.Linq;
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

        private List<Pawn> Culprits()
        {
            List<Pawn> list = new List<Pawn>();
            foreach (Pawn p in PawnsFinder.AllMaps_FreeColonistsSpawned)
            {
                if (p.needs?.mood == null) continue;
                if (p.mindState?.mentalBreaker == null) continue;
                if (!p.mindState.mentalBreaker.CanDoRandomMentalBreaks) continue;
                if (!HasTrauma(p)) continue;
                if (p.mindState.mentalBreaker.BreakExtremeIsImminent) list.Add(p);
            }
            return list;
        }

        private static bool HasTrauma(Pawn p)
        {
            if (p.health?.hediffSet?.hediffs != null
                && p.health.hediffSet.hediffs.Any(h => h.def.HasModExtension<ConditionExtension>()))
                return true;

            if (p.story?.traits != null)
                for (int i = 0; i < p.story.traits.allTraits.Count; i++)
                    if (p.story.traits.allTraits[i].def.defName.StartsWith("Trauma_"))
                        return true;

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
