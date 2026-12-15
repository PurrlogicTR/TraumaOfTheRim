using System.Collections.Generic;
using Verse;

namespace Psyche
{
    // Comprime la plage des facettes au seeding au lieu de fixer une valeur. Conflit : le rang
    // le plus haut gagne ; les gates de gene passent avant ceux de trait.
    public class PsycheGateDef : Def
    {
        public string trait;

        // Vanilla -2..2 ; ignore si gene.
        public int degree = 0;

        public string gene;

        public List<GateEntry> facets = new List<GateEntry>();

        public bool IsGene => !gene.NullOrEmpty();

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string e in base.ConfigErrors()) yield return e;
            if (trait.NullOrEmpty() && gene.NullOrEmpty())
                yield return "PsycheGateDef " + defName + " targets neither a trait nor a gene.";
            if (facets == null || facets.Count == 0)
                yield return "PsycheGateDef " + defName + " has no facet gates.";
        }
    }

    // Ex. center=-0.9 range=0.1 : facette ramenee dans [-1..-0.8].
    public class GateEntry
    {
        public PsycheFacetDef facet;
        public float center = 0f;
        public float range = 0.25f;
        public int rank = 0;

        public GateEntry()
        {
        }

        public GateEntry(PsycheFacetDef facet, float center, float range, int rank = 0)
        {
            this.facet = facet;
            this.center = center;
            this.range = range;
            this.rank = rank;
        }
    }
}
