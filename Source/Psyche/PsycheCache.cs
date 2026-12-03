using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Psyche
{
    // Lookup O(1) du comp. Sans ca, GetComp scanne la liste des comps du pion a chaque
    // appel ; multiplie par 35 nodes lus partout, c'est cher. Le pattern (eprouve par
    // le rival) : court-circuit instantane vers null pour les races non trackees, et
    // memoisation du comp pour les races trackees.
    //
    //   - TrackedRaceHashes : shortHash des ThingDef qui portent le comp (rempli par
    //     PsycheCompInjector au demarrage). Une race absente -> retour null immediat.
    //   - CompByThingId : comp memoise par thingIDNumber.
    //
    // Le cache est vide au chargement d'une partie (les thingIDNumber changent de
    // monde a monde) via PsycheGameComponent.
    public static class PsycheCache
    {
        public static readonly HashSet<int> TrackedRaceHashes = new HashSet<int>();
        private static readonly Dictionary<int, CompPsyche> CompByThingId = new Dictionary<int, CompPsyche>();

        // Renvoie le comp d'un pion, ou null si la race n'est pas trackee / pas de comp.
        // Gate adulte ici, au point de passage unique de tous les consommateurs Core
        // (StatPart, multiplicateur d'humeur, API publique) : le comp est injecte au
        // ThingDef, que les enfants Biotech partagent avec les adultes, donc l'age ne
        // peut se filtrer qu'au runtime (finding review, audit). Check dynamique : un
        // enfant qui devient adulte obtient sa psyche sans autre cablage.
        public static CompPsyche Get(Pawn pawn)
        {
            if (pawn == null) return null;
            if (!pawn.DevelopmentalStage.Adult()) return null;
            if (CompByThingId.TryGetValue(pawn.thingIDNumber, out CompPsyche comp)) return comp;

            // Court-circuit : race non trackee -> jamais de comp, on ne scanne pas.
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
