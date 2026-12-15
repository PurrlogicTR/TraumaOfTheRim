using RimWorld;
using Verse;

namespace Psyche
{
    // Ordre des StaticConstructorOnStartup non garanti : ne depend pas de PsycheDatabase.
    [StaticConstructorOnStartup]
    public static class PsycheCompInjector
    {
        static PsycheCompInjector()
        {
            Inject();
        }

        public static void Inject()
        {
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def.race == null) continue;
                if (!def.race.Humanlike) continue;
                if (!def.race.IsFlesh) continue;

                if (def.comps == null) def.comps = new System.Collections.Generic.List<CompProperties>();

                if (HasPsycheComp(def)) continue;

                def.comps.Add(new CompProperties_Psyche());
                PsycheCache.TrackedRaceHashes.Add(def.shortHash);
            }
        }

        private static bool HasPsycheComp(ThingDef def)
        {
            for (int i = 0; i < def.comps.Count; i++)
            {
                if (def.comps[i] is CompProperties_Psyche) return true;
            }
            return false;
        }
    }
}
