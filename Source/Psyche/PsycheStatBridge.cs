using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Psyche
{
    // Les StatWorker sont crees paresseusement en jeu, apres ce constructeur : les parts
    // ajoutees ici sont vues par tous les calculs de stat.
    [StaticConstructorOnStartup]
    public static class PsycheStatBridge
    {
        static PsycheStatBridge()
        {
            Inject();
        }

        public static void Inject()
        {
            Dictionary<StatDef, List<PsycheEffectDef>> byStat = new Dictionary<StatDef, List<PsycheEffectDef>>();
            foreach (PsycheEffectDef e in DefDatabase<PsycheEffectDef>.AllDefsListForReading)
            {
                if (e.statDef == null || e.node == null) continue;
                if (!byStat.TryGetValue(e.statDef, out List<PsycheEffectDef> list))
                {
                    list = new List<PsycheEffectDef>();
                    byStat[e.statDef] = list;
                }
                list.Add(e);
            }

            foreach (KeyValuePair<StatDef, List<PsycheEffectDef>> kvp in byStat)
            {
                StatDef stat = kvp.Key;
                if (stat.parts == null) stat.parts = new List<StatPart>();
                if (HasPsychePart(stat)) continue;

                StatPart_Psyche part = new StatPart_Psyche { parentStat = stat, effects = kvp.Value };
                stat.parts.Add(part);
                // PostLoad a deja trie parts et rien ne re-trie ensuite : sans ce tri stable vanilla,
                // la priorite d'un StatPart tiers ne serait plus honoree.
                List<StatPart> partsCopy = stat.parts.ToList();
                stat.parts.SortBy(x => 0f - x.priority, x => partsCopy.IndexOf(x));
            }
        }

        private static bool HasPsychePart(StatDef stat)
        {
            for (int i = 0; i < stat.parts.Count; i++)
                if (stat.parts[i] is StatPart_Psyche) return true;
            return false;
        }
    }
}
