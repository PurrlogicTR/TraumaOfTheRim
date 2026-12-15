using System.Collections.Generic;
using System.Text;
using RimWorld;
using Verse;

namespace TraumaOfTheRim
{
    // Limitee aux colons portant une condition, sinon doublon de l'alerte vanilla de moral bas.
    public class Alert_TraumaBreakImminent : Alert_Critical
    {
        public Alert_TraumaBreakImminent()
        {
            defaultLabel = "Trauma_AlertBreakImminent".Translate();
        }

        // Partagee et jamais ecrite : evite une allocation par GetReport.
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

        private static bool HasTrauma(Pawn p)
        {
            List<Hediff> hediffs = p.health?.hediffSet?.hediffs;
            if (hediffs != null)
                for (int i = 0; i < hediffs.Count; i++)
                    if (hediffs[i].def.HasModExtension<ConditionExtension>())
                        return true;

            if (p.story?.traits != null)
            {
                for (int i = 0; i < p.story.traits.allTraits.Count; i++)
                    if (TraumaTriggers.IsTraumaTrait(p.story.traits.allTraits[i].def))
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
