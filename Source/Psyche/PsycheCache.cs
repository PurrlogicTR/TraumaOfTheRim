using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Psyche
{
    // Lookup O(1) : GetComp scanne la liste des comps a chaque appel. Race non trackee :
    // null immediat. Vide a chaque partie (les thingIDNumber changent).
    public static class PsycheCache
    {
        public static readonly HashSet<int> TrackedRaceHashes = new HashSet<int>();
        private static readonly Dictionary<int, CompPsyche> CompByThingId = new Dictionary<int, CompPsyche>();

        // Gate adulte ici : le comp est injecte au ThingDef, partage par les enfants Biotech,
        // donc l'age ne se filtre qu'au runtime.
        public static CompPsyche Get(Pawn pawn)
        {
            if (pawn == null) return null;
            if (!pawn.DevelopmentalStage.Adult()) return null;
            if (CompByThingId.TryGetValue(pawn.thingIDNumber, out CompPsyche comp)) return comp;

            if (pawn.def == null || !TrackedRaceHashes.Contains(pawn.def.shortHash)) return null;

            comp = pawn.GetComp<CompPsyche>();
            if (comp != null) CompByThingId[pawn.thingIDNumber] = comp;
            return comp;
        }

        public static void Forget(Pawn pawn)
        {
            if (pawn != null) CompByThingId.Remove(pawn.thingIDNumber);
        }

        public static void Clear()
        {
            CompByThingId.Clear();
        }
    }
}
