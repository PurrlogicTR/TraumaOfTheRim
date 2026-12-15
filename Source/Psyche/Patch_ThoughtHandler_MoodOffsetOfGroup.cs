using HarmonyLib;
using RimWorld;
using Verse;

namespace Psyche
{
    // Postfix qui scale le resultat : compose avec les autres patchs, sans IL.
    // MoodOffsetOfGroup est non virtuelle : un seul point couvre toutes les pensees.
    [HarmonyPatch(typeof(ThoughtHandler), "MoodOffsetOfGroup")]
    public static class Patch_ThoughtHandler_MoodOffsetOfGroup
    {
        public static void Postfix(Thought group, ref float __result)
        {
            if (!PsycheRuntime.Enabled || __result == 0f || group == null) return;

            Pawn p = group.pawn;
            ThoughtDef def = group.def;
            if (p == null || def == null) return;
            if (!PsycheThoughtTags.TryGet(def, out PsycheThoughtTagDef tag)) return;

            CompPsyche comp = PsycheCache.Get(p);
            if (comp == null) return;

            float mult = tag.Multiplier(comp.NodeValue(tag.node));
            if (mult != 1f) __result *= mult;
        }
    }
}
