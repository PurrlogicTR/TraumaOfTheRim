using System;
using Verse;

namespace Psyche
{
    // Evenements statiques du Core. Les consumers (Trauma, mods tiers) s'abonnent pour
    // reagir aux changements de personnalite sans coupler le Core a leur logique.
    //
    //   PsycheEvents.OnFacetExtreme += (pawn, facet, pole) => { ... };  // pole = +1/-1
    //   PsycheEvents.OnMutate += (pawn, facet, delta) => { ... };
    //
    // Le Core leve ces evenements depuis Mutate() (cf. PsycheApi). Les handlers ne
    // doivent pas jeter : on les protege pour ne pas casser une mutation.
    public static class PsycheEvents
    {
        // (pawn, facette franchie, pole atteint +1/-1). Leve une fois par entree en
        // zone extreme (hysteresis cote comp).
        public static event Action<Pawn, PsycheFacetDef, int> OnFacetExtreme;

        // (pawn, facette mutee, delta applique). Leve a chaque Mutate effectif.
        public static event Action<Pawn, PsycheFacetDef, float> OnMutate;

        public static void RaiseFacetExtreme(Pawn pawn, PsycheFacetDef facet, int pole)
        {
            Action<Pawn, PsycheFacetDef, int> h = OnFacetExtreme;
            if (h == null) return;
            try { h(pawn, facet, pole); }
            catch (Exception ex) { Log.Error("[Psyche] OnFacetExtreme handler threw: " + ex); }
        }

        public static void RaiseMutate(Pawn pawn, PsycheFacetDef facet, float delta)
        {
            Action<Pawn, PsycheFacetDef, float> h = OnMutate;
            if (h == null) return;
            try { h(pawn, facet, delta); }
            catch (Exception ex) { Log.Error("[Psyche] OnMutate handler threw: " + ex); }
        }
    }
}
