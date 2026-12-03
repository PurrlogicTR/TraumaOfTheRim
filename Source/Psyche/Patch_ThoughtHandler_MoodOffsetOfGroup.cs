using HarmonyLib;
using RimWorld;
using Verse;

namespace Psyche
{
    // Multiplicateur d'humeur PAR PENSEE. Apres le calcul vanilla du mood d'un groupe de
    // pensees, on multiplie par un facteur derive d'un node du pion concerne (si la
    // pensee est taggee par un PsycheThoughtTagDef). Ex. un compatissant encaisse une
    // mort plus fort, un brise vit le rejet plus durement.
    //
    // Postfix (et non transpile) : on ne fait que SCALER le resultat, donc un postfix
    // suffit et compose proprement avec les autres mods qui patchent la meme methode -
    // pas de reecriture IL, pas de conflit. MoodOffsetOfGroup est non-virtuelle : un
    // seul point d'accroche couvre tous les types de pensee. Inerte si desactive.
    [HarmonyPatch(typeof(ThoughtHandler), "MoodOffsetOfGroup")]
    public static class Patch_ThoughtHandler_MoodOffsetOfGroup
    {
        public static void Postfix(Thought group, ref float __result)
        {
            // __result == 0 : multiplier 0 donne 0, on saute (perf, sans rien changer).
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
