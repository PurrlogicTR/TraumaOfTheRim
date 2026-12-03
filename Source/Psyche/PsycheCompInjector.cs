using RimWorld;
using Verse;

namespace Psyche
{
    // Au demarrage, injecte CompPsyche sur chaque ThingDef eligible : humanlike ET
    // charnel (RaceProps.IsFlesh). Pas de declaration par race en XML : une seule
    // passe ajoute les CompProperties et enregistre le shortHash de la race comme
    // trackee (pour le court-circuit O(1) de PsycheCache).
    //
    // Tourne apres PsycheDatabase (autre StaticConstructorOnStartup) ; l'ordre entre
    // deux constructeurs statiques n'etant pas garanti, on ne depend de rien de la
    // database ici : on ne fait que du cablage de Defs.
    [StaticConstructorOnStartup]
    public static class PsycheCompInjector
    {
        static PsycheCompInjector()
        {
            Inject();
        }

        public static void Inject()
        {
            int injected = 0;
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def.race == null) continue;
                if (!def.race.Humanlike) continue;
                if (!def.race.IsFlesh) continue;

                if (def.comps == null) def.comps = new System.Collections.Generic.List<CompProperties>();

                // Evite un double ajout si une autre passe l'a deja mis.
                if (HasPsycheComp(def)) continue;

                def.comps.Add(new CompProperties_Psyche());
                PsycheCache.TrackedRaceHashes.Add(def.shortHash);
                injected++;
            }
            if (injected > 0)
            {
                Log.Message("[Psyche] Injected CompPsyche into " + injected + " races.");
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
