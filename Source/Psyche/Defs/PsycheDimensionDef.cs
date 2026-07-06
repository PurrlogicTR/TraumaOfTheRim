using System.Collections.Generic;
using Verse;

namespace Psyche
{
    // Une dimension regroupe 3 facettes (les Big Five + notre dimension Blessure).
    // Sert a la derive correlee (un nudge sur une facette pousse de 10% les 2 autres
    // de la meme dimension) et au seeding (une moyenne gaussienne par dimension, puis
    // chaque facette tiree autour de cette moyenne -> cluster realiste).
    //
    // Le Core ne hardcode aucun defName : la liste des dimensions et leurs facettes
    // est entierement lue depuis les Defs au runtime.
    public class PsycheDimensionDef : Def
    {
        // Les facettes membres de cette dimension (typiquement 3). L'ordre n'a pas
        // d'importance fonctionnelle.
        public List<PsycheFacetDef> facets = new List<PsycheFacetDef>();

        // Sigma (ecart-type) du tirage gaussien des facettes autour de la moyenne de
        // dimension, en unites -1..1. Si <= 0, une valeur par defaut est utilisee.
        public float seedSigma = 0.30f;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string e in base.ConfigErrors()) yield return e;
            if (facets == null || facets.Count == 0)
                yield return "PsycheDimensionDef " + defName + " has no facets.";
        }
    }
}
