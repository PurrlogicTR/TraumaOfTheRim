using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Psyche
{
    // Index ThoughtDef -> PsycheThoughtTagDef, construit une fois au demarrage. Lu en
    // O(1) par le Postfix sur ThoughtHandler.MoodOffsetOfGroup. Si deux tags ciblent le
    // meme thought, le dernier gagne (avertissement non fatal).
    [StaticConstructorOnStartup]
    public static class PsycheThoughtTags
    {
        private static readonly Dictionary<ThoughtDef, PsycheThoughtTagDef> map =
            new Dictionary<ThoughtDef, PsycheThoughtTagDef>();

        static PsycheThoughtTags()
        {
            foreach (PsycheThoughtTagDef tag in DefDatabase<PsycheThoughtTagDef>.AllDefsListForReading)
            {
                if (tag.thought == null || tag.node == null) continue;
                if (map.ContainsKey(tag.thought))
                    Log.Warning("[Psyche] Multiple thought tags for " + tag.thought.defName + "; last wins.");
                map[tag.thought] = tag;
            }
        }

        public static bool TryGet(ThoughtDef def, out PsycheThoughtTagDef tag) => map.TryGetValue(def, out tag);

        public static bool Any => map.Count > 0;
    }
}
