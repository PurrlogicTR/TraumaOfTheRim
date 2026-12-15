using System;
using Verse;

namespace Psyche
{
    // Handlers proteges : un abonne qui jette ne casse pas la mutation.
    public static class PsycheEvents
    {
        // (pawn, facette, pole +1/-1), une fois par entree en zone extreme.
        public static event Action<Pawn, PsycheFacetDef, int> OnFacetExtreme;

        // (pawn, facette, delta applique), a chaque Mutate effectif.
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
