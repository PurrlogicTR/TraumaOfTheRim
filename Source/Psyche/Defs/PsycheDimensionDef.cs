using System.Collections.Generic;
using Verse;

namespace Psyche
{
    public class PsycheDimensionDef : Def
    {
        public List<PsycheFacetDef> facets = new List<PsycheFacetDef>();

        // Si <= 0, une valeur par defaut est utilisee.
        public float seedSigma = 0.30f;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string e in base.ConfigErrors()) yield return e;
            if (facets == null || facets.Count == 0)
                yield return "PsycheDimensionDef " + defName + " has no facets.";
        }
    }
}
