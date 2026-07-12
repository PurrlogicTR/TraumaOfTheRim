using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Psyche
{
    // Au demarrage : regroupe les PsycheEffectDef par StatDef cible et injecte une
    // instance de StatPart_Psyche (portant la liste des effets) dans chaque StatDef
    // concerne. Aucun XML de patch par stat : declarer un PsycheEffectDef suffit a
    // cabler l'effet. Idempotent (n'injecte pas deux fois sur le meme stat).
    //
    // Les StatWorker sont crees paresseusement EN JEU, bien apres ce constructeur
    // statique : ajouter des parts ici est vu par tous les calculs de stat suivants.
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

            int injected = 0;
            foreach (KeyValuePair<StatDef, List<PsycheEffectDef>> kvp in byStat)
            {
                StatDef stat = kvp.Key;
                if (stat.parts == null) stat.parts = new List<StatPart>();
                if (HasPsychePart(stat)) continue;

                StatPart_Psyche part = new StatPart_Psyche { parentStat = stat, effects = kvp.Value };
                stat.parts.Add(part);
                // StatDef.PostLoad a deja trie parts par priorite decroissante avant ce
                // constructeur statique, et rien ne re-trie ensuite : sans ce re-tri
                // (le meme que vanilla, tri stable), la priorite d'un StatPart tiers
                // present sur le meme stat ne serait plus honoree (finding review, audit).
                List<StatPart> partsCopy = stat.parts.ToList();
                stat.parts.SortBy(x => 0f - x.priority, x => partsCopy.IndexOf(x));
                injected++;
            }
            if (injected > 0) Log.Message("[Psyche] Injected stat effects into " + injected + " stats.");
        }

        private static bool HasPsychePart(StatDef stat)
        {
            for (int i = 0; i < stat.parts.Count; i++)
                if (stat.parts[i] is StatPart_Psyche) return true;
            return false;
        }
    }
}
